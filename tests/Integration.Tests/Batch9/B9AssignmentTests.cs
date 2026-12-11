using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;
using static Integration.Tests.Batch9.B9Url;

namespace Integration.Tests.Batch9;

/// <summary>IT_B9_001–024, 026–031 — phân công công đoạn.</summary>
public sealed class B9AssignmentTests(ITestOutputHelper output) : B9TestBase(output)
{
    private static readonly HttpMethod P = HttpMethod.Post, G = HttpMethod.Get;

    private object Body(int? orderId = null, int? operationId = null, int? workerId = null) =>
        new { OrderId = orderId ?? K.O1.OrderId, OperationId = operationId ?? K.Op1.OperationId, WorkerId = workerId ?? W1 };

    private object Bulk(params int[] ops) => new { OrderId = K.O1.OrderId, WorkerId = W2, OperationIds = ops };

    [Fact]
    public async Task IT_B9_001_Assign()
    {
        Ok(await Post("tl_s", Oa, Body()));
        var a = (await Assignments(K.O1.OrderId)).Should().ContainSingle().Subject;
        (a.SewingTeamId, a.OperationId, a.WorkerId, a.ValidFrom, a.ValidTo).Should().Be((TS, K.Op1.OperationId, W1, T, (DateOnly?)null));
        a.AssignedAt.Should().NotBe(default);
    }

    [Fact]
    public async Task IT_B9_002_Assign_Twice()
    {
        await AssignAsync();
        Ok(await Post("tl_s", Oa, Body())); // gửi lại là thao tác lặp: 200, không thêm dòng
        (await Assignments(K.O1.OrderId)).Where(x => x.ValidTo == null).Should().ContainSingle();
    }

    [Fact]
    public Task IT_B9_003_Worker_Of_Other_Team() => Deny("tl_s", P, Oa, Body(workerId: W3), 409);

    [Fact]
    public Task IT_B9_004_Operation_Of_Other_Product() => Reject("tl_s", P, Oa, Body(operationId: K.Op3.OperationId), "409:OPERATION_PRODUCT_MISMATCH");

    [Fact]
    public async Task IT_B9_005_Unknown_Operation()
    {
        var missing = await Q(async db => await db.Operations.MaxAsync(x => x.OperationId) + 1_000_000);
        await Reject("tl_s", P, Oa, Body(operationId: missing), "400", "404", "409:COMMON_CONSTRAINT_VIOLATION");
    }

    [Fact]
    public Task IT_B9_006_Order_Not_Allotted() => Deny("tl_s", P, Oa, Body(orderId: K.O3.OrderId), 409);

    [Fact]
    public Task IT_B9_007_Not_A_Worker() => Deny("tl_s", P, Oa, Body(workerId: S0.Mgr.EmployeeId), 409);

    [Fact]
    public async Task IT_B9_008_Bulk()
    {
        Ok(await Post("tl_s", $"{Oa}/bulk", Bulk(K.Op1.OperationId, K.Op2.OperationId)));
        (await Assignments(K.O1.OrderId)).Where(x => x.WorkerId == W2 && x.ValidTo == null).Should().HaveCount(2);
    }

    [Fact]
    public Task IT_B9_009_Bulk_All_Or_Nothing() => Deny("tl_s", P, $"{Oa}/bulk", Bulk(K.Op1.OperationId, K.Op3.OperationId), 400, 409);

    [Fact]
    public Task IT_B9_010_Bulk_Empty() => Deny("tl_s", P, $"{Oa}/bulk", Bulk(), 400);

    [Fact]
    public async Task IT_B9_011_Bulk_Duplicate_Operation()
    {
        var r = await Post("tl_s", $"{Oa}/bulk", Bulk(K.Op1.OperationId, K.Op1.OperationId));
        Expect(r, "400", "200");
        (await Assignments(K.O1.OrderId)).Count(x => x.WorkerId == W2 && x.OperationId == K.Op1.OperationId && x.ValidTo == null).Should().BeLessThanOrEqualTo(1);
    }

    [Fact]
    public async Task IT_B9_012_Replace_Worker()
    {
        var a = await AssignAsync();
        Ok(await Post("tl_s", $"{Oa}/{a.OperationAssignmentId}/replace", new { NewWorkerId = W2 }));
        var rows = await Assignments(K.O1.OrderId);
        var old = rows.SingleOrDefault(x => x.OperationAssignmentId == a.OperationAssignmentId);
        old.Should().NotBeNull("dòng cũ được đóng, không xóa");
        old!.ValidTo.Should().NotBeNull();
        old.ValidTo!.Value.Should().BeOnOrAfter(old.ValidFrom);
        rows.Should().Contain(x => x.WorkerId == W2 && x.OperationId == K.Op1.OperationId && x.ValidTo == null);
    }

    [Fact]
    public async Task IT_B9_013_Replace_Same_Worker()
    {
        var a = await AssignAsync();
        Ok(await Post("tl_s", $"{Oa}/{a.OperationAssignmentId}/replace", new { NewWorkerId = W1 }));
        (await Assignments(K.O1.OrderId)).Should().ContainSingle().Which.Should().Match<NX_MTD.Domain.Entities.OperationAssignment>(x => x.ValidTo == null && x.WorkerId == W1);
    }

    [Theory]
    [InlineData("IT_B9_014", "replace")]
    [InlineData("IT_B9_018", "close")]
    public async Task Other_Team_Assignment(string caseId, string action)
    {
        _ = caseId;
        var a9 = await AssignAsync(W3, teamId: TS2);
        var r = await Deny("tl_s", P, $"{Oa}/{a9.OperationAssignmentId}/{action}", action == "replace" ? new { NewWorkerId = W1 } : null, 403, 404);
        r.Body.Should().NotContain(S0.W2.Employee.FullName);
    }

    [Fact]
    public async Task IT_B9_015_Close_Yesterday_Assignment()
    {
        var a = await AssignAsync(from: T.AddDays(-1));
        Ok(await Post("tl_s", $"{Oa}/{a.OperationAssignmentId}/close"));
        (await Assignments(K.O1.OrderId)).Single().ValidTo.Should().NotBeNull();
    }

    [Fact]
    public async Task IT_B9_016_Close_Today_Assignment()
    {
        var a = await AssignAsync();
        Ok(await Post("tl_s", $"{Oa}/{a.OperationAssignmentId}/close"));
        var row = (await Assignments(K.O1.OrderId)).SingleOrDefault();
        if (row is not null) row.ValidTo.Should().Be(T);
    }

    [Fact]
    public async Task IT_B9_017_Close_Closed()
    {
        var a = await AssignAsync(from: T.AddDays(-3));
        a.ValidTo = T.AddDays(-1);
        await Db.SaveChangesAsync();
        await Deny("tl_s", P, $"{Oa}/{a.OperationAssignmentId}/close", null, 404);
    }

    [Fact]
    public async Task IT_B9_019_Copy_Assignments()
    {
        await AssignAsync(W1);
        await AssignAsync(W2);
        await AssignAsync(W1, K.Op2);
        Ok(await Post("tl_s", $"{Oa}/copy", new { FromOrderId = K.O1.OrderId, ToOrderId = K.O2.OrderId }));
        (await Assignments(K.O2.OrderId)).Select(x => (x.WorkerId, x.OperationId)).Should()
            .BeEquivalentTo(new[] { (W1, K.Op1.OperationId), (W2, K.Op1.OperationId), (W1, K.Op2.OperationId) });
    }

    [Fact]
    public async Task IT_B9_020_Copy_With_Existing_Duplicate()
    {
        await AssignAsync(W1);
        await AssignAsync(W2);
        await AssignAsync(W1, orderId: K.O2.OrderId);
        var r = await Post("tl_s", $"{Oa}/copy", new { FromOrderId = K.O1.OrderId, ToOrderId = K.O2.OrderId });
        Expect(r, "200", "409");
        (await Assignments(K.O2.OrderId)).Where(x => x.ValidTo == null).GroupBy(x => (x.WorkerId, x.OperationId)).Should().OnlyContain(g => g.Count() == 1);
    }

    [Fact]
    public async Task IT_B9_021_Copy_To_Not_Allotted_Order()
    {
        await AssignAsync();
        var r = Ok(await Post("tl_s", $"{Oa}/copy", new { FromOrderId = K.O1.OrderId, ToOrderId = K.O3.OrderId })); // đơn tổ không được chia: chép 0 dòng
        r.Data.GetInt32().Should().Be(0);
        (await Assignments(K.O3.OrderId)).Should().BeEmpty();
    }

    [Fact]
    public async Task IT_B9_022_List_Only_Own_Team()
    {
        var mine = await AssignAsync();
        var other = await AssignAsync(W3, teamId: TS2);
        var r = await Read("tl_s", $"{Oa}?orderId={K.O1.OrderId}");
        r.Body.Should().Contain(S0.W1.Employee.FullName).And.NotContain(S0.W2.Employee.FullName);
        r.Body.Should().NotContain($"\"operationAssignmentId\":{other.OperationAssignmentId},");
        mine.SewingTeamId.Should().Be(TS);
    }

    [Fact]
    public async Task IT_B9_023_Operations_Of_Order()
    {
        var r = await Read("tl_s", $"{Oa}/operations?orderId={K.O1.OrderId}");
        var expected = await Q(db => db.Operations.Where(x => x.ProductId == B.Pr1.ProductId && x.Status == "ACTIVE").Select(x => x.OperationId).ToListAsync());
        IdSet(r, "operationId").Should().BeEquivalentTo(expected, r.Body);
    }

    [Fact]
    public async Task IT_B9_024_List_Without_OrderId()
    {
        await AssignAsync();
        var before = await Snap();
        var r = await Get("tl_s", Oa);
        Expect(r, "400", "200");
        if (r.Code == 200) r.Body.Should().NotContain(S0.W1.Employee.FullName);
        await Same(before);
    }

    [Fact]
    public Task IT_B9_026_Cutting_Team_Leader() => Deny("tl_c", P, Oa, Body(), 400, 403);

    [Fact]
    public async Task IT_B9_027_Deputy_Can_Assign()
    {
        Ok(await Post("dep_s", Oa, Body(workerId: W2)));
        (await Assignments(K.O1.OrderId)).Single().SewingTeamId.Should().Be(TS);
    }

    [Theory]
    [InlineData("IT_B9_028", "adm", "POST", 403)]
    [InlineData("IT_B9_029", "mgr", "GET", 403)]
    [InlineData("IT_B9_030", "w1", "POST", 403)]
    [InlineData("IT_B9_031", "anonymous", "GET", 401)]
    public Task Assignment_Rbac(string caseId, string who, string method, int code)
    {
        _ = caseId;
        return Rbac(who, new HttpMethod(method), method == "GET" ? $"{Oa}?orderId={K.O1.OrderId}" : Oa, method == "POST" ? Body() : null, code);
    }
}
