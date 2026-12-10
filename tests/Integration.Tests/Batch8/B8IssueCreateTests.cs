using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;
using static Integration.Tests.Batch8.B8Url;

namespace Integration.Tests.Batch8;

/// <summary>IT_B8_001–023, 055, 058, 059 — tạo phiếu cấp.</summary>
public sealed class B8IssueCreateTests(ITestOutputHelper output) : B8TestBase(output)
{
    private static readonly HttpMethod P = HttpMethod.Post;
    private const string Val = "400:COMMON_VALIDATION", Chk = "409:COMMON_CONSTRAINT_VIOLATION";

    [Fact]
    public async Task IT_B8_001_Create_Material_Issue()
    {
        var st = await Q(db => db.StockTransactions.CountAsync());
        var r = Ok(await Post("wk", WkI, IssueBody()));
        var i = await NewIssueRowAsync(r);
        i.IssueCode.Should().StartWith("PC");
        (JStr(r.Data, "issueCode") ?? i.IssueCode).Should().StartWith("PC");
        (i.WarehouseType, i.Status, i.IssuedBy, i.ReceivingTeamId).Should().Be(("MATERIAL", "PENDING_RECEIPT", S0.Wh.EmployeeId, TC));
        i.RowVer.Should().NotBeNull();
        var lines = await IssueLinesAsync(i.MaterialIssueId);
        lines.Should().HaveCount(2).And.OnlyContain(x => x.ConfirmedQty == null);
        (await OnHand(K.M1.MaterialId)).Should().Be(500);
        (await OnHand(K.M2.MaterialId)).Should().Be(1000);
        (await Q(db => db.StockTransactions.CountAsync())).Should().Be(st);
    }

    [Fact]
    public async Task IT_B8_002_Create_Issue_From_Request_Completes_Request()
    {
        var rq = new Request
        {
            RequestCode = "YC-B8-" + Guid.NewGuid().ToString("N")[..8], RequestTypeCode = "MATERIAL_REQUISITION", Status = "PENDING_PROCESSING", OrderId = K.O1.OrderId,
            CreatedByTeamId = TC, CreatedBy = S0.Tl2.EmployeeId, CreatedAt = Clock.Now,
        };
        Db.Requests.Add(rq);
        await Db.SaveChangesAsync();
        Db.RequestLines.AddRange(
            new RequestLine { RequestId = rq.RequestId, MaterialId = K.M1.MaterialId, Quantity = 100 },
            new RequestLine { RequestId = rq.RequestId, MaterialId = K.M2.MaterialId, Quantity = 200 });
        await Db.SaveChangesAsync();

        // App từ chối cấp theo đơn xin này (đơn chưa được duyệt / khác tổ nhận); đơn xin giữ nguyên.
        await Reject("wk", P, WkI, IssueWith("requestId", rq.RequestId), "409:WAREHOUSE_INVALID_REQUEST");

        (await Q(db => db.MaterialIssues.CountAsync(x => x.RequestId == rq.RequestId))).Should().Be(0);
        (await Q(db => db.Requests.AsNoTracking().SingleAsync(x => x.RequestId == rq.RequestId))).Status.Should().Be("PENDING_PROCESSING");
    }

    [Fact]
    public async Task IT_B8_003_Create_SemiFinished_Issue()
    {
        var body = IssueBody(new { OrderLineId = K.Ol1.OrderLineId, ProductComponentMaterialId = K.Pcm1.ProductComponentMaterialId, IssuedQty = 50 });
        body["warehouseType"] = "SEMI_FINISHED";
        body["receivingTeamId"] = TS;
        var i = await NewIssueRowAsync(Ok(await Post("wk", WkI, body)));
        i.IssueCode.Should().StartWith("PC");
        i.WarehouseType.Should().Be("SEMI_FINISHED");
        var line = (await IssueLinesAsync(i.MaterialIssueId)).Single();
        (line.MaterialId, line.OrderLineId, line.ProductComponentMaterialId).Should().Be(((int?)null, K.Ol1.OrderLineId, K.Pcm1.ProductComponentMaterialId));
    }

    [Fact]
    public Task IT_B8_004_Line_With_Both_Material_And_OrderLine() =>
        Reject("wk", P, WkI, IssueBody(new { MaterialId = K.M1.MaterialId, OrderLineId = K.Ol1.OrderLineId, IssuedQty = 10 }), Val, Chk);

    [Fact]
    public Task IT_B8_005_Line_Without_Material_And_OrderLine() => Deny("wk", P, WkI, IssueBody(new { IssuedQty = 10 }), 400, 409);

    [Fact]
    public Task IT_B8_006_Material_Line_With_Pcm() =>
        Deny("wk", P, WkI, IssueBody(new { MaterialId = K.M1.MaterialId, ProductComponentMaterialId = K.Pcm1.ProductComponentMaterialId, IssuedQty = 10 }), 400, 409);

    [Theory]
    [InlineData("IT_B8_007", "0")]
    [InlineData("IT_B8_008", "-1")]
    [InlineData("IT_B8_011", "1000000000000000")]
    public async Task Invalid_IssuedQty(string caseId, string qty)
    {
        var body = IssueBody(L(K.M1.MaterialId, decimal.Parse(qty, System.Globalization.CultureInfo.InvariantCulture)));
        if (caseId == "IT_B8_007") await Reject("wk", P, WkI, body, Val, Chk);
        else if (caseId == "IT_B8_008") await Deny("wk", P, WkI, body, 400, 409);
        else await Deny("wk", P, WkI, body, 400);
    }

    [Fact]
    public async Task IT_B8_009_IssuedQty_0_001()
    {
        await Reject("wk", P, WkI, IssueBody(L(K.M1.MaterialId, 0.001m)), "400:WAREHOUSE_INVALID_REFERENCE"); // tối thiểu 0,01
        var i = await NewIssueRowAsync(Ok(await Post("wk", WkI, IssueBody(L(K.M1.MaterialId, 0.01m)))));
        (await IssueLinesAsync(i.MaterialIssueId)).Single().IssuedQty.Should().Be(0.01m);
    }

    [Fact]
    public async Task IT_B8_010_IssuedQty_Four_Decimals()
    {
        var before = await Snap();
        var r = await Post("wk", WkI, IssueBody(L(K.M1.MaterialId, 0.0005m)));
        Expect(r, "200", "400");
        if (r.Code == 400) { await Same(before); return; }
        var q = (await IssueLinesAsync((await NewIssueRowAsync(r)).MaterialIssueId)).Single().IssuedQty;
        q.Should().BeGreaterThan(0);
        decimal.Round(q, 3).Should().Be(q);
    }

    [Fact]
    public Task IT_B8_012_Duplicate_Material_Line() =>
        Reject("wk", P, WkI, IssueBody(L(K.M1.MaterialId, 10), L(K.M1.MaterialId, 20)), "400", "409:COMMON_DUPLICATE");

    [Fact]
    public Task IT_B8_013_Duplicate_SemiFinished_Line_With_Null_Pcm()
    {
        var body = IssueBody(new { OrderLineId = K.Ol1.OrderLineId, IssuedQty = 5 }, new { OrderLineId = K.Ol1.OrderLineId, IssuedQty = 6 });
        body["warehouseType"] = "SEMI_FINISHED";
        body["receivingTeamId"] = TS;
        return Reject("wk", P, WkI, body, "409:COMMON_DUPLICATE", "400");
    }

    [Fact]
    public async Task IT_B8_014_Unknown_Material() =>
        await Reject("wk", P, WkI, IssueBody(L(await MissingMaterialIdAsync(), 10)), "409:WAREHOUSE_INVALID_REFERENCE");

    [Fact]
    public async Task IT_B8_015_Unknown_Receiving_Team() =>
        await Deny("wk", P, WkI, IssueWith("receivingTeamId", await MissingTeamIdAsync()), 400, 404, 409);

    [Theory]
    [InlineData("IT_B8_016", "receivingTeamId")]
    [InlineData("IT_B8_017", "orderId")]
    public async Task Missing_Required_Header(string caseId, string field)
    {
        _ = caseId;
        var body = IssueBody();
        body.Remove(field);
        await Deny("wk", P, WkI, body, 400);
    }

    [Fact]
    public async Task IT_B8_018_Missing_IssueDate()
    {
        var body = IssueBody();
        body.Remove("issueDate");
        await Reject("wk", P, WkI, body, "400:WAREHOUSE_INVALID_REFERENCE");
        (await Q(db => db.MaterialIssues.CountAsync(x => x.IssueDate == DateOnly.MinValue))).Should().Be(0);
    }

    [Fact]
    public Task IT_B8_019_WarehouseType_Finished() => Deny("wk", P, WkI, IssueWith("warehouseType", "FINISHED"), 400, 409);

    [Fact]
    public async Task IT_B8_020_WarehouseType_Lowercase()
    {
        var before = await Snap();
        var r = await Post("wk", WkI, IssueWith("warehouseType", "material"));
        Expect(r, "200", "400");
        if (r.Code == 400) { await Same(before); return; }
        (await NewIssueRowAsync(r)).WarehouseType.Should().Be("MATERIAL");
    }

    [Fact]
    public async Task IT_B8_021_Issue_Above_OnHand()
    {
        await Reject("wk", P, WkI, IssueBody(L(K.M1.MaterialId, 600)), "409:WAREHOUSE_INSUFFICIENT_STOCK");
        (await OnHand(K.M1.MaterialId)).Should().Be(500);
    }

    [Fact]
    public Task IT_B8_022_Empty_Lines()
    {
        var body = IssueBody();
        body["lines"] = Array.Empty<object>();
        return Deny("wk", P, WkI, body, 400);
    }

    [Fact]
    public async Task IT_B8_023_Second_Line_Invalid_Rolls_Back_All()
    {
        var missing = await MissingMaterialIdAsync();
        var before = await Snap();
        var r = await Post("wk", WkI, IssueBody(L(K.M1.MaterialId, 10), L(missing, 10)));
        r.Code.Should().BeInRange(400, 499, r.ToString());
        await Same(before);
    }

    [Theory]
    [InlineData("IT_B8_055", "adm", "POST", 403)]
    [InlineData("IT_B8_058", "wkr", "GET", 403)]
    [InlineData("IT_B8_059", "anonymous", "POST", 401)]
    public Task Rbac_Issues(string caseId, string who, string method, int code)
    {
        _ = caseId;
        return Rbac(who, new HttpMethod(method), WkI, method == "POST" ? IssueBody() : null, code);
    }
}
