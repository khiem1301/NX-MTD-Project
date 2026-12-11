using System.Text.Json;
using ClosedXML.Excel;
using FluentAssertions;
using Integration.Tests.Batch1;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;

namespace Integration.Tests.Batch2;

/// <summary>IT_B2_201–222 — Delta: S8 đơn mua của nhà cung cấp và sheet "NVL" của Excel bundle (parse / check).</summary>
public sealed class B2DeltaTests(ITestOutputHelper output) : B2TestBase(output)
{
    private string P => A + "products/";

    // ------------------------------------------------------------------ SEED-S8

    private sealed record S8(Supplier Sa, Supplier Sb, Supplier Sc, PurchaseOrder Po1, PurchaseOrder Po2, PurchaseOrder Po3, PurchaseOrderLine L1, PurchaseOrderLine L2);

    private async Task<PurchaseOrder> PoAsync(Supplier s, int? orderId, string goods = PurchaseGoodsStatuses.Ordered)
    {
        var po = new PurchaseOrder
        {
            PoCode = "PO-S8-" + Guid.NewGuid().ToString("N")[..8], OrderId = orderId, SupplierId = s.SupplierId,
            GoodsStatus = goods, PaymentStatus = PurchaseOrderStatuses.Unpaid,
            OrderDate = goods == PurchaseOrderStatuses.PendingFinalisation ? null : Clock.Today.AddDays(-3), CreatedAt = Clock.Now.AddDays(-3),
        };
        Db.PurchaseOrders.Add(po);
        await Db.SaveChangesAsync();
        return po;
    }

    private async Task<PurchaseOrderLine> LineAsync(PurchaseOrder po, decimal qty, int? materialId = null, int? orderMaterialId = null)
    {
        var line = new PurchaseOrderLine { PurchaseOrderId = po.PurchaseOrderId, MaterialId = materialId, OrderMaterialId = orderMaterialId, OrderedQty = qty, UnitPrice = 1_000m };
        Db.PurchaseOrderLines.Add(line);
        await Db.SaveChangesAsync();
        return line;
    }

    private async Task<S8> SeedS8Async()
    {
        Supplier New(string n) => new() { SupplierName = $"{n} {Guid.NewGuid().ToString("N")[..6]}", Status = RecordStatus.Active, CreatedAt = Clock.Now };
        var (sa, sb, sc) = (New("SA"), New("SB"), New("SC"));
        Db.Suppliers.AddRange(sa, sb, sc);
        var om3 = new OrderMaterial { OrderId = B.Od1.OrderId, MaterialId = B.Ma3.MaterialId, RequiredQty = 500m, CustomerQty = 0m };
        Db.OrderMaterials.Add(om3);
        await Db.SaveChangesAsync();
        var po1 = await PoAsync(sa, B.Od1.OrderId);
        var l1 = await LineAsync(po1, 100m, orderMaterialId: B.Ma1OrderMaterial.OrderMaterialId);
        var l2 = await LineAsync(po1, 500m, orderMaterialId: om3.OrderMaterialId);
        var po2 = await PoAsync(sa, null);
        await LineAsync(po2, 200m, materialId: B.Ma1.MaterialId);
        var po3 = await PoAsync(sb, null);
        await LineAsync(po3, 10m, materialId: B.Ma1.MaterialId);
        return new S8(sa, sb, sc, po1, po2, po3, l1, l2);
    }

    private static string Url(int supplierId) => $"{A}suppliers/{supplierId}/purchase-orders";

    private async Task<(int, int)> PoCountsAsync()
    {
        await using var db = NewDb();
        return (await db.PurchaseOrders.AsNoTracking().CountAsync(), await db.PurchaseOrderLines.AsNoTracking().CountAsync());
    }

    private static HashSet<int> PoIds(Api r) => r.Items().Select(i => B1Json.Int(i, "purchaseOrderId")!.Value).ToHashSet();

    private static JsonElement PoItem(Api r, int id) => r.Items().Single(i => B1Json.Int(i, "purchaseOrderId") == id);

    private static JsonElement LineItem(JsonElement po, int lineId) =>
        B1Json.Prop(po, "lines")!.Value.EnumerateArray().Single(l => B1Json.Int(l, "purchaseOrderLineId") == lineId);

    // ------------------------------------------------------------------ S8

    [Fact]
    public async Task IT_B2_201_Supplier_PurchaseOrders_Lists_Only_Own_Orders_With_Lines()
    {
        var s = await SeedS8Async();
        var before = await PoCountsAsync();
        var r = await GetAsync(Url(s.Sa.SupplierId), await TkAdm());
        r.Code.Should().Be(200, r.ToString());
        PoIds(r).Should().BeEquivalentTo(new[] { s.Po1.PurchaseOrderId, s.Po2.PurchaseOrderId });
        foreach (var po in r.Items())
            foreach (var f in new[] { "purchaseOrderId", "poCode", "orderCode", "orderDate", "goodsStatus", "paymentStatus", "lines" })
                B1Json.Prop(po, f).Should().NotBeNull($"thiếu trường {f}: {r.Body}");
        var p1 = PoItem(r, s.Po1.PurchaseOrderId);
        B1Json.Prop(p1, "lines")!.Value.GetArrayLength().Should().Be(2);
        foreach (var (line, mat, qty) in new[] { (s.L1, B.Ma1, 100m), (s.L2, B.Ma3, 500m) })
        {
            var l = LineItem(p1, line.PurchaseOrderLineId);
            B1Json.Str(l, "materialCode").Should().Be(mat.MaterialCode);
            B1Json.Str(l, "materialName").Should().Be(mat.MaterialName);
            B1Json.Str(l, "unit").Should().Be(mat.Unit);
            (B1Json.Str(l, "color") ?? "").Should().Be(mat.Color ?? "");
            B1Json.Dec(l, "orderedQty").Should().Be(qty);
            B1Json.Dec(l, "receivedQty").Should().Be(0m);
            B1Json.Dec(l, "notReplenishedQty").Should().Be(0m);
        }

        (await PoCountsAsync()).Should().Be(before);
    }

    [Fact]
    public async Task IT_B2_202_Supplier_Without_PurchaseOrders_Returns_Empty()
    {
        var s = await SeedS8Async();
        var before = await PoCountsAsync();
        var r = await GetAsync(Url(s.Sc.SupplierId), await TkAdm());
        r.Code.Should().Be(200, r.ToString());
        r.Items().Should().BeEmpty();
        if (r.Data.ValueKind == JsonValueKind.Object && B1Json.Prop(r.Data, "totalCount") is not null)
            B1Json.Int(r.Data, "totalCount").Should().Be(0);
        (await PoCountsAsync()).Should().Be(before);
    }

    [Fact]
    public async Task IT_B2_203_Reserve_PurchaseOrder_Has_Null_OrderCode()
    {
        var s = await SeedS8Async();
        var before = await PoCountsAsync();
        var r = await GetAsync(Url(s.Sa.SupplierId), await TkAdm());
        r.Code.Should().Be(200, r.ToString());
        B1Json.Str(PoItem(r, s.Po2.PurchaseOrderId), "orderCode").Should().BeNull();
        B1Json.Str(PoItem(r, s.Po1.PurchaseOrderId), "orderCode").Should().Be(B.Od1.OrderCode);
        (await PoCountsAsync()).Should().Be(before);
    }

    [Fact]
    public async Task IT_B2_204_ReceivedQty_Counts_Confirmed_Receipts_Only()
    {
        var s = await SeedS8Async();
        foreach (var (status, qty) in new[] { (ReceiptStatuses.Confirmed, 60m), (ReceiptStatuses.Pending, 20m) })
        {
            var receipt = new MaterialReceipt
            {
                ReceiptCode = "GRN-S8-" + Guid.NewGuid().ToString("N")[..8], OrderId = B.Od1.OrderId, PurchaseOrderId = s.Po1.PurchaseOrderId, Source = MaterialSources.Supplier,
                ReceiptDate = Clock.Today.AddDays(-1), Status = status, SubmittedAt = Clock.Now.AddDays(-1),
                ConfirmedBy = status == ReceiptStatuses.Confirmed ? S0.Wh.EmployeeId : null,
                ConfirmedAt = status == ReceiptStatuses.Confirmed ? Clock.Now : null,
            };
            Db.MaterialReceipts.Add(receipt);
            await Db.SaveChangesAsync();
            Db.MaterialReceiptLines.Add(new MaterialReceiptLine
            {
                MaterialReceiptId = receipt.MaterialReceiptId, PurchaseOrderLineId = s.L1.PurchaseOrderLineId,
                OrderMaterialId = B.Ma1OrderMaterial.OrderMaterialId, AcceptedQty = qty,
            });
            await Db.SaveChangesAsync();
        }

        var before = await PoCountsAsync();
        var r = await GetAsync(Url(s.Sa.SupplierId), await TkAdm());
        r.Code.Should().Be(200, r.ToString());
        var l1 = LineItem(PoItem(r, s.Po1.PurchaseOrderId), s.L1.PurchaseOrderLineId);
        B1Json.Dec(l1, "receivedQty").Should().Be(60m);
        B1Json.Dec(l1, "notReplenishedQty").Should().Be(0m, "DB không có thiếu giao NO_REPLENISH");
        (await PoCountsAsync()).Should().Be(before);
    }

    [Fact]
    public async Task IT_B2_205_Pending_Finalisation_PurchaseOrder_Is_Excluded()
    {
        var s = await SeedS8Async();
        var po4 = await PoAsync(s.Sa, null, PurchaseOrderStatuses.PendingFinalisation);
        await LineAsync(po4, 5m, materialId: B.Ma1.MaterialId);
        var before = await PoCountsAsync();
        var r = await GetAsync(Url(s.Sa.SupplierId), await TkAdm());
        r.Code.Should().Be(200, r.ToString());
        PoIds(r).Should().NotContain(po4.PurchaseOrderId);
        PoIds(r).Should().Contain(new[] { s.Po1.PurchaseOrderId, s.Po2.PurchaseOrderId });
        (await PoCountsAsync()).Should().Be(before);
    }

    [Fact]
    public async Task IT_B2_206_Discontinued_Supplier_Still_Returns_History()
    {
        var s = await SeedS8Async();
        s.Sa.Status = RecordStatus.Discontinued;
        s.Sa.DiscontinueReason = "Ngừng hợp tác";
        await Db.SaveChangesAsync();
        var before = await PoCountsAsync();
        var r = await GetAsync(Url(s.Sa.SupplierId), await TkAdm());
        r.Code.Should().Be(200, r.ToString());
        PoIds(r).Should().BeEquivalentTo(new[] { s.Po1.PurchaseOrderId, s.Po2.PurchaseOrderId });
        (await PoCountsAsync()).Should().Be(before);
    }

    [Fact]
    public async Task IT_B2_207_PurchaseOrders_Paging()
    {
        var s = await SeedS8Async();
        var po = await PoAsync(s.Sa, null);
        await LineAsync(po, 1m, materialId: B.Ma1.MaterialId);
        var before = await PoCountsAsync();
        var token = await TkAdm();
        var p1 = await GetAsync(Url(s.Sa.SupplierId) + "?page=1&pageSize=2", token);
        var p2 = await GetAsync(Url(s.Sa.SupplierId) + "?page=2&pageSize=2", token);
        p1.Code.Should().Be(200, p1.ToString());
        p2.Code.Should().Be(200, p2.ToString());
        p1.Items().Should().HaveCount(2);
        p2.Items().Should().HaveCount(1);
        PoIds(p1).Concat(PoIds(p2)).Should().OnlyHaveUniqueItems();
        (await PoCountsAsync()).Should().Be(before);
    }

    [Fact]
    public async Task IT_B2_208_Unknown_Supplier_Returns_404()
    {
        var before = await PoCountsAsync();
        var r = await GetAsync(Url(await MissingIdAsync()), await TkAdm());
        r.Code.Should().Be(404, r.ToString());
        r.Root.GetProperty("success").GetBoolean().Should().BeFalse();
        (await PoCountsAsync()).Should().Be(before);
    }

    [Fact]
    public async Task IT_B2_209_Non_Numeric_Supplier_Id_Returns_404()
    {
        var before = await PoCountsAsync();
        var r = await GetAsync(A + "suppliers/abc/purchase-orders", await TkAdm());
        r.Code.Should().Be(404, r.ToString());
        (await PoCountsAsync()).Should().Be(before);
    }

    [Fact]
    public async Task IT_B2_210_Manager_Is_Forbidden()
    {
        var s = await SeedS8Async();
        var before = await PoCountsAsync();
        var r = await GetAsync(Url(s.Sa.SupplierId), await TkMgr());
        r.Code.Should().Be(403, r.ToString());
        (await PoCountsAsync()).Should().Be(before);
    }

    [Fact]
    public async Task IT_B2_211_Accountant_And_WarehouseKeeper_Are_Forbidden()
    {
        var s = await SeedS8Async();
        var before = await PoCountsAsync();
        foreach (var token in new[] { await TkAcc(), await TkWk() })
        {
            var r = await GetAsync(Url(s.Sa.SupplierId), token);
            r.Code.Should().Be(403, r.ToString());
        }

        (await PoCountsAsync()).Should().Be(before);
    }

    [Fact]
    public async Task IT_B2_212_Anonymous_Is_Unauthorized()
    {
        var s = await SeedS8Async();
        var before = await PoCountsAsync();
        var r = await GetAsync(Url(s.Sa.SupplierId), null);
        r.Code.Should().Be(401, r.ToString());
        (await PoCountsAsync()).Should().Be(before);
    }

    // ------------------------------------------------------------------ Excel sheet "NVL"

    private static byte[] NvlFile(params object?[][] rows)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("NVL");
        var headers = new[] { "Mã NVL", "Tên NVL", "Loại", "Đơn vị", "Màu", "Khổ vải (m)" };
        for (var c = 0; c < headers.Length; c++) ws.Cell(1, c + 1).Value = headers[c];
        for (var r = 0; r < rows.Length; r++)
            for (var c = 0; c < rows[r].Length; c++)
                ws.Cell(r + 2, c + 1).Value = rows[r][c] switch { null => Blank.Value, decimal d => d, var v => v.ToString() };
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private object?[][] ThreeRows(object? width2 = null) =>
    [
        [B.Ma1.MaterialCode, "Kaki", "FABRIC", "m", "Đen", 1.5m],
        [B.Ma3.MaterialCode, B.Ma3.MaterialName, "TRIM", B.Ma3.Unit, B.Ma3.Color, width2],
        ["NEW-01", "Vải mới NEW-01", "FABRIC", "m", "Xanh", 1.6m],
    ];

    private static List<JsonElement> Arr(JsonElement data, string name) => B1Json.Prop(data, name)!.Value.EnumerateArray().ToList();

    private static object Mat(int n, string code, string? name, string? type, string? unit, string? color, decimal? width) =>
        new { RowNumber = n, MaterialCode = code, MaterialName = name, MaterialType = type, Unit = unit, Color = color, WidthM = width, ParseError = (string?)null };

    private object MatMa1(int n, string? name = null, string? color = null, decimal width = 1.50m) =>
        Mat(n, B.Ma1.MaterialCode, name ?? B.Ma1.MaterialName, "FABRIC", B.Ma1.Unit, color ?? B.Ma1.Color, width);

    private static object OrderRow(int n, string code) =>
        new { RowNumber = n, MaterialCode = code, RequiredQty = 10m, CustomerQty = 0m, Note = (string?)null, ParseError = (string?)null, MaterialName = "NVL " + code, Unit = "m" };

    private static object Check(int? productId, int? orderId, object[]? materials = null, object[]? orderMaterials = null, object[]? pending = null) => new
    {
        ProductId = productId, OrderId = orderId, Replace = false, PendingMaterials = pending,
        Bundle = new
        {
            HasProducts = false, Products = Array.Empty<object>(),
            Spec = new
            {
                HasComponents = false, Components = Array.Empty<object>(), HasNorms = false, Norms = Array.Empty<object>(),
                HasMarkerGroups = false, MarkerGroups = Array.Empty<object>(), HasOrderMarkers = false, OrderMarkers = Array.Empty<object>(),
                SizeColumns = Array.Empty<string>(),
            },
            HasOrderMaterials = orderMaterials is not null, OrderMaterials = orderMaterials ?? [],
            HasMaterials = materials is not null, Materials = materials,
        },
    };

    private static List<JsonElement> OrderRows(Api r) => Arr(B1Json.Prop(r.Data, "orderMaterials")!.Value, "rows");

    [Fact]
    public async Task IT_B2_213_Parse_Reads_Nvl_Sheet()
    {
        var token = await TkAdm();
        var materials = await CountAllAsync("Material");
        var r = await UploadXlsxAsync(P + "excel/parse", token, NvlFile(ThreeRows()), "nvl.xlsx");
        r.Code.Should().Be(200, r.ToString());
        B1Json.Bool(r.Data, "hasMaterials").Should().BeTrue(r.Body);
        var rows = Arr(r.Data, "materials");
        rows.Should().HaveCount(3);
        foreach (var row in rows)
        {
            foreach (var f in new[] { "rowNumber", "materialCode", "materialName", "materialType", "unit", "color", "widthM" })
                B1Json.Prop(row, f).Should().NotBeNull($"thiếu trường {f}: {r.Body}");
            B1Json.Str(row, "parseError").Should().BeNull(r.Body);
        }

        B1Json.Dec(rows.Single(x => B1Json.Str(x, "materialCode") == B.Ma1.MaterialCode), "widthM").Should().Be(1.5m);
        rows.Select(x => B1Json.Str(x, "materialCode")).Should().Contain("NEW-01");
        (await CountAllAsync("Material")).Should().Be(materials);
    }

    [Fact]
    public async Task IT_B2_214_Parse_Bad_Width_Marks_Only_That_Row()
    {
        var token = await TkAdm();
        var before = await SnapshotB2Async();
        var r = await UploadXlsxAsync(P + "excel/parse", token, NvlFile(ThreeRows("abc")), "nvl.xlsx");
        r.Code.Should().Be(200, r.ToString());
        var rows = Arr(r.Data, "materials");
        rows.Should().HaveCount(3);
        B1Json.Str(rows.Single(x => B1Json.Str(x, "materialCode") == B.Ma3.MaterialCode), "parseError").Should().NotBeNullOrEmpty(r.Body);
        rows.Count(x => B1Json.Str(x, "parseError") is null).Should().Be(2);
        await AssertB2UnchangedAsync(before);
    }

    [Fact]
    public async Task IT_B2_215_Parse_Header_Only_Nvl_Sheet()
    {
        var token = await TkAdm();
        var before = await SnapshotB2Async();
        var r = await UploadXlsxAsync(P + "excel/parse", token, NvlFile(), "nvl_empty.xlsx");
        r.Code.Should().Be(200, r.ToString());
        B1Json.Bool(r.Data, "hasMaterials").Should().BeTrue(r.Body);
        Arr(r.Data, "materials").Should().BeEmpty();
        await AssertB2UnchangedAsync(before);
    }

    [Fact]
    public async Task IT_B2_216_Check_Marks_Unchanged_And_New_Without_Insert()
    {
        var materials = await CountAllAsync("Material");
        var body = Check(B.Pr1.ProductId, null, materials: [MatMa1(1), Mat(2, "NEW-01", "Vải mới NEW-01", "FABRIC", "m", "Xanh", 1.6m)]);
        var r = await PostAsync(P + "excel/check", await TkAdm(), body);
        r.Code.Should().Be(200, r.ToString());
        var rows = Arr(r.Data, "materials");
        B1Json.Str(rows.Single(x => B1Json.Int(x, "rowNumber") == 1), "action").Should().Be("Unchanged", r.Body);
        B1Json.Str(rows.Single(x => B1Json.Int(x, "rowNumber") == 2), "action").Should().Be("New", r.Body);
        (await CountAllAsync("Material")).Should().Be(materials, "check chỉ đọc");
    }

    [Fact]
    public async Task IT_B2_217_Check_Rejects_Mismatched_Info_Of_Existing_Code()
    {
        var token = await TkAdm();
        var before = await SnapshotB2Async();
        foreach (var row in new[] { MatMa1(1, name: "Vải khác"), MatMa1(1, color: "Đỏ") })
        {
            var r = await PostAsync(P + "excel/check", token, Check(B.Pr1.ProductId, null, materials: [row]));
            r.Code.Should().Be(200, r.ToString());
            var item = Arr(r.Data, "materials").Single();
            B1Json.Str(item, "action").Should().Be("Error", r.Body);
            B1Json.Str(item, "error").Should().NotBeNullOrEmpty(r.Body);
        }

        await AssertB2UnchangedAsync(before);
    }

    [Fact]
    public async Task IT_B2_218_Check_Compares_Width_Numerically()
    {
        var before = await SnapshotB2Async();
        var r = await PostAsync(P + "excel/check", await TkAdm(), Check(B.Pr1.ProductId, null, materials: [MatMa1(1, width: 1.5m)]));
        r.Code.Should().Be(200, r.ToString());
        B1Json.Str(Arr(r.Data, "materials").Single(), "action").Should().Be("Unchanged", r.Body);
        await AssertB2UnchangedAsync(before);
    }

    [Fact]
    public async Task IT_B2_219_Pending_Materials_Are_Treated_As_Existing()
    {
        var materials = await CountAllAsync("Material");
        var body = Check(B.Pr1.ProductId, B.Od1.OrderId, orderMaterials: [OrderRow(1, "NEW-02")], pending: [Mat(1, "NEW-02", "NVL NEW-02", "FABRIC", "m", "Đen", 1.5m)]);
        var r = await PostAsync(P + "excel/check", await TkAdm(), body);
        r.Code.Should().Be(200, r.ToString());
        Arr(r.Data, "missingMaterials").Select(x => B1Json.Str(x, "materialCode")).Should().NotContain("NEW-02");
        B1Json.Str(OrderRows(r).Single(), "action").Should().NotBe("Error", r.Body);
        (await CountAllAsync("Material")).Should().Be(materials);
    }

    [Fact]
    public async Task IT_B2_220_Without_Pending_Materials_Code_Is_Missing()
    {
        var before = await SnapshotB2Async();
        var r = await PostAsync(P + "excel/check", await TkAdm(), Check(B.Pr1.ProductId, B.Od1.OrderId, orderMaterials: [OrderRow(1, "NEW-02")]));
        r.Code.Should().Be(200, r.ToString());
        var item = Arr(r.Data, "missingMaterials").Single(x => B1Json.Str(x, "materialCode") == "NEW-02");
        B1Json.Str(item, "suggestedType").Should().BeOneOf("FABRIC", "TRIM");
        B1Json.Bool(item, "fromSheet").Should().BeFalse(r.Body);
        await AssertB2UnchangedAsync(before);
    }

    [Fact]
    public async Task IT_B2_221_Material_Declared_In_Sheet_And_Used_By_Order()
    {
        var before = await SnapshotB2Async();
        var body = Check(B.Pr1.ProductId, B.Od1.OrderId,
            materials: [Mat(1, "NEW-03", "NVL NEW-03", "FABRIC", "m", "Đen", 1.5m)], orderMaterials: [OrderRow(1, "NEW-03")]);
        var r = await PostAsync(P + "excel/check", await TkAdm(), body);
        r.Code.Should().Be(200, r.ToString());
        foreach (var m in Arr(r.Data, "missingMaterials").Where(x => B1Json.Str(x, "materialCode") == "NEW-03"))
            B1Json.Bool(m, "fromSheet").Should().BeTrue(r.Body);
        B1Json.Str(Arr(r.Data, "materials").Single(), "action").Should().NotBe("Error", r.Body);
        B1Json.Str(OrderRows(r).Single(), "action").Should().NotBe("Error", r.Body);
        await AssertB2UnchangedAsync(before);
    }

    [Fact]
    public async Task IT_B2_222_Manager_Cannot_Check_Excel_Bundle()
    {
        var before = await SnapshotB2Async();
        var r = await PostAsync(P + "excel/check", await TkMgr(), Check(B.Pr1.ProductId, null, materials: [MatMa1(1)]));
        r.Code.Should().Be(403, r.ToString());
        await AssertB2UnchangedAsync(before);
    }
}
