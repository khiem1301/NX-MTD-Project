using System.Globalization;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// UC51: tổ trưởng cắt nhập bàn cắt theo lệnh cắt: số lượng sau cắt từng màu - size và số mét vải đã dùng của bàn (DEV-ALL-90).
/// Chặn khi vượt kế hoạch + % dư hoặc vượt vải còn lại của tổ; cảnh báo khi vượt kế hoạch.
/// </summary>
public sealed class CuttingLayService : ICuttingLayService
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    private readonly IUnitOfWork _uow;
    private readonly IAppLock _locks;
    private readonly IClock _clock;
    private readonly FabricPlanner _planner;

    public CuttingLayService(IUnitOfWork uow, IAppLock locks, IClock clock, FabricPlanner planner)
    {
        _uow = uow; _locks = locks; _clock = clock; _planner = planner;
    }

    private IQueryable<CuttingLay> Lays => _uow.Repository<CuttingLay>().Query();

    public async Task<Result<PagedResult<CuttingLayDto>>> GetPagedAsync(CuttingLayQuery query, int cuttingTeamId,
        CancellationToken ct)
    {
        var page = await Lays.AsNoTracking()
            .Where(l => l.CuttingTeamId == cuttingTeamId)
            .Where(l => query.WorkOrderId == null || l.WorkOrderId == query.WorkOrderId)
            .Where(l => query.WorkDate == null || l.WorkDate == query.WorkDate)
            .Where(l => string.IsNullOrEmpty(query.Status) || l.Status == query.Status)
            .OrderByDescending(l => l.CuttingLayId)
            .ToPagedAsync(ToDto(), query, ct);
        return Result<PagedResult<CuttingLayDto>>.Success(page with { Items = page.Items.Select(WithSizeSummary).ToList() });
    }

    public async Task<Result<CuttingLayDto>> GetByIdAsync(int layId, int cuttingTeamId, CancellationToken ct)
    {
        var dto = await Lays.AsNoTracking().Where(l => l.CuttingLayId == layId).Select(ToDto()).FirstOrDefaultAsync(ct);
        if (dto is null) return WarehouseFailures.NotFound<CuttingLayDto>();
        dto = WithSizeSummary(dto);
        var teamId = await Lays.Where(l => l.CuttingLayId == layId).Select(l => l.CuttingTeamId).FirstAsync(ct);
        return teamId == cuttingTeamId ? Result<CuttingLayDto>.Success(dto) : WarehouseFailures.TeamMismatch<CuttingLayDto>();
    }

    public async Task<Result<CuttingLayDto>> CreateAsync(SaveCuttingLayDto dto, int cuttingTeamId, CancellationToken ct)
    {
        var saved = await _uow.InTransactionAsync(async () =>
        {
            await _locks.AcquireAsync(WorkOrderLock.Of(dto.WorkOrderId), ct);
            var (error, wo) = await LoadWorkOrderAsync(dto.WorkOrderId, cuttingTeamId, ct);
            if (error is not null) return WarehouseFailures.From<(int, string?)>(error);

            var lay = new CuttingLay { CuttingTeamId = cuttingTeamId, Status = CuttingLayStatuses.Recorded };
            var applied = await ApplyAsync(lay, dto, wo!, ct);
            if (!applied.IsSuccess) return WarehouseFailures.From<(int, string?)>(applied);
            lay.LaySequence = await NextSequenceAsync(cuttingTeamId, dto.WorkDate, dto.ShiftCode, ct);

            if (wo!.Status == WorkOrderStatuses.Open) wo.Status = WorkOrderStatuses.Cutting;
            await _uow.Repository<CuttingLay>().AddAsync(lay);
            await _uow.SaveChangesAsync();
            return Result<(int, string?)>.Success((lay.CuttingLayId, applied.Message));
        });
        return await ReloadAsync(saved, cuttingTeamId, ct);
    }

    public async Task<Result<CuttingLayDto>> UpdateAsync(int layId, SaveCuttingLayDto dto, int cuttingTeamId,
        CancellationToken ct)
    {
        var saved = await _uow.InTransactionAsync(async () =>
        {
            await _locks.AcquireAsync(WorkOrderLock.Of(dto.WorkOrderId), ct);
            var lay = await Lays.Include(l => l.CuttingLayLines).Include(l => l.CuttingLayFabrics)
                .FirstOrDefaultAsync(l => l.CuttingLayId == layId, ct);
            if (lay is null) return WarehouseFailures.NotFound<(int, string?)>();
            if (lay.CuttingTeamId != cuttingTeamId) return WarehouseFailures.TeamMismatch<(int, string?)>();
            if (lay.Status != CuttingLayStatuses.Recorded)
                return Result<(int, string?)>.Failure(ErrorCodes.WarehouseInvalidStatus, WarehouseMessages.LayLocked);

            var (error, wo) = await LoadWorkOrderAsync(dto.WorkOrderId, cuttingTeamId, ct);
            if (error is not null) return WarehouseFailures.From<(int, string?)>(error);

            var moved = lay.WorkDate != dto.WorkDate || lay.ShiftCode != dto.ShiftCode;
            _uow.Repository<CuttingLayLine>().RemoveRange(lay.CuttingLayLines.ToList());
            _uow.Repository<CuttingLayFabric>().RemoveRange(lay.CuttingLayFabrics.ToList());
            var applied = await ApplyAsync(lay, dto, wo!, ct);
            if (!applied.IsSuccess) return WarehouseFailures.From<(int, string?)>(applied);
            if (moved) lay.LaySequence = await NextSequenceAsync(cuttingTeamId, dto.WorkDate, dto.ShiftCode, ct);

            await _uow.SaveChangesAsync();
            return Result<(int, string?)>.Success((lay.CuttingLayId, applied.Message));
        });
        return await ReloadAsync(saved, cuttingTeamId, ct);
    }

    private async Task<Result<CuttingLayDto>> ReloadAsync(Result<(int Id, string? Warning)> saved, int teamId,
        CancellationToken ct)
    {
        if (!saved.IsSuccess) return WarehouseFailures.From<CuttingLayDto>(saved);
        var dto = await GetByIdAsync(saved.Data.Id, teamId, ct);
        return Result<CuttingLayDto>.Success(dto.Data!, saved.Data.Warning);
    }

    private async Task<(Result? Error, WorkOrder? WorkOrder)> LoadWorkOrderAsync(int workOrderId, int teamId,
        CancellationToken ct)
    {
        var wo = await _uow.Repository<WorkOrder>().Query().Include(w => w.WorkOrderLines).ThenInclude(l => l.OrderLine).ThenInclude(o => o.ProductVariant).ThenInclude(v => v.ProductColor)
            .FirstOrDefaultAsync(w => w.WorkOrderId == workOrderId, ct);
        if (wo is null) return (WarehouseFailures.NotFound(), null);
        if (wo.CuttingTeamId != teamId) return (WarehouseFailures.TeamMismatch(), null);
        return WorkOrderStatuses.AllowsWork(wo.Status)
            ? (null, wo)
            : (Result.Failure(ErrorCodes.WarehouseInvalidStatus, WarehouseMessages.WorkOrderNotCuttable), null);
    }

    /// <summary>Gán dữ liệu bàn cắt và kiểm tra trần; Success kèm Message = cảnh báo vượt kế hoạch (nếu có).</summary>
    private async Task<Result> ApplyAsync(CuttingLay lay, SaveCuttingLayDto dto, WorkOrder wo, CancellationToken ct)
    {
        var planned = wo.WorkOrderLines.GroupBy(l => (l.OrderLineId, l.ProductComponentMaterialId))
            .ToDictionary(g => g.Key, g => g.Sum(l => l.PlannedQty));
        if (dto.Lines.Any(l => !planned.ContainsKey((l.OrderLineId, l.ProductComponentMaterialId))))
            return Result.Failure(ErrorCodes.WarehouseInvalidReference, WarehouseMessages.LayOrderLineNotInWorkOrder);
        var date = CheckWorkDate(dto.WorkDate, wo);
        if (date is not null) return date;
        var fabric = await CheckFabricAsync(dto, wo, ct) ?? await CheckFabricRemainingAsync(dto, wo, lay.CuttingLayId, ct);
        if (fabric is not null) return fabric;

        var lines = dto.Lines.Select(l => new CuttingLayLine
        {
            OrderLineId = l.OrderLineId,
            ProductComponentMaterialId = l.ProductComponentMaterialId,
            ActualQty = l.ActualQty,
        }).ToList();
        var cap = await CheckCapAsync(wo, lay.CuttingLayId, lines, planned, ct);
        if (!cap.IsSuccess) return cap;
        var handed = await CheckHandedAsync(wo, lay.CuttingLayId, lines, ct);
        if (handed is not null) return handed;

        lay.WorkOrderId = wo.WorkOrderId;
        lay.WorkDate = dto.WorkDate;
        lay.ShiftCode = dto.ShiftCode;
        lay.Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
        lay.CuttingLayLines = lines;
        lay.CuttingLayFabrics = dto.Fabrics.Select(f => new CuttingLayFabric { MaterialId = f.MaterialId, UsedM = f.UsedM }).ToList();
        return cap;
    }

    /// <summary>Bàn cắt đã làm rồi mới ghi: ngày cắt không sau hôm nay, không trước ngày lập lệnh cắt.</summary>
    private Result? CheckWorkDate(DateOnly workDate, WorkOrder wo)
    {
        if (workDate > _clock.Today)
            return Result.Failure(ErrorCodes.WarehouseInvalidReference, WarehouseMessages.LayWorkDateFuture);
        var created = DateOnly.FromDateTime(wo.CreatedAt);
        return workDate < created
            ? Result.Failure(ErrorCodes.WarehouseInvalidReference,
                string.Format(WarehouseMessages.LayWorkDateBeforeWorkOrder, created.ToString("dd/MM/yyyy")))
            : null;
    }

    /// <summary>
    /// Vải của bàn phải đủ đúng bộ vải các dòng cắt cần (DEV-ALL-93): dòng cả bộ cần mọi vải chi tiết PANEL của màu áo,
    /// dòng cắt bù / cắt lẻ cần vải của dòng định mức đó.
    /// </summary>
    private async Task<Result?> CheckFabricAsync(SaveCuttingLayDto dto, WorkOrder wo, CancellationToken ct)
    {
        var colorOf = wo.WorkOrderLines.GroupBy(l => l.OrderLineId)
            .ToDictionary(g => g.Key, g => g.First().OrderLine.ProductVariant.ProductColorId);
        var needs = await _planner.FabricIdsByLineAsync(
            dto.Lines.Select(l => new FabricLine(colorOf[l.OrderLineId], l.ProductComponentMaterialId)), ct);
        var required = needs.Values.SelectMany(ids => ids).ToHashSet();
        var given = dto.Fabrics.Select(f => f.MaterialId).ToHashSet();
        if (required.SetEquals(given)) return null;

        var ids = required.Union(given).ToList();
        var codes = await _uow.Repository<Material>().Query().AsNoTracking().Where(m => ids.Contains(m.MaterialId))
            .ToDictionaryAsync(m => m.MaterialId, m => m.MaterialCode, ct);
        string List(IEnumerable<int> set) => set.Any() ? string.Join(", ", set.Select(id => codes.GetValueOrDefault(id, id.ToString()))) : "—";
        return Result.Failure(ErrorCodes.WarehouseInvalidReference,
            string.Format(WarehouseMessages.LayFabricsMismatch, List(required.Except(given)), List(given.Except(required))));
    }

    /// <summary>
    /// Mỗi vải: còn lại của lệnh = vải đã nhận theo lệnh − đã trả về kho theo lệnh − số mét các bàn khác của lệnh đã dùng,
    /// cùng cách tính với "vải còn lại" ở lệnh cắt (mỗi lệnh tính riêng, không gộp vải của lệnh khác cùng đơn). Bàn này dùng nhiều hơn số còn lại thì chặn. Bàn cũ chưa có số mét không trừ được.
    /// </summary>
    private async Task<Result?> CheckFabricRemainingAsync(SaveCuttingLayDto dto, WorkOrder wo, int exceptLayId, CancellationToken ct)
    {
        var over = new List<string>();
        foreach (var fabric in dto.Fabrics)
        {
            var held = await _planner.GetWorkOrderHoldingAsync(wo.WorkOrderId, fabric.MaterialId, ct);
            var usedByOthers = await _uow.Repository<CuttingLayFabric>().Query()
                .Where(f => f.CuttingLay.WorkOrderId == wo.WorkOrderId && f.MaterialId == fabric.MaterialId && f.CuttingLayId != exceptLayId)
                .SumAsync(f => f.UsedM ?? 0m, ct);
            var remaining = Math.Max(0, held - usedByOthers);
            var used = fabric.UsedM ?? 0m;
            if (used > remaining)
                over.Add(string.Format(WarehouseMessages.LayFabricOverRemainingLine, await CodeAsync(fabric.MaterialId, ct),
                    Format(used), Format(remaining)));
        }
        return over.Count == 0
            ? null
            : Result.Failure(ErrorCodes.WarehouseInsufficientStock, string.Format(WarehouseMessages.LayFabricOverRemaining, string.Join("; ", over)));
    }

    private Task<string> CodeAsync(int materialId, CancellationToken ct) =>
        _uow.Repository<Material>().Query().Where(m => m.MaterialId == materialId).Select(m => m.MaterialCode).FirstAsync(ct);

    private static string Format(decimal qty) => qty.ToString("#,0.##", Vietnamese);

    private async Task<Result> CheckCapAsync(WorkOrder wo, int exceptLayId, IReadOnlyList<CuttingLayLine> lines,
        IReadOnlyDictionary<(int OrderLineId, int? ProductComponentMaterialId), int> planned, CancellationToken ct)
    {
        var surplus = await SurplusPercentAsync(ct);
        var cut = await _uow.Repository<CuttingLayLine>().Query()
            .Where(l => l.CuttingLay.WorkOrderId == wo.WorkOrderId && l.CuttingLayId != exceptLayId)
            .GroupBy(l => new { l.OrderLineId, l.ProductComponentMaterialId }).Select(g => new { g.Key, Qty = g.Sum(l => l.ActualQty) })
            .ToDictionaryAsync(x => (x.Key.OrderLineId, x.Key.ProductComponentMaterialId), x => x.Qty, ct);

        var over = new List<string>();
        var warn = false;
        foreach (var line in lines)
        {
            var ol = wo.WorkOrderLines.First(l => l.OrderLineId == line.OrderLineId).OrderLine;
            var plan = planned[(line.OrderLineId, line.ProductComponentMaterialId)];
            var before = cut.GetValueOrDefault((line.OrderLineId, line.ProductComponentMaterialId));
            switch (CuttingLayCalculator.Check(plan, before, line.ActualQty, surplus))
            {
                case CutCapCheck.OverCap:
                    over.Add($"{ol.ProductVariant.ProductColor.Color}-{ol.ProductVariant.SizeCode}: kế hoạch {plan}, tối đa {CuttingLayCalculator.Cap(plan, surplus)}, đã cắt {before}, bàn này {line.ActualQty}");
                    break;
                case CutCapCheck.OverPlanWithinSurplus:
                    warn = true;
                    break;
            }
        }
        if (over.Count > 0)
            return Result.Failure(ErrorCodes.CuttingQtyExceedsPlan, $"{WarehouseMessages.LayQtyExceedsPlan} ({surplus}%): {string.Join("; ", over)}.");
        return Result.Success(warn ? WarehouseMessages.LayQtyOverPlanWarning : null);
    }

    /// <summary>Sửa bàn không được làm số đã cắt của dòng xuống dưới số đã bàn giao (phiếu chờ theo số giao, phiếu đã nhận theo số nhận).</summary>
    private async Task<Result?> CheckHandedAsync(WorkOrder wo, int layId, IReadOnlyList<CuttingLayLine> lines, CancellationToken ct)
    {
        if (layId == 0) return null;   // bàn mới chỉ làm tăng số đã cắt
        var handed = await _uow.Repository<CutHandoverLine>().Query()
            .Where(l => l.CutHandover.WorkOrderId == wo.WorkOrderId
                        && (l.CutHandover.Status == HandoverStatuses.Pending || l.CutHandover.Status == HandoverStatuses.Confirmed))
            .Select(l => new { l.OrderLineId, l.ProductComponentMaterialId,
                Qty = l.CutHandover.Status == HandoverStatuses.Confirmed ? l.ConfirmedQty ?? l.HandedQty : l.HandedQty })
            .ToListAsync(ct);
        if (handed.Count == 0) return null;
        var others = await _uow.Repository<CuttingLayLine>().Query()
            .Where(l => l.CuttingLay.WorkOrderId == wo.WorkOrderId && l.CuttingLayId != layId)
            .Select(l => new { l.OrderLineId, l.ProductComponentMaterialId, l.ActualQty })
            .ToListAsync(ct);
        var below = handed.GroupBy(h => (h.OrderLineId, h.ProductComponentMaterialId)).Any(g =>
            others.Where(o => (o.OrderLineId, o.ProductComponentMaterialId) == g.Key).Sum(o => o.ActualQty)
            + lines.Where(o => (o.OrderLineId, o.ProductComponentMaterialId) == g.Key).Sum(o => o.ActualQty)
            < g.Sum(h => h.Qty));
        return below ? Result.Failure(ErrorCodes.CuttingHandoverExceedsCut, WarehouseMessages.LayQtyBelowHandedOver) : null;
    }

    private async Task<decimal> SurplusPercentAsync(CancellationToken ct)
    {
        var raw = await _uow.Repository<SystemSetting>().Query().Where(s => s.SettingKey == SettingKeys.CutSurplusPercent)
            .Select(s => s.SettingValue).FirstOrDefaultAsync(ct);
        return decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : 0m;
    }

    /// <summary>Số thứ tự bàn trong ca của tổ (unique theo tổ + ngày + ca); khóa để hai người lưu cùng lúc không trùng.</summary>
    private async Task<short> NextSequenceAsync(int teamId, DateOnly date, string shift, CancellationToken ct)
    {
        await _locks.AcquireAsync($"lay-seq:{teamId}:{date:yyyyMMdd}:{shift}", ct);
        var max = await Lays.Where(l => l.CuttingTeamId == teamId && l.WorkDate == date && l.ShiftCode == shift)
            .MaxAsync(l => (short?)l.LaySequence, ct);
        return (short)((max ?? 0) + 1);
    }

    /// <summary>Số lượng sau cắt theo size, VD "S:20, M:30"; lệnh nhiều màu thì ghi kèm màu "Đỏ-S:20".</summary>
    private static CuttingLayDto WithSizeSummary(CuttingLayDto lay)
    {
        var multiColor = lay.Lines.Select(l => l.Color).Distinct().Count() > 1;
        return lay with
        {
            SizeSummary = string.Join(", ", lay.Lines.Select(l => $"{(multiColor ? l.Color + "-" : string.Empty)}{l.SizeCode}:{l.ActualQty}")),
        };
    }

    private static System.Linq.Expressions.Expression<Func<CuttingLay, CuttingLayDto>> ToDto() => l =>
        new CuttingLayDto(l.CuttingLayId, l.WorkOrderId, l.WorkOrder.WorkOrderCode, l.WorkDate, l.ShiftCode,
            l.LaySequence,
            l.CuttingLayFabrics.OrderBy(f => f.Material.MaterialCode).Select(f => new CuttingLayFabricDto(f.MaterialId,
                f.Material.MaterialCode, f.Material.MaterialName, f.Material.Color, f.UsedM)).ToList(),
            string.Empty, l.Note, l.Status, l.CreatedAt,
            l.CuttingLayLines.OrderBy(x => x.CuttingLayLineId).Select(x => new CuttingLayLineDto(x.CuttingLayLineId,
                x.OrderLineId, x.ProductComponentMaterialId, x.ProductComponentMaterial == null ? null : x.ProductComponentMaterial.ProductComponent.ComponentName + " – " + x.ProductComponentMaterial.Material.MaterialName + (x.ProductComponentMaterial.Material.Color == "" ? "" : " " + x.ProductComponentMaterial.Material.Color),
                x.OrderLine.ProductVariant.ProductColor.Color, x.OrderLine.ProductVariant.SizeCode, x.ActualQty)).ToList());
}
