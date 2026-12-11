using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;
using static Integration.Tests.Batch10.B10Url;

namespace Integration.Tests.Batch10;

/// <summary>IT_B10_050–064, 066–073, 110, 111 — lập / hủy phiếu xuất.</summary>
public sealed class B10DispatchCreateTests(ITestOutputHelper output) : B10TestBase(output)
{
    private Dictionary<string, object?> Body(int qty = 30, int? orderId = null, params (int Line, int Qty)[] lines) => new()
    {
        ["orderId"] = orderId ?? O1, ["deliveryDate"] = T.AddDays(1), ["deliveryAddress"] = "12 Lê Lợi, Q1", ["note"] = "Giao đợt 1",
        ["lines"] = (lines.Length > 0 ? lines : [(Ol1.OrderLineId, qty)]).Select(l => new { OrderLineId = l.Line, IssueQty = l.Qty }),
    };

    [Fact]
    public async Task IT_B10_050_Dispatchable()
    {
        await StockAsync();
        var r = await Read("mgr", $"{MgDn}/dispatchable?orderId={O1}");
        LineValue(r, Ol1, "availableQty").Should().Be(50);
        LineValue(r, Ol2, "availableQty").Should().Be(20);
    }

    [Fact]
    public async Task IT_B10_051_Create()
    {
        await StockAsync();
        Ok(await Post("mgr", MgDn, Body()));
        var d = (await Dns(O1)).Should().ContainSingle().Subject;
        d.DispatchCode.Should().StartWith("XH");
        (d.Status, d.DeliveryMethod, d.DispatchedBy).Should().Be(("PENDING", (string?)null, (int?)null));
        d.RowVer.Should().NotBeNullOrEmpty();
        d.DispatchNoteLines.Should().ContainSingle().Which.IssueQty.Should().Be(30);
        (await OnHand(Ol1)).Should().Be(50);
    }

    [Fact]
    public async Task IT_B10_052_Reservation()
    {
        await StockAsync();
        Ok(await Post("mgr", MgDn, Body()));
        var r = await Read("mgr", $"{MgDn}/dispatchable?orderId={O1}");
        LineValue(r, Ol1, "availableQty").Should().Be(20);
        var view = await Q(db => db.Database.SqlQueryRaw<string>(
            $"SELECT (SELECT * FROM dbo.vw_StockBalance WHERE OrderLineId = {Ol1.OrderLineId} AND WarehouseType = 'FINISHED' FOR JSON PATH) AS Value").ToListAsync());
        view[0].Should().Contain(":50").And.Contain(":30");
    }

    [Fact]
    public async Task IT_B10_053_Remaining_Exact()
    {
        await DnAsync();
        Ok(await Post("mgr", MgDn, Body(20)));
        (await Dns(O1)).Should().HaveCount(2);
    }

    [Fact]
    public async Task IT_B10_054_Above_Remaining()
    {
        await DnAsync();
        await Reject("mgr", P, MgDn, Body(21), "409:WAREHOUSE_INSUFFICIENT_STOCK");
    }

    [Fact]
    public async Task IT_B10_055_Zero_Qty()
    {
        await StockAsync();
        await Reject("mgr", P, MgDn, Body(0), "400", "409");
    }

    [Fact]
    public async Task IT_B10_056_Duplicate_Line()
    {
        await StockAsync();
        await Reject("mgr", P, MgDn, Body(lines: [(Ol1.OrderLineId, 5), (Ol1.OrderLineId, 5)]), "400", "409:COMMON_DUPLICATE");
    }

    [Theory]
    [InlineData("IT_B10_057", "deliveryAddress", 0)]
    [InlineData("IT_B10_058", "deliveryAddress", -1)]
    [InlineData("IT_B10_060", "deliveryAddress", 501)]
    [InlineData("IT_B10_061", "note", 1001)]
    [InlineData("IT_B10_062", "deliveryDate", -1)]
    public async Task Create_Bad_Field(string caseId, string field, int length)
    {
        _ = caseId;
        await StockAsync();
        var body = Body();
        if (length < 0) body.Remove(field);
        else body[field] = Str(length);
        await Reject("mgr", P, MgDn, body, "400");
    }

    [Fact]
    public async Task IT_B10_059_Address_500()
    {
        await StockAsync();
        var body = Body();
        body["deliveryAddress"] = Str(500);
        Ok(await Post("mgr", MgDn, body));
        (await Dns(O1)).Single().DeliveryAddress.Should().HaveLength(500);
    }

    [Fact]
    public async Task IT_B10_063_Line_Of_Other_Order()
    {
        await Seeder.StockIn10Async(K.O2, K.Qa2.EmployeeId, Wh, default, (Ol9, 10));
        await Reject("mgr", P, MgDn, Body(lines: (Ol9.OrderLineId, 1)), "409:WAREHOUSE_INVALID_REFERENCE");
    }

    [Fact]
    public async Task IT_B10_064_Cancelled_Order()
    {
        await Seeder.StockIn10Async(K.O3, K.Qa.EmployeeId, Wh, default, (K.O3.L1, 10));
        await Reject("mgr", P, MgDn, Body(orderId: K.O3.O.OrderId, lines: (K.O3.L1.OrderLineId, 5)), "400", "409");
    }

    [Fact]
    public async Task IT_B10_066_Rollback_On_Unknown_Line()
    {
        await StockAsync();
        await Deny("mgr", P, MgDn, Body(lines: [(Ol1.OrderLineId, 5), (999999, 1)]), 400, 404, 409);
    }

    [Fact]
    public async Task IT_B10_067_Admin_Creates()
    {
        await StockAsync();
        Ok(await Post("adm", MgDn, Body()));
        (await Dns(O1)).Should().ContainSingle();
    }

    [Theory]
    [InlineData("IT_B10_068", "wk")]
    [InlineData("IT_B10_069", "acc")]
    public async Task Create_Rbac(string caseId, string who)
    {
        _ = caseId;
        await StockAsync();
        await Rbac(who, P, MgDn, Body(), 403);
    }

    [Fact]
    public async Task IT_B10_070_Cancel()
    {
        var d = await DnAsync();
        Ok(await Post("mgr", $"{MgDn}/{d.DispatchNoteId}/cancel", new { RowVer = B64(d.RowVer) }));
        (await Dn(d.DispatchNoteId)).Status.Should().Be("CANCELLED");
        LineValue(Ok(await Get("mgr", $"{MgDn}/dispatchable?orderId={O1}")), Ol1, "availableQty").Should().Be(50);
    }

    [Fact]
    public async Task IT_B10_071_Cancel_Stale_RowVer()
    {
        var d = await DnAsync();
        var old = B64(d.RowVer);
        d.Note = "đổi";
        await Db.SaveChangesAsync();
        await Reject("mgr", P, $"{MgDn}/{d.DispatchNoteId}/cancel", new { RowVer = old }, "409:COMMON_CONCURRENCY_CONFLICT");
    }

    [Fact]
    public async Task IT_B10_072_Cancel_In_Delivery()
    {
        var d = await DnAsync("IN_DELIVERY");
        await Reject("mgr", P, $"{MgDn}/{d.DispatchNoteId}/cancel", new { RowVer = B64(d.RowVer) }, "409");
    }

    [Fact]
    public async Task IT_B10_073_Cancel_Rbac()
    {
        var d = await DnAsync();
        await Rbac("wk", P, $"{MgDn}/{d.DispatchNoteId}/cancel", new { RowVer = B64(d.RowVer) }, 403);
    }

    [Fact]
    public async Task IT_B10_110_List_Rbac()
    {
        await DnAsync();
        await Rbac("wk", G, MgDn, null, 403);
    }

    [Fact]
    public async Task IT_B10_111_Stock_Consistency()
    {
        await DnAsync("IN_DELIVERY");
        var r = await Read("mgr", $"{MgDn}/dispatchable?orderId={O1}");
        LineValue(r, Ol1, "availableQty").Should().Be(20);
        (await OnHand(Ol1)).Should().Be(20);
        var sum = await Q(db => db.StockTransactions.Where(x => x.StockBalance.OrderLineId == Ol1.OrderLineId && x.StockBalance.WarehouseType == "FINISHED").SumAsync(x => x.QtyChange));
        sum.Should().Be(20);
    }
}
