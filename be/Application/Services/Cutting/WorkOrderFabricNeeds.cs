using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>Số mét vải hệ thống tính cho lệnh cắt (ghép bìa, DEV-ALL-88) và phần còn xin được theo trần của lệnh (DEV-ALL-92).</summary>
public sealed class WorkOrderFabricNeeds : IWorkOrderFabricNeeds
{
    private static readonly string[] ClosedRequestStatuses = { RequestStatuses.Rejected, RequestStatuses.Cancelled, RequestStatuses.NotCompleted };

    private readonly IUnitOfWork _uow;
    private readonly WorkOrderFabricChecker _checker;

    public WorkOrderFabricNeeds(IUnitOfWork uow, WorkOrderFabricChecker checker)
    {
        _uow = uow; _checker = checker;
    }

    public Task<WorkOrder?> LoadAsync(int workOrderId, CancellationToken ct) =>
        _uow.Repository<WorkOrder>().Query().AsNoTracking()
            .Include(w => w.WorkOrderLines).ThenInclude(l => l.OrderLine).ThenInclude(o => o.ProductVariant).ThenInclude(v => v.ProductColor)
            .FirstOrDefaultAsync(w => w.WorkOrderId == workOrderId, ct);

    /// <summary>Vải hệ thống tính cho các dòng lệnh (đã lọc); NeedMeters null = chưa tính được.</summary>
    public async Task<IReadOnlyList<WorkOrderFabricCheckDto>> NeedsAsync(WorkOrder wo, IEnumerable<WorkOrderLine> lines, CancellationToken ct)
    {
        var cutLines = lines.Select(l => new CutLine(l.OrderLine.ProductVariantId, l.PlannedQty,
            $"{l.OrderLine.ProductVariant.ProductColor.Color} - {l.OrderLine.ProductVariant.SizeCode}", l.ProductComponentMaterialId)).ToList();
        if (cutLines.Count == 0) return [];
        var checks = await _checker.CheckAsync(wo.OrderId, wo.CuttingTeamId, cutLines, ct);
        return checks.Where(c => c.MaterialId > 0).ToList();
    }

    /// <summary>Trần = cần × (1 + tỉ lệ sai lệch), làm tròn xuống 2 số lẻ như số mét vải nhập được.</summary>
    public static decimal Cap(decimal needQty, decimal tolerancePercent) =>
        decimal.Floor(needQty * (1 + tolerancePercent / 100m) * 100m) / 100m;

    public async Task<IReadOnlyList<WorkOrderMaterialAllowanceDto>> AllowanceAsync(WorkOrder wo, int? exceptRequestId, CancellationToken ct) =>
        await AllowanceFromNeedsAsync(wo, await NeedsAsync(wo, wo.WorkOrderLines, ct), exceptRequestId, ct);

    /// <summary>
    /// Số vải đã xin của lệnh theo từng NVL (đơn bị từ chối / hủy / không làm được và đơn đang sửa không tính). Đơn đã hoàn thành thì tính
    /// theo số tổ thực nhận ở các phiếu cấp đã xác nhận (tổ nhận ít hơn đã xin thì phần chưa nhận được xin lại), chưa hoàn thành thì tính theo số xin.
    /// </summary>
    private async Task<Dictionary<int, decimal>> RequestedAsync(int workOrderId, int? exceptRequestId, CancellationToken ct)
    {
        var lines = await _uow.Repository<RequestLine>().Query().AsNoTracking()
            .Where(l => l.Request.WorkOrderId == workOrderId && l.Request.RequestTypeCode == RequestTypes.MaterialRequisition
                        && !ClosedRequestStatuses.Contains(l.Request.Status) && l.MaterialId != null
                        && (exceptRequestId == null || l.RequestId != exceptRequestId))
            .Select(l => new { l.RequestId, MaterialId = l.MaterialId!.Value, l.Quantity, l.Request.Status })
            .ToListAsync(ct);
        var completedIds = lines.Where(l => l.Status == RequestStatuses.Completed).Select(l => l.RequestId).Distinct().ToList();
        var received = (await _uow.Repository<MaterialIssueLine>().Query().AsNoTracking()
                .Where(l => l.MaterialIssue.Status == IssueStatuses.Received && l.MaterialIssue.RequestId != null
                            && completedIds.Contains(l.MaterialIssue.RequestId!.Value) && l.MaterialId != null)
                .Select(l => new { RequestId = l.MaterialIssue.RequestId!.Value, MaterialId = l.MaterialId!.Value, Qty = l.ConfirmedQty ?? 0 })
                .ToListAsync(ct))
            .GroupBy(x => (x.RequestId, x.MaterialId)).ToDictionary(g => g.Key, g => g.Sum(x => x.Qty));
        return lines.GroupBy(l => (l.RequestId, l.MaterialId)).Select(g => (g.Key.MaterialId, Qty:
                g.First().Status == RequestStatuses.Completed && received.TryGetValue(g.Key, out var got) ? got : g.Sum(l => l.Quantity)))
            .GroupBy(x => x.MaterialId).ToDictionary(g => g.Key, g => g.Sum(x => x.Qty));
    }

    /// <summary>Trần, đã xin (đơn xin NVL của lệnh, trừ đơn bị từ chối / hủy và đơn đang sửa) và còn xin được của từng vải.</summary>
    public async Task<IReadOnlyList<WorkOrderMaterialAllowanceDto>> AllowanceFromNeedsAsync(WorkOrder wo,
        IReadOnlyList<WorkOrderFabricCheckDto> needs, int? exceptRequestId, CancellationToken ct)
    {
        var requested = await RequestedAsync(wo.WorkOrderId, exceptRequestId, ct);
        var ids = needs.Select(n => n.MaterialId).ToList();
        var units = await _uow.Repository<Material>().Query().AsNoTracking().Where(m => ids.Contains(m.MaterialId))
            .ToDictionaryAsync(m => m.MaterialId, m => m.Unit, ct);

        return needs.Select(n =>
        {
            var cap = n.NeedMeters is { } need ? Cap(need, wo.FabricTolerancePercent) : (decimal?)null;
            var done = requested.GetValueOrDefault(n.MaterialId);
            return new WorkOrderMaterialAllowanceDto(n.MaterialId, n.MaterialCode, n.MaterialName, n.MaterialColor,
                units.GetValueOrDefault(n.MaterialId, string.Empty), n.NeedMeters, cap, done, cap is null ? null : Math.Max(0, cap.Value - done));
        }).ToList();
    }
}
