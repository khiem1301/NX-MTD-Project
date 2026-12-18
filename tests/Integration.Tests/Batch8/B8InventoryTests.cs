using System.Text.Json;
using FluentAssertions;
using Integration.Tests.Batch1;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;
using static Integration.Tests.Batch8.B8Url;

namespace Integration.Tests.Batch8;

/// <summary>IT_B8_086–100 — tồn kho, thẻ kho, NXT, tổ đang giữ.</summary>
public sealed class B8InventoryTests(ITestOutputHelper output) : B8TestBase(output)
{
    private static readonly HttpMethod G = HttpMethod.Get;
    private const string AdmInv = "/api/v1/admin/inventories", MgrInv = "/api/v1/manager/inventories";

    private async Task<JsonElement> M1RowAsync(string who, string url)
    {
        var r = await Read(who, url + "?pageSize=100&keyword=" + K.M1.MaterialCode);
        var rows = r.Items().Where(x => JInt(x, "materialId") == K.M1.MaterialId).ToList();
        rows.Should().NotBeEmpty(r.Body);
        return rows[0];
    }

    [Theory]
    [InlineData("IT_B8_086", "adm", AdmInv)]
    [InlineData("IT_B8_087", "mgr", MgrInv)]
    [InlineData("IT_B8_088", "wk", WkInv)]
    public async Task Inventory_OnHand_Matches_Db(string caseId, string who, string url)
    {
        _ = caseId;
        var row = await M1RowAsync(who, url);
        JDec(row, "onHandQty").Should().Be(await OnHand(K.M1.MaterialId));
    }

    [Fact]
    public async Task IT_B8_089_NoOrder_Scope()
    {
        await Seeder.PostAsync8("MATERIAL", K.M3.MaterialId, null, null, "MATERIAL_RECEIPT", K.O1.OrderId, 7, T);
        var r = await Read("wk", $"{WkInv}?orderScope=NO_ORDER&pageSize=100");
        var ids = r.Items().Select(x => JInt(x, "materialId")).ToList();
        ids.Should().NotContain(K.M1.MaterialId, "M1 gắn đơn O1");
        ids.Should().Contain(K.M3.MaterialId, r.Body);
    }

    [Fact]
    public async Task IT_B8_090_Unknown_WarehouseType()
    {
        var before = await Snap();
        var r = await Get("wk", $"{WkInv}?warehouseType=XYZ");
        Expect(r, "400", "200");
        if (r.Code == 200) r.Items().Should().BeEmpty();
        await Same(before);
    }

    [Fact]
    public async Task IT_B8_091_Stock_Card_Running_Balance()
    {
        var (i, l) = await I1Async();
        Ok(await Post("tl_c", $"{TlI}/{i.MaterialIssueId}/confirm", Lines(CL(l[0].MaterialIssueLineId, 100), CL(l[1].MaterialIssueLineId, 200))));
        var (rt, rl) = await Rt1Async();
        Ok(await Post("wk", $"{WkR}/{rt.MaterialReturnId}/confirm", Lines(RL(rl[0].MaterialReturnLineId, 20), RL(rl[1].MaterialReturnLineId, 5))));

        var r = await Read("wk", $"{WkInv}/stock-card?warehouseType=MATERIAL&materialId={K.M1.MaterialId}");
        var items = r.Items();
        if (items.Count == 0 && B1Json.Prop(r.Data, "transactions") is { ValueKind: JsonValueKind.Array } arr) items = arr.EnumerateArray().ToList();
        items.Should().NotBeEmpty(r.Body);
        var changes = items.Select(x => (Change: JDec(x, "qtyChange")!.Value, After: JDec(x, "balanceAfter")!.Value)).ToList();
        if (changes.Count > 1 && changes[0].After - changes[0].Change != 0) changes.Reverse();
        var running = 0m;
        foreach (var c in changes) { running += c.Change; c.After.Should().Be(running, r.Body); }
        running.Should().Be(await OnHand(K.M1.MaterialId));
        (await Q(db => db.StockTransactions.CountAsync(x => x.StockBalance.MaterialId == K.M1.MaterialId && x.StockBalance.WarehouseType == "MATERIAL"))).Should().Be(changes.Count);
    }

    [Fact]
    public Task IT_B8_092_Stock_Card_Without_Material() => Deny("wk", G, $"{WkInv}/stock-card?warehouseType=MATERIAL", null, 400);

    [Fact]
    public async Task IT_B8_093_Nxt_Report_Balances()
    {
        await ReceivedAsync(TC, K.M1.MaterialId, 20, new DateOnly(2026, 12, 10));
        var r = await Read("wk", $"{WkInv}/nxt-report?warehouseType=MATERIAL&orderId={K.O1.OrderId}&fromDate=2026-12-01&toDate=2026-12-31");
        var rows = r.Items();
        rows.Should().NotBeEmpty(r.Body);
        foreach (var x in rows)
        {
            var open = JDec(x, "openingQty") ?? JDec(x, "openingBalance");
            var rin = JDec(x, "inQty") ?? JDec(x, "receivedQty") ?? JDec(x, "importQty");
            var rout = JDec(x, "outQty") ?? JDec(x, "issuedQty") ?? JDec(x, "exportQty");
            var close = JDec(x, "closingQty") ?? JDec(x, "closingBalance");
            (open + rin - Math.Abs(rout!.Value)).Should().Be(close, r.Body);
        }

        var m1 = rows.Single(x => JInt(x, "materialId") == K.M1.MaterialId);
        Math.Abs((JDec(m1, "outQty") ?? JDec(m1, "issuedQty") ?? JDec(m1, "exportQty"))!.Value).Should().Be(20);
    }

    [Fact]
    public Task IT_B8_094_Nxt_Report_Without_Params() => Deny("wk", G, $"{WkInv}/nxt-report", null, 400);

    [Fact]
    public Task IT_B8_095_Nxt_Report_Reversed_Range() =>
        Deny("wk", G, $"{WkInv}/nxt-report?orderId={K.O1.OrderId}&fromDate=2026-12-31&toDate=2026-12-01", null, 400);

    [Fact]
    public async Task IT_B8_096_Team_Holdings()
    {
        await ReceivedAsync(TC, K.M1.MaterialId, 100);
        var (rt, rl) = await B8Data.ReturnAsync(Db, K, TC, (K.M1.MaterialId, 20m));
        Ok(await Post("wk", $"{WkR}/{rt.MaterialReturnId}/confirm", Lines(RL(rl[0].MaterialReturnLineId, 20))));
        var r = await Read("mgr", $"{MgrInv}/team-holdings?teamId={TC}&orderId={K.O1.OrderId}");
        var m1 = r.Items().Where(x => JInt(x, "materialId") == K.M1.MaterialId).ToList();
        // Đặc tả mới: team-holdings trả số bán thành phẩm đang giữ của tổ may, không còn là NVL; nên không có dòng NVL nào.
        m1.Should().BeEmpty(r.Body);
    }

    [Fact]
    public async Task IT_B8_097_Reserved_And_Available_Match_View()
    {
        await I1Async();
        var row = await M1RowAsync("wk", WkInv);
        var v = await Q(db => db.Database.SqlQueryRaw<ViewRow>(
            "SELECT OnHandQty, ReservedQty, AvailableQty FROM dbo.vw_StockBalance WHERE WarehouseType = 'MATERIAL' AND MaterialId = {0}", K.M1.MaterialId).ToListAsync());
        v.Should().ContainSingle();
        (JDec(row, "reservedQty"), JDec(row, "availableQty")).Should().Be((v[0].ReservedQty, v[0].AvailableQty));
        v[0].OnHandQty.Should().Be(await OnHand(K.M1.MaterialId));
        v[0].AvailableQty.Should().Be(v[0].OnHandQty - v[0].ReservedQty);
    }

    private sealed class ViewRow
    {
        public decimal OnHandQty { get; set; }
        public decimal ReservedQty { get; set; }
        public decimal AvailableQty { get; set; }
    }

    [Theory]
    [InlineData("IT_B8_098", "tl_c", MgrInv)]
    [InlineData("IT_B8_099", "mgr", AdmInv)]
    [InlineData("IT_B8_100", "wkr", WkInv + "/stock-card?warehouseType=MATERIAL&materialId=0")]
    public Task Inventory_Forbidden(string caseId, string who, string url)
    {
        _ = caseId;
        return Rbac(who, G, url.Replace("materialId=0", $"materialId={K.M1.MaterialId}"), null, 403);
    }
}
