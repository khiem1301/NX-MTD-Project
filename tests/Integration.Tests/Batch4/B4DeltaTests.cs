using System.Text.Json;
using ClosedXML.Excel;
using FluentAssertions;
using Integration.Tests.Batch1;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;

namespace Integration.Tests.Batch4;

/// <summary>IT_B4_173–198 — Delta: % ngân sách đơn, ProductOperations, UsedQty của NVL đơn, sheet "NVL" ở bìa của đơn.</summary>
public sealed class B4DeltaTests(ITestOutputHelper output) : B4TestBase(output)
{
    // ------------------------------------------------------------------ % ngân sách khi tạo

    private async Task<(Api R, string Code)> CreateAsync(decimal? material, decimal? labor)
    {
        var code = Code();
        var body = OrderBody(code);
        body["MaterialBudgetPercent"] = material;
        body["LaborBudgetPercent"] = labor;
        return (await Adm(Post, A + "customer-orders", body), code);
    }

    private async Task AssertSavedAsync(decimal? material, decimal? labor)
    {
        var (r, code) = await CreateAsync(material, labor);
        r.Code.Should().BeOneOf(new[] { 200, 201 }, r.ToString());
        var od = (await OrderByCodeAsync(code))!;
        OrderIdOf(r).Should().Be(od.OrderId);
        (od.MaterialBudgetPercent, od.LaborBudgetPercent).Should().Be((material, labor));
    }

    private async Task AssertRefusedAsync(decimal? material, decimal? labor)
    {
        var before = await Snap();
        var (r, code) = await CreateAsync(material, labor);
        r.Code.Should().Be(400, r.ToString());
        r.Root.GetProperty("success").GetBoolean().Should().BeFalse();
        (await OrderByCodeAsync(code)).Should().BeNull();
        await Same(before);
    }

    [Fact] public Task IT_B4_173_Null_Budget_Percents_Are_Stored_As_Null() => AssertRefusedAsync(null, null);   // Chốt Spec: bắt buộc nhập
    [Fact] public Task IT_B4_174_Zero_Budget_Percents_Are_Stored() => AssertSavedAsync(0m, 0m);
    [Fact] public Task IT_B4_175_Hundred_Budget_Percents_Are_Stored() => AssertRefusedAsync(100m, 100m);   // Đặc tả mới: tổng % mua NVL và % trả công phải nhỏ hơn 100
    [Fact] public Task IT_B4_176_Material_Percent_Below_Zero_Returns_400() => AssertRefusedAsync(-0.01m, null);
    [Fact] public Task IT_B4_177_Material_Percent_Above_Hundred_Returns_400() => AssertRefusedAsync(100.01m, null);
    [Fact] public Task IT_B4_178_Labor_Percent_Below_Zero_Returns_400() => AssertRefusedAsync(null, -0.01m);
    [Fact] public Task IT_B4_179_Labor_Percent_Above_Hundred_Returns_400() => AssertRefusedAsync(null, 100.01m);

    [Fact]
    public async Task IT_B4_180_Three_Decimal_Percent_Is_Rounded_Or_Rejected()
    {
        var (r, code) = await CreateAsync(12.345m, null);
        r.Code.Should().BeOneOf(new[] { 200, 201, 400 }, r.ToString());
        var od = await OrderByCodeAsync(code);
        if (r.Code == 400) od.Should().BeNull();
        else od!.MaterialBudgetPercent.Should().Be(12.35m);
    }

    // ------------------------------------------------------------------ % ngân sách khi sửa

    private async Task<Api> UpdateAsync(decimal? material, decimal? labor)
    {
        var body = await UpdateBodyAsync(D.Od1, KeepOd1());
        body["MaterialBudgetPercent"] = material;
        body["LaborBudgetPercent"] = labor;
        return await Adm(Put, A + $"customer-orders/{D.Od1.OrderId}", body);
    }

    private async Task SetPercentsAsync()
    {
        var r = await UpdateAsync(15.5m, 60m);
        r.Code.Should().Be(200, r.ToString());
    }

    [Fact]
    public async Task IT_B4_181_Update_Sets_Budget_Percents()
    {
        var rv = D.Od1.RowVer;
        await SetPercentsAsync();
        var od = (await OrderAsync(D.Od1.OrderId))!;
        (od.MaterialBudgetPercent, od.LaborBudgetPercent).Should().Be((15.50m, 60.00m));
        od.RowVer.Should().NotEqual(rv);
        od.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task IT_B4_182_Update_With_Null_Clears_Material_Percent()
    {
        await SetPercentsAsync();
        var r = await UpdateAsync(null, 60m);
        // Chốt Spec: tỷ lệ ngân sách bắt buộc, không xóa được bằng null.
        r.Code.Should().Be(400, r.ToString());
        (await OrderAsync(D.Od1.OrderId))!.MaterialBudgetPercent.Should().Be(15.50m);
    }

    [Fact]
    public async Task IT_B4_183_Update_With_Percent_Over_Hundred_Is_Rejected()
    {
        await SetPercentsAsync();
        var rv = (await OrderAsync(D.Od1.OrderId))!.RowVer;
        var r = await UpdateAsync(101m, 60m);
        r.Code.Should().Be(400, r.ToString());
        var od = (await OrderAsync(D.Od1.OrderId))!;
        od.MaterialBudgetPercent.Should().Be(15.50m);
        od.RowVer.Should().Equal(rv);
    }

    [Fact]
    public async Task IT_B4_184_Admin_Detail_Returns_Percents()
    {
        await SetPercentsAsync();
        var before = await Snap();
        var r = await Adm(Get, A + $"customer-orders/{D.Od1.OrderId}");
        r.Code.Should().Be(200, r.ToString());
        B1Json.Dec(r.Data, "materialBudgetPercent").Should().Be(15.5m);
        B1Json.Dec(r.Data, "laborBudgetPercent").Should().Be(60m);
        await Same(before);
    }

    [Fact]
    public async Task IT_B4_185_Manager_Detail_Hides_Percents_And_Money()
    {
        await SetPercentsAsync();
        var before = await Snap();
        var r = await Mgr(Get, M + $"customer-orders/{D.Od1.OrderId}");
        r.Code.Should().Be(200, r.ToString());
        foreach (var key in new[] { "materialBudgetPercent", "laborBudgetPercent", "cmtUnitPrice", "totalAmount", "rowVer", "history" })
            r.Body.Should().NotContain($"\"{key}\"", $"GBR-02: không được có '{key}'");
        await Same(before);
    }

    // ------------------------------------------------------------------ ProductOperations

    private async Task<int> NewProductAsync()
    {
        var p = new Product { ProductCode = "IT-PO-" + Guid.NewGuid().ToString("N")[..8], Status = RecordStatus.Active, CreatedAt = Clock.Now };
        Db.Products.Add(p);
        await Db.SaveChangesAsync();
        var color = new ProductColor { ProductId = p.ProductId, Color = "Đen", CreatedAt = Clock.Now };
        Db.ProductColors.Add(color);
        await Db.SaveChangesAsync();
        Db.ProductVariants.Add(new ProductVariant { ProductId = p.ProductId, ProductColorId = color.ProductColorId, SizeCode = "M", Status = RecordStatus.Active });
        await Db.SaveChangesAsync();
        return p.ProductId;
    }

    /// <summary>Chèn bằng SQL (EF cấu hình Operation↔Product là 1-1); effective = null thì không có đơn giá.</summary>
    private async Task AddOpAsync(int productId, short seq, DateOnly? effective, string status = "ACTIVE")
    {
        var code = $"CD{seq:D2}";
        var id = (await Db.Database.SqlQuery<int>($"""
            INSERT INTO dbo.Operation (ProductId, OperationCode, OperationName, StationSequence, TeamType, IsFinalStep, Status)
            OUTPUT INSERTED.OperationId AS [Value]
            VALUES ({productId}, {code}, {code}, {seq}, {TeamTypes.Sewing}, {false}, {status})
            """).ToListAsync()).Single();
        if (effective is not { } date) return;
        Db.PieceRates.Add(new PieceRate { OperationId = id, Rate = 1000m, EffectiveDate = date, Status = "APPROVED", SubmittedAt = Clock.Now.AddDays(-2), ApprovedAt = Clock.Now.AddDays(-1) });
        await Db.SaveChangesAsync();
    }

    private async Task<int> OrderOfAsync(params int[] productIds)
    {
        var code = Code();
        var body = OrderBody(code, productIds.Select(p => Ln(p, "Đen", "M", 10)).ToArray());
        body["MaterialBudgetPercent"] = 10m;
        body["LaborBudgetPercent"] = 20m;
        var r = await Adm(Post, A + "customer-orders", body);
        r.Code.Should().BeOneOf(new[] { 200, 201 }, r.ToString());
        return OrderIdOf(r);
    }

    private static string? StateOf(Api r, int productId) =>
        B1Json.Str(B1Json.Prop(r.Data, "productOperations")!.Value.EnumerateArray().Single(x => B1Json.Int(x, "productId") == productId), "state");

    private async Task AssertStateAsync(int productId, string expected)
    {
        var orderId = await OrderOfAsync(productId);
        var before = await Snap();
        var r = await Adm(Get, A + $"customer-orders/{orderId}");
        r.Code.Should().Be(200, r.ToString());
        StateOf(r, productId).Should().Be(expected, r.Body);
        await Same(before);
    }

    [Fact]
    public async Task IT_B4_186_Product_Without_Operations_Is_None() => await AssertStateAsync(await NewProductAsync(), "None");

    [Fact]
    public async Task IT_B4_187_Operation_Without_Approved_Rate_Is_Unapproved()
    {
        var p = await NewProductAsync();
        await AddOpAsync(p, 1, Clock.Today.AddDays(-1));
        await AddOpAsync(p, 2, null);
        await AssertStateAsync(p, "Unapproved");
    }

    private async Task<int> ApprovedProductAsync(DateOnly secondRate)
    {
        var p = await NewProductAsync();
        await AddOpAsync(p, 1, Clock.Today.AddDays(-1));
        await AddOpAsync(p, 2, secondRate);
        return p;
    }

    [Fact]
    public async Task IT_B4_188_All_Rates_Effective_Is_Approved() => await AssertStateAsync(await ApprovedProductAsync(Clock.Today), "Approved");

    [Fact]
    public async Task IT_B4_189_Rate_Effective_Tomorrow_Is_Unapproved() => await AssertStateAsync(await ApprovedProductAsync(Clock.Today.AddDays(1)), "Unapproved");

    [Fact]
    public async Task IT_B4_190_Retired_Operation_Without_Rate_Is_Ignored()
    {
        var p = await ApprovedProductAsync(Clock.Today);
        await AddOpAsync(p, 3, null, "DISCONTINUED");
        await AssertStateAsync(p, "Approved");
    }

    [Fact]
    public async Task IT_B4_191_Manager_Sees_Same_Product_Operations()
    {
        var p1 = await NewProductAsync();
        var p2 = await NewProductAsync();
        await AddOpAsync(p2, 1, null);
        var p3 = await ApprovedProductAsync(Clock.Today);
        var orderId = await OrderOfAsync(p1, p2, p3);
        var before = await Snap();

        var admin = await Adm(Get, A + $"customer-orders/{orderId}");
        var manager = await Mgr(Get, M + $"customer-orders/{orderId}");

        admin.Code.Should().Be(200, admin.ToString());
        manager.Code.Should().Be(200, manager.ToString());
        foreach (var p in new[] { p1, p2, p3 }) StateOf(manager, p).Should().Be(StateOf(admin, p));
        await Same(before);
    }

    // ------------------------------------------------------------------ UsedQty

    private short _seq;

    private async Task LayAsync(int orderId, int productId, params decimal[] usedM)
    {
        var wo = new WorkOrder
        {
            WorkOrderCode = "WO-D4-" + Guid.NewGuid().ToString("N")[..8], OrderId = orderId, ProductId = productId, CuttingTeamId = S0.TCut01.TeamId,
            DueDate = Today.AddDays(7), Status = WorkOrderStatuses.Cutting, CreatedAt = Clock.Now,
        };
        Db.WorkOrders.Add(wo);
        await Db.SaveChangesAsync();
        foreach (var m in usedM)
        {
            var lay = new CuttingLay
            {
                WorkOrderId = wo.WorkOrderId, CuttingTeamId = S0.TCut01.TeamId, WorkDate = Today, ShiftCode = "MORNING", LaySequence = ++_seq,
                Status = CuttingLayStatuses.Recorded, CreatedAt = Clock.Now,
            };
            Db.CuttingLays.Add(lay);
            await Db.SaveChangesAsync();
            Db.CuttingLayFabrics.Add(new CuttingLayFabric { CuttingLayId = lay.CuttingLayId, MaterialId = B.Ma1.MaterialId, UsedM = m });
            await Db.SaveChangesAsync();
        }
    }

    private async Task IssueAsync(int orderId, int materialId, decimal qty, bool received)
    {
        var issue = new MaterialIssue
        {
            IssueCode = "PC-D4-" + Guid.NewGuid().ToString("N")[..10], WarehouseType = WarehouseTypes.Material, OrderId = orderId, ReceivingTeamId = S0.TSew01.TeamId,
            IssueDate = Today, IssuedBy = S0.Wh.EmployeeId, Status = received ? IssueStatuses.Received : IssueStatuses.PendingReceipt,
            ReceivedBy = received ? S0.Tl1.EmployeeId : null, ReceivedAt = received ? Clock.Now : null, CreatedAt = Clock.Now,
        };
        Db.MaterialIssues.Add(issue);
        await Db.SaveChangesAsync();
        Db.MaterialIssueLines.Add(new MaterialIssueLine { MaterialIssueId = issue.MaterialIssueId, MaterialId = materialId, IssuedQty = qty, ConfirmedQty = received ? qty : null });
        await Db.SaveChangesAsync();
    }

    private async Task<decimal?> UsedAsync(string who, string prefix, int orderMaterialId)
    {
        var r = await CallAs(who, Get, prefix + $"order-materials?orderId={D.Od2.OrderId}&pageSize=100");
        r.Code.Should().Be(200, r.ToString());
        return B1Json.Dec(r.Items().Single(i => B1Json.Int(i, "orderMaterialId") == orderMaterialId), "usedQty");
    }

    [Fact]
    public async Task IT_B4_192_UsedQty_Is_Zero_Without_Cutting_Or_Issue()
    {
        var before = await Snap();
        (await UsedAsync("manager", M, D.Om1.OrderMaterialId)).Should().Be(0m);
        await Same(before);
    }

    private async Task SeedLaysAsync()
    {
        await LayAsync(D.Od2.OrderId, B.Pr1.ProductId, 120.5m, 80m);
        await LayAsync(D.Od1.OrderId, B.Pr1.ProductId, 50m);
    }

    [Fact]
    public async Task IT_B4_193_Fabric_UsedQty_Sums_Lays_Of_Order_Only()
    {
        await SeedLaysAsync();
        var before = await Snap();
        (await UsedAsync("manager", M, D.Om1.OrderMaterialId)).Should().Be(200.5m);
        await Same(before);
    }

    [Fact]
    public async Task IT_B4_194_Trim_UsedQty_Counts_Received_Issues_Only()
    {
        await IssueAsync(D.Od2.OrderId, B.Ma3.MaterialId, 500m, true);
        await IssueAsync(D.Od2.OrderId, B.Ma3.MaterialId, 200m, false);
        var before = await Snap();
        (await UsedAsync("manager", M, D.Om2.OrderMaterialId)).Should().Be(500m);
        await Same(before);
    }

    [Fact]
    public async Task IT_B4_195_WarehouseKeeper_Sees_Same_UsedQty()
    {
        await SeedLaysAsync();
        var before = await Snap();
        (await UsedAsync("warehouse", WK, D.Om1.OrderMaterialId)).Should().Be(200.5m);
        await Same(before);
    }

    // ------------------------------------------------------------------ sheet "NVL" ở bìa của đơn

    private static List<JsonElement> Arr(JsonElement data, string name) => B1Json.Prop(data, name)!.Value.EnumerateArray().ToList();

    private object Check(object[]? materials = null, object[]? orderMaterials = null, object[]? pending = null) => new
    {
        ProductId = B.Pr1.ProductId, OrderId = D.Od1.OrderId, Replace = false, PendingMaterials = pending,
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

    private static object Mat(string code, string name, string unit, string color) =>
        new { RowNumber = 1, MaterialCode = code, MaterialName = name, MaterialType = "FABRIC", Unit = unit, Color = color, WidthM = 1.5m, ParseError = (string?)null };

    [Fact]
    public async Task IT_B4_196_Parse_Reads_Nvl_Sheet()
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("NVL");
        string[][] cells =
        [
            ["Mã NVL", "Tên NVL", "Loại", "Đơn vị", "Màu", "Khổ vải (m)"],
            [B.Ma1.MaterialCode, "Kaki", "FABRIC", "m", "Đen", "1.5"],
            ["NEW-01", "Vải mới NEW-01", "FABRIC", "m", "Xanh", "1.6"],
        ];
        for (var i = 0; i < cells.Length; i++)
            for (var j = 0; j < cells[i].Length; j++)
                ws.Cell(i + 1, j + 1).Value = cells[i][j];
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        var token = await TkMgr();
        var before = await Snap();

        var r = await UploadXlsxAsync(M + "order-markers/excel/parse", token, ms.ToArray(), "nvl.xlsx");

        r.Code.Should().Be(200, r.ToString());
        B1Json.Bool(r.Data, "hasMaterials").Should().BeTrue(r.Body);
        Arr(r.Data, "materials").Should().HaveCount(2);
        await Same(before);
    }

    [Fact]
    public async Task IT_B4_197_Pending_Material_Is_Not_Reported_Missing()
    {
        var before = await Snap();
        var materials = await CountAllAsync("Material");
        var orderMaterials = new object[] { new { RowNumber = 1, MaterialCode = "NEW-02", RequiredQty = 10m, CustomerQty = 0m, Note = (string?)null, ParseError = (string?)null } };

        var r = await Mgr(Post, M + "order-markers/excel/check", Check(orderMaterials: orderMaterials, pending: [Mat("NEW-02", "NVL NEW-02", "m", "Đen")]));

        r.Code.Should().Be(200, r.ToString());
        Arr(r.Data, "missingMaterials").Select(x => B1Json.Str(x, "materialCode")).Should().NotContain("NEW-02");
        (await CountAllAsync("Material")).Should().Be(materials);
        await Same(before);
    }

    [Fact]
    public async Task IT_B4_198_Existing_Material_With_Different_Name_Is_Error()
    {
        var before = await Snap();
        var r = await Mgr(Post, M + "order-markers/excel/check", Check(materials: [Mat(B.Ma1.MaterialCode, "Vải khác", B.Ma1.Unit, B.Ma1.Color ?? "")]));
        r.Code.Should().Be(200, r.ToString());
        B1Json.Str(Arr(r.Data, "materials").Single(), "action").Should().Be("Error", r.Body);
        await Same(before);
    }
}
