using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;
using static Integration.Tests.Batch8.B8Url;

namespace Integration.Tests.Batch8;

/// <summary>IT_B8_101–113, 115–132 — kiểm kê.</summary>
public sealed class B8StocktakeTests(ITestOutputHelper output) : B8TestBase(output)
{
    private static readonly HttpMethod P = HttpMethod.Post, G = HttpMethod.Get, U = HttpMethod.Put;

    private static object SL(int materialId, decimal? counted, string? note = null) => new { MaterialId = materialId, CountedQty = counted, Note = note };

    private Dictionary<string, object?> Body(params object[] lines) => new()
    {
        ["warehouseType"] = "MATERIAL", ["scope"] = "Kho vải", ["stocktakeDate"] = T,
        ["lines"] = lines.Length > 0 ? lines : [SL(K.M1.MaterialId, 495, "Hao hụt"), SL(K.M2.MaterialId, null)],
    };

    private Task<List<StocktakeLine>> KkLinesAsync(int id) =>
        Q(db => db.StocktakeLines.AsNoTracking().Include(x => x.StockBalance).Where(x => x.StocktakeId == id).ToListAsync());

    private static string Approve(Stocktake s, string prefix = MgrSt) => $"{prefix}/{s.StocktakeId}/approve";
    private static string Return(Stocktake s) => $"{MgrSt}/{s.StocktakeId}/return";

    private async Task<Stocktake> ReturnedKkAsync()
    {
        var s = await Kk1Async();
        s.Status = "RETURNED";
        s.ReturnReason = "Đếm lại";
        await Db.SaveChangesAsync();
        return s;
    }

    private async Task<Stocktake> ApprovedKkAsync()
    {
        var s = await Kk1Async();
        Ok(await Post("mgr", Approve(s)));
        return s;
    }

    [Fact]
    public async Task IT_B8_101_Create_Stocktake()
    {
        await Reject("wk", P, WkSt, Body(SL(K.M1.MaterialId, 495)), "400:WAREHOUSE_INVALID_REFERENCE"); // dòng lệch phải có lý do
        var r = Ok(await Post("wk", WkSt, Body()));
        var s = await KkAsync(IdOf(r, "stocktakeId"));
        s.StocktakeCode.Should().StartWith("KK");
        s.Status.Should().Be("PENDING_APPROVAL");
        var l = await KkLinesAsync(s.StocktakeId);
        var m1 = l.Single(x => x.StockBalance.MaterialId == K.M1.MaterialId);
        var m2 = l.Single(x => x.StockBalance.MaterialId == K.M2.MaterialId);
        (m1.BookQty, m1.DifferenceQty).Should().Be((500m, -5m));
        (m2.BookQty, m2.CountedQty, m2.DifferenceQty).Should().Be((1000m, (decimal?)null, 0m));
        (await OnHand(K.M1.MaterialId)).Should().Be(500);
    }

    [Fact]
    public Task IT_B8_102_Duplicate_Item() => Reject("wk", P, WkSt, Body(SL(K.M1.MaterialId, 495), SL(K.M1.MaterialId, 494)), "409:WAREHOUSE_INVALID_REFERENCE");

    [Fact]
    public Task IT_B8_103_Negative_Count() => Deny("wk", P, WkSt, Body(SL(K.M1.MaterialId, -1)), 400, 409);

    [Fact]
    public async Task IT_B8_104_Scope_300()
    {
        var body = Body();
        body["scope"] = Str(300);
        var r = Ok(await Post("wk", WkSt, body));
        (await KkAsync(IdOf(r, "stocktakeId"))).Scope.Should().HaveLength(300);
    }

    [Fact]
    public Task IT_B8_105_Scope_301()
    {
        var body = Body();
        body["scope"] = Str(301);
        return Deny("wk", P, WkSt, body, 400);
    }

    [Fact]
    public Task IT_B8_106_Line_Note_301() => Deny("wk", P, WkSt, Body(SL(K.M1.MaterialId, 495, Str(301))), 400);

    [Fact]
    public async Task IT_B8_107_Finished_Stocktake()
    {
        await Seeder.PostAsync8("FINISHED", null, K.Ol1.OrderLineId, null, "FG_HANDOVER", K.O1.OrderId, 10, T);
        var body = Body(new { OrderLineId = K.Ol1.OrderLineId, CountedQty = 10 });
        body["warehouseType"] = "FINISHED";
        var r = Ok(await Post("wk", WkSt, body));
        (await KkAsync(IdOf(r, "stocktakeId"))).WarehouseType.Should().Be("FINISHED");
    }

    [Fact]
    public Task IT_B8_108_Finished_With_Material_Line()
    {
        var body = Body(SL(K.M1.MaterialId, 10));
        body["warehouseType"] = "FINISHED";
        return Deny("wk", P, WkSt, body, 400, 409);
    }

    [Fact]
    public async Task IT_B8_109_Item_Without_Balance()
    {
        var r = Ok(await Post("wk", WkSt, Body(SL(K.M3.MaterialId, 7, "Hàng chưa vào sổ"))));
        var line = (await KkLinesAsync(IdOf(r, "stocktakeId"))).Single();
        (line.StockBalance.MaterialId, line.StockBalance.OnHandQty, line.BookQty, line.DifferenceQty).Should().Be((K.M3.MaterialId, 0m, 0m, 7m));
    }

    [Fact]
    public Task IT_B8_110_Missing_Date()
    {
        var body = Body();
        body.Remove("stocktakeDate");
        return Deny("wk", P, WkSt, body, 400);
    }

    [Theory]
    [InlineData("IT_B8_111", "mgr", MgrSt)]
    [InlineData("IT_B8_112", "adm", AdmSt)]
    public async Task Approve_Posts_Difference(string caseId, string who, string prefix)
    {
        _ = caseId;
        var s = await Kk1Async();
        Ok(await Post(who, Approve(s, prefix)));
        var after = await KkAsync(s.StocktakeId);
        after.Status.Should().Be("APPROVED");
        after.ApprovedAt.Should().NotBeNull();
        var st = await StAsync("STOCKTAKE", s.StocktakeId);
        st.Should().ContainSingle();
        (st[0].QtyChange, st[0].StockBalance.MaterialId).Should().Be((-5m, K.M1.MaterialId));
        (await OnHand(K.M1.MaterialId)).Should().Be(495);
        (await OnHand(K.M2.MaterialId)).Should().Be(1000);
    }

    [Fact]
    public async Task IT_B8_113_Approve_Twice()
    {
        var s = await ApprovedKkAsync();
        await Deny("mgr", P, Approve(s), null, 409);
        (await StAsync("STOCKTAKE", s.StocktakeId)).Should().ContainSingle();
        (await OnHand(K.M1.MaterialId)).Should().Be(495);
    }

    [Fact]
    public async Task IT_B8_115_Approve_Count_Zero()
    {
        var s = await B8Data.StocktakeAsync(Db, (K.M1.MaterialId, 0m));
        Ok(await Post("mgr", Approve(s)));
        (await OnHand(K.M1.MaterialId)).Should().Be(0);
        (await StAsync("STOCKTAKE", s.StocktakeId)).Single().BalanceAfter.Should().Be(0);
    }

    [Fact]
    public async Task IT_B8_116_Approve_After_Stock_Dropped()
    {
        var s = await Kk1Async();
        await ReceivedAsync(TC, K.M1.MaterialId, 497);
        var before = await Snap();
        var r = await Post("mgr", Approve(s));
        Expect(r, "200", "409:WAREHOUSE_INSUFFICIENT_STOCK");
        (await OnHand(K.M1.MaterialId)).Should().BeGreaterThanOrEqualTo(0);
        if (r.Code == 200) return;
        await Same(before);
        (await KkAsync(s.StocktakeId)).Status.Should().Be("PENDING_APPROVAL");
    }

    [Fact]
    public async Task IT_B8_117_Approve_Unknown() =>
        await Deny("mgr", P, $"{MgrSt}/{await Q(async db => (await db.Stocktakes.MaxAsync(x => (int?)x.StocktakeId) ?? 0) + 1_000_000)}/approve", null, 404);

    [Fact]
    public async Task IT_B8_118_Return_Stocktake()
    {
        var s = await Kk1Async();
        Ok(await Post("mgr", Return(s), new { Reason = "Đếm lại kệ B" }));
        var after = await KkAsync(s.StocktakeId);
        (after.Status, after.ReturnReason).Should().Be(("RETURNED", "Đếm lại kệ B"));
        (await OnHand(K.M1.MaterialId)).Should().Be(500);
        (await StAsync("STOCKTAKE", s.StocktakeId)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("IT_B8_119", 0)]
    [InlineData("IT_B8_120", 501)]
    public async Task Invalid_Return_Reason(string caseId, int length)
    {
        _ = caseId;
        var s = await Kk1Async();
        await Deny("mgr", P, Return(s), new { Reason = Str(length) }, 400);
        (await KkAsync(s.StocktakeId)).Status.Should().Be("PENDING_APPROVAL");
    }

    [Fact]
    public async Task IT_B8_121_Return_Approved()
    {
        var s = await ApprovedKkAsync();
        await Deny("mgr", P, Return(s), new { Reason = "x" }, 409);
        (await KkAsync(s.StocktakeId)).Status.Should().Be("APPROVED");
    }

    [Fact]
    public async Task IT_B8_122_Resubmit_Returned()
    {
        var s = await ReturnedKkAsync();
        Ok(await Put("wk", $"{WkSt}/{s.StocktakeId}", Body(SL(K.M1.MaterialId, 498, "Đếm lại"))));
        (await KkAsync(s.StocktakeId)).Status.Should().Be("PENDING_APPROVAL");
        var m1 = (await KkLinesAsync(s.StocktakeId)).Where(x => x.StockBalance.MaterialId == K.M1.MaterialId).ToList();
        m1.Should().ContainSingle();
        (m1[0].CountedQty, m1[0].DifferenceQty).Should().Be((498m, -2m));
    }

    [Fact]
    public async Task IT_B8_123_Put_Approved()
    {
        var s = await ApprovedKkAsync();
        await Deny("wk", U, $"{WkSt}/{s.StocktakeId}", Body(), 409);
    }

    [Fact]
    public async Task IT_B8_124_Put_Pending()
    {
        // Đặc tả mới: phiếu chờ duyệt vẫn sửa được (như phiếu bị trả lại).
        var s = await Kk1Async();
        Ok(await Put("wk", $"{WkSt}/{s.StocktakeId}", Body()));
        (await KkAsync(s.StocktakeId)).Status.Should().Be("PENDING_APPROVAL");
    }

    [Fact]
    public async Task IT_B8_125_Put_Duplicate_Rolls_Back()
    {
        var s = await ReturnedKkAsync();
        await Deny("wk", U, $"{WkSt}/{s.StocktakeId}", Body(SL(K.M1.MaterialId, 498), SL(K.M1.MaterialId, 497)), 400, 409);
        (await KkAsync(s.StocktakeId)).Status.Should().Be("RETURNED");
    }

    [Fact]
    public async Task IT_B8_126_List_Filters()
    {
        var s = await Kk1Async();
        var approved = await ApprovedKkAsync();
        var r = await Read("adm", $"{AdmSt}?status=PENDING_APPROVAL&warehouseType=MATERIAL&pageSize=100");
        var ids = IdSet(r, "stocktakeId");
        ids.Should().Contain(s.StocktakeId).And.NotContain(approved.StocktakeId);
        (await Q(db => db.Stocktakes.AsNoTracking().Where(x => ids.Contains(x.StocktakeId)).ToListAsync()))
            .Should().OnlyContain(x => x.Status == "PENDING_APPROVAL" && x.WarehouseType == "MATERIAL");
        foreach (var item in r.Items())
            if (Integration.Tests.Batch1.B1Json.Prop(item, "lines") is { ValueKind: System.Text.Json.JsonValueKind.Array } lines)
                lines.EnumerateArray().Should().OnlyContain(l => JDec(l, "differenceQty") != null);
    }

    [Fact]
    public async Task IT_B8_127_Detail_Matches_Db()
    {
        var s = await Kk1Async();
        var r = await Read("wk", $"{WkSt}/{s.StocktakeId}");
        var lines = Integration.Tests.Batch1.B1Json.Prop(r.Data, "lines")!.Value.EnumerateArray().ToList();
        var db = await KkLinesAsync(s.StocktakeId);
        lines.Should().HaveCount(db.Count);
        foreach (var d in db)
        {
            var x = lines.Single(l => JInt(l, "materialId") == d.StockBalance.MaterialId);
            (JDec(x, "bookQty"), JDec(x, "countedQty"), JDec(x, "differenceQty")).Should().Be((d.BookQty, d.CountedQty, d.DifferenceQty), r.Body);
        }
    }

    [Theory]
    [InlineData("IT_B8_128", "wk", "POST", "/api/v1/manager/stocktakes/{id}/approve", 403)]
    [InlineData("IT_B8_129", "mgr", "POST", "/api/v1/warehouse-keeper/stocktakes", 403)]
    [InlineData("IT_B8_130", "adm", "POST", "/api/v1/warehouse-keeper/stocktakes", 403)]
    [InlineData("IT_B8_131", "tl_c", "POST", "/api/v1/admin/stocktakes/{id}/approve", 403)]
    [InlineData("IT_B8_132", "anonymous", "GET", "/api/v1/manager/stocktakes", 401)]
    public async Task Stocktake_Rbac(string caseId, string who, string method, string url, int code)
    {
        _ = caseId;
        var s = await Kk1Async();
        await Rbac(who, new HttpMethod(method), url.Replace("{id}", s.StocktakeId.ToString()), url.EndsWith("stocktakes") && method == "POST" ? Body() : null, code);
    }
}
