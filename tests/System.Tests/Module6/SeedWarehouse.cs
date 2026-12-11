using System.Text.Json;

namespace System.Tests.Module6;

/// <summary>Dữ liệu mồi Module 6 qua API công khai: mỗi ca đổi tồn kho tự tạo NVL / đơn riêng.</summary>
internal static class SeedWarehouse
{
    public const int CuttingTeamId = SeedCutting.CuttingTeamId;

    public sealed record Mat(int Id, string Code);
    public sealed record Doc(int Id, string Code);
    public sealed record Ord(int Id, string Code, int[] OmIds);

    public static string Iso(int days = 0) => DateTime.Now.AddDays(days).ToString("yyyy-MM-dd");
    public static string Vn(int days = 0) => DateTime.Now.AddDays(days).ToString("dd/MM/yyyy");

    public static Task<JsonElement> Get(string role, string path) => SeedKit.CallAsync(role, HttpMethod.Get, path);
    public static Task<JsonElement> Post(string role, string path, object? data = null) => SeedKit.CallAsync(role, HttpMethod.Post, path, data ?? new { });

    public static async Task<Mat> MaterialAsync(string type = "FABRIC", string tag = "")
    {
        await SeedKit.CleanStaleAutoDataAsync();
        var code = $"ST_AUTO_{tag}{SeedKit.Stamp}{UiKit.Next()}";
        var created = await Post("Admin", "/admin/materials", new
        {
            materialCode = code, materialName = $"ST_AUTO_ {code}", materialType = type,
            unit = type == "FABRIC" ? "m" : "cái", color = "Trắng", widthM = type == "FABRIC" ? 1.5m : (decimal?)null,
        });
        return new Mat(created.GetProperty("materialId").GetInt32(), code);
    }

    public static async Task<Ord> OrderAsync(params (Mat M, decimal Required, decimal Customer)[] materials)
    {
        await SeedKit.CleanStaleAutoDataAsync();
        var code = SeedKit.NewOrderCode();
        var saved = await Post("Admin", "/admin/customer-orders", new
        {
            orderCode = code, customerId = await SeedKit.CustomerAsync(), receivedDate = Iso(), dueDate = Iso(30),
            deliveryAddress = "ST_AUTO_ dia chi giao", note = "ST_AUTO_", materialBudgetPercent = 30, laborBudgetPercent = 30,
            lines = new[] { new { productId = await SeedKit.ProductAsync(), color = "Trắng", sizeCode = "M", orderedQty = 100, cmtUnitPrice = 15000 } },
        });
        var id = saved.GetProperty("orderId").GetInt32();
        var oms = new List<int>();
        foreach (var m in materials)
        {
            var om = await Post("Admin", "/admin/order-materials",
                new { orderId = id, materialId = m.M.Id, requiredQty = m.Required, customerQty = m.Customer, note = "ST_AUTO_" });
            oms.Add(om.GetProperty("orderMaterialId").GetInt32());
        }
        return new Ord(id, code, oms.ToArray());
    }

    public static async Task<Doc> ReceiptAsync(Ord o, decimal qty, bool photo = true)
    {
        var r = await Post("WarehouseKeeper", "/warehouse-keeper/material-receipts", new
        {
            orderId = o.Id, source = "CUSTOMER", receiptDate = Iso(), note = "ST_AUTO_",
            lines = new[] { new { orderMaterialId = o.OmIds[0], acceptedQty = qty } },
        });
        return await ReceiptDocAsync(r.GetProperty("materialReceiptId").GetInt32(), photo);
    }

    private static async Task<Doc> ReceiptDocAsync(int id, bool photo)
    {
        if (photo) await SeedCutting.AttachAsync("WarehouseKeeper", "MaterialReceipt", id, "DocumentPhoto");
        var d = await Get("Manager", $"/manager/material-receipts/{id}");
        return new Doc(id, d.GetProperty("receiptCode").GetString()!);
    }

    public static Task ConfirmReceiptAsync(int id) => Post("Manager", $"/manager/material-receipts/{id}/confirm");

    public sealed record Po(int Id, string Code, int[] LineIds);

    public static async Task<int> SupplierAsync()
    {
        var path = "/admin/suppliers?page=1&pageSize=100&keyword=ST_AUTO_";
        var list = (await Get("Admin", path)).GetProperty("items").EnumerateArray()
            .Where(s => s.GetProperty("supplierName").GetString() == SupplierName).ToArray();
        if (list.Length == 0)
        {
            await Post("Admin", "/admin/suppliers", new { supplierName = SupplierName, phone = "09" + Random.Shared.Next(10_000_000, 99_999_999), email = "st_auto_ncc@example.com", materialTypes = "Vải, phụ liệu", address = "ST_AUTO_" });
            list = (await Get("Admin", path)).GetProperty("items").EnumerateArray()
                .Where(s => s.GetProperty("supplierName").GetString() == SupplierName).ToArray();
        }
        return list[0].GetProperty("supplierId").GetInt32();
    }

    public const string SupplierName = "ST_AUTO_ NCC kho";

    public static async Task<Po> PurchaseAsync(params (Mat M, decimal Qty)[] lines)
    {
        var saved = await Post("Manager", "/manager/purchase-orders", new
        {
            supplierId = await SupplierAsync(), orderDate = Iso(), expectedDeliveryCount = 1,
            expectedDeliveryDates = new[] { Iso(3) }, note = "ST_AUTO_",
            lines = lines.Select(l => new { materialId = l.M.Id, orderedQty = l.Qty, unitPrice = 1000 }),
        });
        var id = saved.ValueKind == JsonValueKind.Number ? saved.GetInt32() : saved.GetProperty("purchaseOrderId").GetInt32();
        var d = await Get("Manager", $"/manager/purchase-orders/{id}");
        return new Po(id, d.GetProperty("poCode").GetString()!,
            d.GetProperty("lines").EnumerateArray().Select(l => l.GetProperty("purchaseOrderLineId").GetInt32()).ToArray());
    }

    public static async Task<Doc> PurchaseReceiptAsync(Po po, int lineIndex, decimal qty, bool photo = true)
    {
        var r = await Post("WarehouseKeeper", "/warehouse-keeper/material-receipts", new
        {
            purchaseOrderId = po.Id, source = "SUPPLIER", receiptDate = Iso(), note = "ST_AUTO_",
            lines = new[] { new { purchaseOrderLineId = po.LineIds[lineIndex], acceptedQty = qty } },
        });
        return await ReceiptDocAsync(r.GetProperty("materialReceiptId").GetInt32(), photo);
    }

    public sealed record Shortage(int Id, string Code, int LineId, Po Po, Mat Mat);

    /// <summary>Đơn mua 50, nhận 45 và đã xác nhận: sinh yêu cầu thiếu 5.</summary>
    public static async Task<Shortage> ShortageAsync()
    {
        var m = await MaterialAsync();
        var po = await PurchaseAsync((m, 50));
        var receipt = await PurchaseReceiptAsync(po, 0, 45);
        await ConfirmReceiptAsync(receipt.Id);
        var list = (await Get("Manager", "/manager/short-deliveries?page=1&pageSize=50")).GetProperty("items");
        var found = list.EnumerateArray().First(x => x.GetProperty("receiptCode").GetString() == receipt.Code);
        var id = found.GetProperty("requestId").GetInt32();
        var d = await Get("Manager", $"/manager/short-deliveries/{id}");
        return new Shortage(id, d.GetProperty("requestCode").GetString()!,
            d.GetProperty("lines")[0].GetProperty("requestLineId").GetInt32(), po, m);
    }

    public static Task ReplenishAsync(Shortage s) => Post("Manager", $"/manager/short-deliveries/{s.Id}/resolve", new
    {
        resolution = "REPLENISH", lines = new[] { new { requestLineId = s.LineId, replenishQty = 5 } },
        expectedDeliveryCount = 1, expectedDeliveryDates = new[] { Iso(10) },
    });

    /// <summary>NVL mới đã nhập kho đủ <paramref name="qty"/> theo một đơn mới.</summary>
    public static async Task<(Mat Mat, Ord Order)> StockAsync(decimal qty = 500, string type = "FABRIC")
    {
        var m = await MaterialAsync(type);
        var o = await OrderAsync((m, qty, qty));
        var r = await ReceiptAsync(o, qty);
        await ConfirmReceiptAsync(r.Id);
        return (m, o);
    }

    public static async Task<Doc> IssueAsync(Ord o, int teamId, params (Mat M, decimal Qty)[] lines)
    {
        var saved = await Post("WarehouseKeeper", "/warehouse-keeper/material-issues", new
        {
            warehouseType = "MATERIAL", orderId = o.Id, receivingTeamId = teamId, issueDate = Iso(),
            lines = lines.Select(l => new { materialId = l.M.Id, issuedQty = l.Qty }),
        });
        var id = saved.GetProperty("materialIssueId").GetInt32();
        var d = await Get("WarehouseKeeper", $"/warehouse-keeper/material-issues/{id}");
        return new Doc(id, d.GetProperty("issueCode").GetString()!);
    }

    public static async Task<decimal> AvailableAsync(Mat m, string field = "availableQty")
    {
        var data = await Get("WarehouseKeeper", $"/warehouse-keeper/inventories?warehouseType=MATERIAL&page=1&pageSize=20&keyword={m.Code}");
        var row = data.GetProperty("items").EnumerateArray().FirstOrDefault(x => x.GetProperty("materialId").GetInt32() == m.Id);
        return row.ValueKind == JsonValueKind.Object ? row.GetProperty(field).GetDecimal() : 0;
    }

    /// <summary>Lệnh cắt của tổ cắt còn nguyên 10,5 m mỗi loại vải để trả.</summary>
    public static Task<SeedCutting.Cut> CutWithFabricAsync() => SeedCutting.NewWorkOrderAsync(fabricQty: 10.5);

    public static async Task<Doc> ReturnAsync(SeedCutting.Cut c, decimal qty = 10.5m)
    {
        var saved = await Post("TeamLeaderCutting", "/team-leader/material-returns", new
        {
            warehouseType = "MATERIAL", workOrderId = c.WorkOrderId, orderId = c.OrderId, note = "ST_AUTO_",
            lines = new[] { new { materialId = c.FabricIds[0], returnedQty = qty } },
        });
        var id = saved.ValueKind == JsonValueKind.Number ? saved.GetInt32() : saved.GetProperty("materialReturnId").GetInt32();
        var d = await Get("TeamLeaderCutting", $"/team-leader/material-returns/{id}");
        return new Doc(id, d.GetProperty("returnCode").GetString()!);
    }
}
