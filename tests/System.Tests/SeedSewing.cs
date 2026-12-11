using System.Text.Json;

namespace System.Tests;

public static class SeedSewing
{
    public const int SewingTeamId = 3;
    public const string WorkerRole = "Worker";
    public const string LeaderRole = "TeamDeputy";
    public const int WorkerId = 18;

    public sealed record Sew(int OrderId, string OrderCode, int[] OrderLineIds, int[] OperationIds, string ProductCode);

    private static string Iso(int days = 0) => DateTime.Now.AddDays(days).ToString("yyyy-MM-dd");
    private static Task<JsonElement> Get(string role, string path) => SeedKit.CallAsync(role, HttpMethod.Get, path);
    private static Task<JsonElement> Post(string role, string path, object? data = null) => SeedKit.CallAsync(role, HttpMethod.Post, path, data ?? new { });

    public static async Task EnsureOperationsAsync(int productId)
    {
        var existing = await Get("Admin", $"/admin/operations?productId={productId}");
        var have = existing.EnumerateArray().Count(o => o.GetProperty("operationCode").GetString()!.StartsWith("ST_AUTO_"));
        for (var i = have + 1; i <= 3; i++)
            await Post("Accountant", "/accountant/operations", new
            {
                productId, operationCode = $"ST_AUTO_OP{i}", operationName = $"ST_AUTO_ cong doan {i}", stationSequence = i,
                skillLevel = 1, standardTimeSec = 30, teamType = "Sewing", isFinalStep = i == 3, groupName = "ST_AUTO_ nhom",
            });
        var today = Iso();
        var rates = await Get("Admin", $"/admin/product-rates?page=1&pageSize=100&keyword={SeedKit.MarkerProduct}");
        if (!rates.GetProperty("items").EnumerateArray().Any(r => r.GetProperty("productCode").GetString() == SeedKit.MarkerProduct && r.GetProperty("status").GetString() == "Approved"))
        {
            await SeedKit.CallAsync("Accountant", HttpMethod.Put, "/accountant/product-rates", new { productId, effectiveDate = today, totalPrice = 3000, submit = true });
            await Post("Admin", "/admin/product-rates/approve", new { productId, effectiveDate = today, note = "ST_AUTO_" });
        }

    }
    public static async Task<Sew> NewAsync(int allocate = 0, bool assign = true, bool stopOthers = true)
    {
        if (stopOthers) await SeedKit.StopAutoOrdersAsync();
        await EnsureOperationsAsync(await SeedKit.MarkerProductAsync());
        var order = await SeedKit.NewOrderAsync(start: false, withMarkers: true);
        var lineIds = await SeedCutting.OrderLineIdsAsync(order.Id);
        await Post("Admin", "/manager/order-line-teams/bulk", new { orderLineIds = lineIds, teamIds = new[] { SewingTeamId } });
        var detail = await Get("Admin", $"/admin/customer-orders/{order.Id}");
        await Post("Admin", $"/admin/customer-orders/{order.Id}/start-production", new { rowVer = detail.GetProperty("rowVer").GetString() });
        var ops = await Get(LeaderRole, $"/team-leader/operation-assignments/operations?orderId={order.Id}");
        var opIds = ops.EnumerateArray().Select(o => o.GetProperty("operationId").GetInt32()).Distinct().ToArray();
        if (assign && opIds.Length > 0)
            await Post(LeaderRole, "/team-leader/operation-assignments/bulk", new { orderId = order.Id, workerId = WorkerId, operationIds = opIds });
        if (allocate > 0 && opIds.Length > 0)
            await AllocateAsync(lineIds[0], opIds[0], allocate);
        return new Sew(order.Id, order.Code, lineIds, opIds, SeedKit.MarkerProduct);
    }


    public static async Task<Sew> NewFullAsync(int allocate = 5, bool assign = true, int qty = 10, bool issueToTeam = true)
    {
        await ConfirmPendingAsync();
        var productId = await SeedKit.MarkerProductAsync();
        await EnsureOperationsAsync(productId);
        var c = await SeedCutting.NewWorkOrderAsync(plannedQty: qty);
        await Post("Admin", "/manager/order-line-teams/bulk", new { orderLineIds = c.OrderLineIds, teamIds = new[] { SewingTeamId } });
        var ops = await Get(LeaderRole, $"/team-leader/operation-assignments/operations?orderId={c.OrderId}");
        var opIds = ops.EnumerateArray().Select(o => o.GetProperty("operationId").GetInt32()).Distinct().ToArray();
        if (assign && opIds.Length > 0)
            await Post(LeaderRole, "/team-leader/operation-assignments/bulk", new { orderId = c.OrderId, workerId = WorkerId, operationIds = opIds });
        await SeedCutting.NewLayAsync(c, qtyPerLine: qty, fabricUsed: 5);
        var handoverId = await SeedCutting.NewHandoverAsync(c);
        var h = await Get("WarehouseKeeper", $"/warehouse-keeper/cut-handovers/{handoverId}");
        var hLines = h.GetProperty("lines").EnumerateArray().ToArray();
        await Post("WarehouseKeeper", $"/warehouse-keeper/cut-handovers/{handoverId}/confirm", new
        {
            lines = hLines.Select(l => new { cutHandoverLineId = l.GetProperty("cutHandoverLineId").GetInt32(), confirmedQty = l.GetProperty("handedQty").GetDecimal() }),
        });
        if (issueToTeam)
        {
        var issue = await Post("WarehouseKeeper", "/warehouse-keeper/material-issues", new
        {
            warehouseType = "SEMI_FINISHED", orderId = c.OrderId, receivingTeamId = SewingTeamId, issueDate = Iso(),
            lines = hLines.Select(l => new
            {
                orderLineId = l.GetProperty("orderLineId").GetInt32(),
                productComponentMaterialId = l.TryGetProperty("productComponentMaterialId", out var p) && p.ValueKind == JsonValueKind.Number ? (int?)p.GetInt32() : null,
                issuedQty = l.GetProperty("handedQty").GetDecimal(),
            }),
        });
        var issueId = issue.GetProperty("materialIssueId").GetInt32();
        var detail = await Get(LeaderRole, $"/team-leader/material-issues/{issueId}");
        await Post(LeaderRole, $"/team-leader/material-issues/{issueId}/confirm", new
        {
            lines = detail.GetProperty("lines").EnumerateArray()
                .Select(l => new { materialIssueLineId = l.GetProperty("materialIssueLineId").GetInt32(), confirmedQty = l.GetProperty("issuedQty").GetDecimal() }),
        });
        }
        if (allocate > 0 && opIds.Length > 0) await AllocateAsync(c.OrderLineIds[0], opIds[0], allocate);
        return new Sew(c.OrderId, c.OrderCode, c.OrderLineIds, opIds, SeedKit.MarkerProduct);
    }
    public static Task<JsonElement> AllocateAsync(int orderLineId, int operationId, int qty) =>
        SeedKit.CallAsync(LeaderRole, HttpMethod.Put, "/team-leader/work-allocations/daily", new
        {
            workDate = Iso(), items = new[] { new { workerId = WorkerId, orderLineId, operationId, quantity = qty } },
        });


    public static async Task ConfirmPendingAsync()
    {
        var items = await Get(WorkerRole, "/worker/work-allocations?status=PENDING&page=1&pageSize=100");
        var ids = items.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("workAllocationId").GetInt32()).ToArray();
        if (ids.Length > 0) await Post(WorkerRole, "/worker/work-allocations/confirm-batch", new { workAllocationIds = ids });
    }

    public static async Task SaveOutputAsync(Sew s, int operationIndex, int qty, string shift = "Morning", int lineIndex = 0) =>
        await SeedKit.CallAsync(LeaderRole, HttpMethod.Post, "/team-leader/output-records", new
        {
            workDate = Iso(), shiftCode = shift, orderLineId = s.OrderLineIds[lineIndex],
            rows = new[] { new { operationId = s.OperationIds[operationIndex], workerId = WorkerId, quantity = qty } },
        });

    public static async Task<Sew> NewWithOutputAsync(int qty = 10, bool finalToo = true)
    {
        var s = await NewFullAsync(allocate: 0, assign: true, qty: qty);
        foreach (var op in s.OperationIds) await AllocateAsync(s.OrderLineIds[0], op, qty);
        await ConfirmPendingAsync();
        for (var i = 0; i < s.OperationIds.Length; i++)
            if (finalToo || i < s.OperationIds.Length - 1) await SaveOutputAsync(s, i, qty);
        return s;
    }

    public static async Task<int> NewQcAsync(Sew s, int qty, bool ended = false)
    {
        var now = DateTime.Now;
        var shift = ended ? "Morning" : now.Hour < 12 ? "Morning" : now.Hour < 17 ? "Afternoon" : "Overtime";
        var time = ended ? "10:00:00" : now.ToString("HH:mm:00");
        var data = await SeedKit.CallAsync("QaQc", HttpMethod.Post, "/qa-qc/qc-batches", new
        {
            workDate = Iso(), shiftCode = shift, batchTime = time, orderLineId = s.OrderLineIds[0], finishedQty = qty,
        });
        return data.GetInt32();
    }

    public static async Task<int> NewDefectAsync(Sew s, string type = "Rework", int qty = 3, string reason = "SkippedStitch")
    {
        var data = await SeedKit.CallAsync(LeaderRole, HttpMethod.Post, "/team-leader/defect-records", new
        {
            workDate = Iso(), orderLineId = s.OrderLineIds[0], operationId = s.OperationIds[0], responsibleWorkerId = WorkerId,
            defectType = type, quantity = qty, reasonCode = reason,
        });
        return data.GetInt32();
    }

    public static async Task<Sew> NewQcStockAsync(int qty = 10)
    {
        var s = await NewWithOutputAsync(qty);
        await NewQcAsync(s, qty);
        return s;
    }

    public static async Task<int> NewFgHandoverAsync(Sew s)
    {
        await SeedKit.CallAsync("QaQc", HttpMethod.Post, "/qa-qc/fg-handovers/handover-all", new { });
        var list = await SeedKit.CallAsync("QaQc", HttpMethod.Get, $"/qa-qc/fg-handovers?page=1&pageSize=20&keyword={s.OrderCode}");
        return list.GetProperty("items")[0].GetProperty("fgHandoverId").GetInt32();
    }

    public static async Task ConfirmFgAsync(int id, decimal? qty = null, string? reason = null)
    {
        var d = await SeedKit.CallAsync("WarehouseKeeper", HttpMethod.Get, $"/warehouse-keeper/fg-handovers/{id}");
        await SeedKit.CallAsync("WarehouseKeeper", HttpMethod.Post, $"/warehouse-keeper/fg-handovers/{id}/confirm", new
        {
            lines = d.GetProperty("lines").EnumerateArray().Select(l => new
            {
                fgHandoverLineId = l.GetProperty("fgHandoverLineId").GetInt32(),
                confirmedQty = qty ?? l.GetProperty("handedQty").GetDecimal(),
                discrepancyReason = reason,
            }),
        });
    }
    public static async Task CleanupAsync(Sew s)
    {
        await SeedKit.StopAutoOrdersAsync();
    }
}
