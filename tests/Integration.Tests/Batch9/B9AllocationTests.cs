using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;
using static Integration.Tests.Batch9.B9Url;

namespace Integration.Tests.Batch9;

/// <summary>IT_B9_032–046, 048–059 — giao / thu hồi việc.</summary>
public sealed class B9AllocationTests(ITestOutputHelper output) : B9TestBase(output)
{
    private static readonly HttpMethod P = HttpMethod.Post, G = HttpMethod.Get, U = HttpMethod.Put;

    private Dictionary<string, object?> Body(string movement = "HANDOVER", int qty = 30, string? reason = null) => new()
    {
        ["movementType"] = movement, ["workerId"] = W1, ["orderLineId"] = K.Ol1.OrderLineId, ["operationId"] = K.Op1.OperationId,
        ["quantity"] = qty, ["retrievalReason"] = reason,
    };

    private Dictionary<string, object?> With(string key, object? value)
    {
        var b = Body();
        b[key] = value;
        return b;
    }

    private object Item(int qty, int? workerId = null, Operation? op = null) =>
        new { WorkerId = workerId ?? W1, OrderLineId = K.Ol1.OrderLineId, OperationId = (op ?? K.Op1).OperationId, Quantity = qty };

    private object Daily(string? reason, params object[] items) => new { WorkDate = T, Items = items, Reason = reason };

    [Fact]
    public async Task IT_B9_032_Handover()
    {
        Ok(await Post("tl_s", Wa, Body()));
        var a = (await Allocs()).Should().ContainSingle().Subject;
        (a.MovementType, a.Status, a.Quantity, a.SewingTeamId, a.WorkDate, a.ConfirmedQty).Should().Be(("HANDOVER", "PENDING", 30, TS, T, (int?)null));
        a.ConfirmMode.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task IT_B9_033_Handover_Up_To_Received()
    {
        await AllocAsync(70);
        Ok(await Post("tl_s", Wa, Body(qty: 30)));
        var rows = await Allocs();
        rows.Should().HaveCount(2);
        rows.Sum(x => x.Quantity).Should().Be(100);
    }

    [Fact]
    public async Task IT_B9_034_Handover_Above_Received()
    {
        await AllocAsync(100);
        await Reject("tl_s", P, Wa, Body(qty: 1), "409:ALLOCATION_EXCEEDS_REQUIRED");
    }

    [Fact]
    public Task IT_B9_035_Zero_Quantity() => Reject("tl_s", P, Wa, Body(qty: 0), "400", "409:COMMON_CONSTRAINT_VIOLATION");

    [Fact]
    public Task IT_B9_036_Negative_Quantity() => Deny("tl_s", P, Wa, Body(qty: -5), 400, 409);

    [Fact]
    public async Task IT_B9_037_Retrieval_Without_Reason()
    {
        await AllocAsync();
        await Deny("tl_s", P, Wa, Body("RETRIEVAL", 10), 400, 409);
    }

    [Fact]
    public async Task IT_B9_038_Retrieval()
    {
        await AllocAsync();
        Ok(await Post("tl_s", Wa, Body("RETRIEVAL", 10, "WORKER_ABSENT")));
        var a = (await Allocs()).Single(x => x.MovementType == "RETRIEVAL");
        (a.RetrievalReason, a.Status).Should().Be(("WORKER_ABSENT", "PENDING"));
    }

    [Fact]
    public async Task IT_B9_039_Retrieval_Unknown_Reason()
    {
        await AllocAsync();
        await Reject("tl_s", P, Wa, Body("RETRIEVAL", 10, "FOO"), "400", "409:COMMON_CONSTRAINT_VIOLATION");
    }

    [Fact]
    public async Task IT_B9_040_Retrieval_PascalCase_Reason()
    {
        await AllocAsync();
        var before = await Snap();
        var r = await Post("tl_s", Wa, Body("RETRIEVAL", 10, "WorkerAbsent"));
        Expect(r, "400", "200");
        if (r.Code == 400) await Same(before);
        else (await Allocs()).Single(x => x.MovementType == "RETRIEVAL").RetrievalReason.Should().Be("WORKER_ABSENT");
    }

    [Fact]
    public async Task IT_B9_041_Retrieval_Above_Handed()
    {
        await AllocAsync();
        await Deny("tl_s", P, Wa, Body("RETRIEVAL", 31, "WORKER_ABSENT"), 400, 409);
    }

    [Fact]
    public Task IT_B9_042_Lowercase_Movement() => Deny("tl_s", P, Wa, Body("handover"), 400);

    [Fact]
    public Task IT_B9_043_Unknown_Movement() => Deny("tl_s", P, Wa, Body("MOVE"), 400, 409);

    [Fact]
    public Task IT_B9_044_Worker_Of_Other_Team() => Deny("tl_s", P, Wa, With("workerId", W3), 400, 403);

    [Fact]
    public Task IT_B9_045_OrderLine_Not_Allotted() => Deny("tl_s", P, Wa, With("orderLineId", K.Ol3.OrderLineId), 400, 403, 409);

    [Fact]
    public Task IT_B9_046_Operation_Of_Other_Product() => Deny("tl_s", P, Wa, With("operationId", K.Op3.OperationId), 400, 409);

    [Fact]
    public async Task IT_B9_048_Daily_Totals()
    {
        await AllocAsync(10);
        await AllocAsync(15);
        var r = await Read("tl_s", $"{Wa}/daily?workDate={T:yyyy-MM-dd}&orderId={K.O1.OrderId}");
        r.Body.Should().Contain(":25", "tổng đã giao trong ngày của w1/OL1/OP1");
    }

    [Fact]
    public async Task IT_B9_049_Daily_Without_Date()
    {
        await AllocAsync();
        var r = await Deny("tl_s", G, $"{Wa}/daily?orderId={K.O1.OrderId}", null, 400);
        r.Body.Should().NotContain("0001-01-01\",\"items");
    }

    [Fact]
    public async Task IT_B9_050_Daily_Increase()
    {
        await AllocAsync(30, "PENDING");
        Ok(await Put("tl_s", $"{Wa}/daily", Daily(null, Item(40))));
        (await DayTotal(W1, K.Op1)).Should().Be(40);
    }

    [Fact]
    public async Task IT_B9_051_Daily_Decrease_Without_Reason()
    {
        await AllocAsync(30, "PENDING");
        await Deny("tl_s", U, $"{Wa}/daily", Daily(null, Item(20)), 409);
    }

    [Theory]
    [InlineData("IT_B9_052", 20, "Đổi công đoạn")]
    [InlineData("IT_B9_053", 0, "Bỏ")]
    public async Task Daily_Decrease(string caseId, int qty, string reason)
    {
        _ = caseId;
        await AllocAsync(30);
        Ok(await Put("tl_s", $"{Wa}/daily", Daily(reason, Item(qty))));
        (await DayTotal(W1, K.Op1)).Should().Be(qty);
    }

    [Fact]
    public Task IT_B9_054_Daily_Invalid_Second_Row() => Deny("tl_s", U, $"{Wa}/daily", Daily(null, Item(10), Item(10, W3)), 400, 403);

    [Fact]
    public async Task IT_B9_055_Daily_Exceeds_Received_Rolls_Back()
    {
        await AllocAsync(90);
        await Reject("tl_s", U, $"{Wa}/daily", Daily(null, Item(95), Item(20, W2)), "409:ALLOCATION_EXCEEDS_REQUIRED");
    }

    [Fact]
    public async Task IT_B9_056_Board_Matches_View()
    {
        await ProducedAsync(40, 20);
        await AllocAsync(5, movement: "RETRIEVAL");
        var r = await Read("tl_s", $"{Wa}/board?orderId={K.O1.OrderId}");
        r.Body.Should().Contain($"{K.Op1.OperationId}");
        var rows = await Q(db => db.Database.SqlQueryRaw<string>(
            "SELECT (SELECT * FROM dbo.vw_OperationAllocationProgress WHERE OrderLineId = {0} AND OperationId = {1} AND SewingTeamId = {2} FOR JSON PATH) AS Value",
            K.Ol1.OrderLineId, K.Op1.OperationId, TS).ToListAsync());
        rows[0].Should().NotBeNullOrEmpty();
        using var doc = System.Text.Json.JsonDocument.Parse(rows[0]);
        foreach (var p in doc.RootElement[0].EnumerateObject().Where(p => p.Name.EndsWith("Qty") && p.Value.ValueKind == System.Text.Json.JsonValueKind.Number && p.Value.GetDecimal() != 0))
            r.Body.Should().Contain($":{p.Value.GetDecimal():0}", $"ô board khớp view cột {p.Name}");
    }

    [Fact]
    public async Task IT_B9_057_List_Filters()
    {
        var mine = await AllocAsync(10, "PENDING");
        var confirmed = await AllocAsync(5);
        var other = await AllocAsync(10, "PENDING", W3, teamId: TS2);
        var r = await Read("tl_s", $"{Wa}?status=PENDING&movementType=HANDOVER&workerId={W1}&orderId={K.O1.OrderId}");
        IdSet(r, "workAllocationId").Should().Contain(mine.WorkAllocationId).And.NotContain([confirmed.WorkAllocationId, other.WorkAllocationId]);
    }

    [Fact]
    public async Task IT_B9_058_List_Other_Team_Worker()
    {
        var other = await AllocAsync(10, "PENDING", W3, teamId: TS2);
        var before = await Snap();
        var r = await Get("tl_s", $"{Wa}?workerId={W3}");
        Expect(r, "200", "403");
        r.Items().Select(x => JInt(x, "workAllocationId")).Should().NotContain(other.WorkAllocationId);
        await Same(before);
    }

    [Fact]
    public async Task IT_B9_059_Workers_Of_Team()
    {
        await AllocAsync(10, "PENDING");
        await AllocAsync(10, "PENDING", W3, teamId: TS2);
        var r = await Read("tl_s", $"{Wa}/workers");
        var ids = r.Items().Select(x => JInt(x, "workerId") ?? JInt(x, "employeeId") ?? 0).ToList();
        ids.Should().NotBeEmpty(r.Body);
        (await Q(db => db.Employees.Where(x => ids.Contains(x.EmployeeId)).ToListAsync())).Should().OnlyContain(x => x.TeamId == TS);
    }
}
