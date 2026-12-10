using System.Net.Http.Headers;
using System.Text.Json;

namespace System.Tests;

public static class SeedCutting
{
    public const int CuttingTeamId = 2;

    public sealed record Cut(int OrderId, string OrderCode, int WorkOrderId, string WorkOrderCode, int[] OrderLineIds, int[] FabricIds);

    private static string Iso(int days = 0) => DateTime.Now.AddDays(days).ToString("yyyy-MM-dd");
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    private static Task<JsonElement> Get(string role, string path) => SeedKit.CallAsync(role, HttpMethod.Get, path);
    private static Task<JsonElement> Post(string role, string path, object? data = null) => SeedKit.CallAsync(role, HttpMethod.Post, path, data ?? new { });

    public static async Task<JsonElement> WorkOrderAsync(int id) => await Get("Manager", $"/manager/work-orders/{id}");

    public static async Task<int[]> OrderLineIdsAsync(int orderId)
    {
        var detail = await Get("Admin", $"/admin/customer-orders/{orderId}");
        return detail.GetProperty("lines").EnumerateArray().Select(l => l.GetProperty("orderLineId").GetInt32()).ToArray();
    }

    public static async Task AttachAsync(string role, string ownerType, int ownerId, string purpose)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(ownerType), "ownerType" },
            { new StringContent(ownerId.ToString()), "ownerId" },
            { new StringContent(purpose), "purpose" },
        };
        var file = new ByteArrayContent(Png);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "st_auto.png");
        await SeedKit.CallAsync(role, HttpMethod.Post, "/common/attachments", content: form);
    }

    public static async Task<int> CreateWorkOrderAsync(int orderId, int[] lineIds, int plannedQty = 10, int dueDays = 5)
    {
        var detail = await Get("Admin", $"/admin/customer-orders/{orderId}");
        var productId = detail.GetProperty("lines")[0].GetProperty("productId").GetInt32();
        var saved = await Post("Manager", "/manager/work-orders", new
        {
            orderId, productId, cuttingTeamId = CuttingTeamId, dueDate = Iso(dueDays), note = "ST_AUTO_ lenh cat",
            lines = lineIds.Select(id => new { orderLineId = id, productComponentMaterialId = (int?)null, plannedQty }),
        });
        return saved.GetProperty("workOrderId").GetInt32();
    }

    public static async Task<Cut> NewWorkOrderAsync(int plannedQty = 10, bool issueFabric = true, double fabricQty = 500, bool createWorkOrder = true)
    {
        await SeedKit.StopAutoOrdersAsync();
        var customerId = await SeedKit.CustomerAsync();
        var productId = await SeedKit.MarkerProductAsync();
        var fabricIds = new[] { await SeedKit.MaterialAsync("ST_AUTO_V-KATE-TR"), await SeedKit.MaterialAsync("ST_AUTO_V-KATE-XN") };
        var code = SeedKit.NewOrderCode();
        var saved = await Post("Admin", "/admin/customer-orders", new
        {
            orderCode = code, customerId, receivedDate = Iso(), dueDate = Iso(30), deliveryAddress = "ST_AUTO_ dia chi giao",
            note = "ST_AUTO_ du lieu moi", materialBudgetPercent = 30, laborBudgetPercent = 30,
            lines = new[] { "Trắng", "Xanh nhạt" }.SelectMany(color => new[] { "S", "M" },
                (color, s) => new { productId, color, sizeCode = s, orderedQty = 100, cmtUnitPrice = 15000 }),
        });
        var orderId = saved.GetProperty("orderId").GetInt32();
        var lines = new List<object>();
        foreach (var materialId in fabricIds)
        {
            var om = await Post("Admin", "/admin/order-materials", new { orderId, materialId, requiredQty = fabricQty, customerQty = fabricQty, note = "ST_AUTO_" });
            lines.Add(new { orderMaterialId = om.GetProperty("orderMaterialId").GetInt32(), acceptedQty = fabricQty });
        }
        var receipt = await Post("WarehouseKeeper", "/warehouse-keeper/material-receipts", new { orderId, source = "CUSTOMER", receiptDate = Iso(), note = "ST_AUTO_", lines });
        var receiptId = receipt.GetProperty("materialReceiptId").GetInt32();
        await AttachAsync("WarehouseKeeper", "MaterialReceipt", receiptId, "DocumentPhoto");
        await Post("Manager", $"/manager/material-receipts/{receiptId}/confirm");
        var detail = await Get("Admin", $"/admin/customer-orders/{orderId}");
        await Post("Admin", $"/admin/customer-orders/{orderId}/start-production", new { rowVer = detail.GetProperty("rowVer").GetString() });
        var lineIds = await OrderLineIdsAsync(orderId);
        if (!createWorkOrder) return new Cut(orderId, code, 0, "", lineIds, fabricIds);
        var woId = await CreateWorkOrderAsync(orderId, lineIds, plannedQty);
        var wo = await WorkOrderAsync(woId);
        if (issueFabric) await IssueFabricAsync(orderId, woId, fabricIds, fabricQty);
        return new Cut(orderId, code, woId, wo.GetProperty("workOrderCode").GetString()!, lineIds, fabricIds);
    }

    public static async Task IssueFabricAsync(int orderId, int workOrderId, int[] fabricIds, double qty)
    {
        var issue = await Post("WarehouseKeeper", "/warehouse-keeper/material-issues", new
        {
            warehouseType = "MATERIAL", workOrderId, orderId, receivingTeamId = CuttingTeamId, issueDate = Iso(),
            lines = fabricIds.Select(m => new { materialId = m, issuedQty = qty }),
        });
        var issueId = issue.GetProperty("materialIssueId").GetInt32();
        var issueDetail = await Get("TeamLeaderCutting", $"/team-leader/material-issues/{issueId}");
        await Post("TeamLeaderCutting", $"/team-leader/material-issues/{issueId}/confirm", new
        {
            lines = issueDetail.GetProperty("lines").EnumerateArray()
                .Select(l => new { materialIssueLineId = l.GetProperty("materialIssueLineId").GetInt32(), confirmedQty = l.GetProperty("issuedQty").GetDecimal() }),
        });
    }

    public static async Task<(int LayId, JsonElement Detail)> NewLayAsync(Cut c, int qtyPerLine = 10, double fabricUsed = 5)
    {
        var wo = await WorkOrderAsync(c.WorkOrderId);
        var lines = wo.GetProperty("lines").EnumerateArray().Select(l => new
        {
            orderLineId = l.GetProperty("orderLineId").GetInt32(),
            productComponentMaterialId = l.GetProperty("productComponentMaterialId").ValueKind == JsonValueKind.Null ? (int?)null : l.GetProperty("productComponentMaterialId").GetInt32(),
            actualQty = qtyPerLine,
        }).ToArray();
        var saved = await Post("TeamLeaderCutting", "/team-leader/cutting-lays", new
        {
            workOrderId = c.WorkOrderId, workDate = Iso(), shiftCode = "MORNING", note = "ST_AUTO_ ban cat",
            fabrics = c.FabricIds.Select(m => new { materialId = m, usedM = fabricUsed }), lines,
        });
        return (saved.GetProperty("cuttingLayId").GetInt32(), saved);
    }

    public static async Task<int> NewHandoverAsync(Cut c)
    {
        var handoverable = await Get("TeamLeaderCutting", $"/team-leader/cut-handovers/handoverable?workOrderId={c.WorkOrderId}");
        var saved = await Post("TeamLeaderCutting", "/team-leader/cut-handovers", new
        {
            workOrderId = c.WorkOrderId,
            lines = handoverable.EnumerateArray().Where(l => l.GetProperty("remainingQty").GetDecimal() > 0).Select(l => new
            {
                orderLineId = l.GetProperty("orderLineId").GetInt32(),
                productComponentMaterialId = l.GetProperty("productComponentMaterialId").ValueKind == JsonValueKind.Null ? (int?)null : l.GetProperty("productComponentMaterialId").GetInt32(),
                handedQty = l.GetProperty("remainingQty").GetDecimal(),
            }),
        });
        return saved.GetProperty("cutHandoverId").GetInt32();
    }

    public static async Task CleanupAsync(Cut c)
    {
        try
        {
            var wo = await WorkOrderAsync(c.WorkOrderId);
            if (wo.GetProperty("status").GetString() == "OPEN") await Post("Manager", $"/manager/work-orders/{c.WorkOrderId}/cancel");
        }
        catch (InvalidOperationException) { }
        await SeedKit.StopAutoOrdersAsync();
    }
}
