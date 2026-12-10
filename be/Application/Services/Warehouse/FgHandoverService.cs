using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// UC44: QA/QC gom số hàng đạt QC để bàn giao thành phẩm vào kho FINISHED (được giao một phần, tổng giao ≤ số QC đạt);
/// Thủ kho đếm, xác nhận (tăng tồn thành phẩm, lệch phải có lý do) hoặc từ chối có lý do (R11).
/// </summary>
public sealed class FgHandoverService : IFgHandoverService
{
    private readonly IUnitOfWork _uow;
    private readonly IStockService _stock;
    private readonly IOutputQueryService _output;
    private readonly IDocumentCodeGenerator _codes;
    private const string FgHandoverLink = "/warehouse/fg-handovers";

    private readonly INotificationService _notifier;
    private readonly IAppLock _locks;
    private readonly IClock _clock;
    private readonly ILogger<FgHandoverService> _logger;

    public FgHandoverService(IUnitOfWork uow, IStockService stock, IOutputQueryService output,
        IDocumentCodeGenerator codes, INotificationService notifier, IAppLock locks, IClock clock,
        ILogger<FgHandoverService> logger)
    {
        _uow = uow; _stock = stock; _output = output; _codes = codes; _notifier = notifier; _locks = locks;
        _clock = clock; _logger = logger;
    }

    private IQueryable<FgHandover> Handovers => _uow.Repository<FgHandover>().Query();

    public async Task<Result<PagedResult<FgHandoverListItemDto>>> GetPagedAsync(FgHandoverQuery query,
        int? inspectorId, CancellationToken ct)
    {
        var keyword = query.Keyword?.Trim();
        var page = await Handovers.AsNoTracking()
            .Where(h => inspectorId == null || h.InspectorId == inspectorId)
            .Where(h => string.IsNullOrEmpty(query.Status) || h.Status == query.Status)
            .Where(h => query.OrderId == null || h.OrderId == query.OrderId)
            .Where(h => string.IsNullOrEmpty(keyword) || h.HandoverCode.Contains(keyword)
                        || h.Order.OrderCode.Contains(keyword) || h.Product.ProductCode.Contains(keyword))
            .OrderByDescending(h => h.FgHandoverId)
            .ToPagedAsync(h => new FgHandoverListItemDto(h.FgHandoverId, h.HandoverCode, h.OrderId, h.Order.OrderCode,
                h.ProductId, h.Product.ProductCode, h.InspectorId, h.Inspector.FullName, h.HandedAt, h.Status,
                h.ConfirmedByNavigation == null ? null : h.ConfirmedByNavigation.FullName, h.ConfirmedAt,
                h.FgHandoverLines.Sum(l => l.HandedQty)), query, ct);
        return Result<PagedResult<FgHandoverListItemDto>>.Success(page);
    }

    public async Task<Result<FgHandoverDto>> GetByIdAsync(int handoverId, int? inspectorId, CancellationToken ct)
    {
        var dto = await Handovers.AsNoTracking().Where(h => h.FgHandoverId == handoverId)
            .Select(h => new FgHandoverDto(h.FgHandoverId, h.HandoverCode, h.OrderId, h.Order.OrderCode, h.ProductId,
                h.Product.ProductCode, h.InspectorId, h.Inspector.FullName, h.HandedAt, h.Status,
                h.ConfirmedByNavigation == null ? null : h.ConfirmedByNavigation.FullName, h.ConfirmedAt, h.RejectReason,
                h.FgHandoverLines.OrderBy(l => l.FgHandoverLineId).Select(l => new FgHandoverLineDto(
                    l.FgHandoverLineId, l.OrderLineId, l.OrderLine.ProductVariant.ProductColor.Color, l.OrderLine.ProductVariant.SizeCode, l.HandedQty,
                    l.ConfirmedQty, l.DiscrepancyReason)).ToList()))
            .FirstOrDefaultAsync(ct);
        if (dto is null) return WarehouseFailures.NotFound<FgHandoverDto>();
        // QA/QC chỉ xem phiếu của mình: phiếu người khác trả "không tìm thấy" như các luồng khác (R1).
        return inspectorId is not null && dto.InspectorId != inspectorId
            ? WarehouseFailures.NotFound<FgHandoverDto>()
            : Result<FgHandoverDto>.Success(dto);
    }

    public async Task<Result<IReadOnlyList<FgHandoverableLineDto>>> GetHandoverableAsync(int orderId, CancellationToken ct,
        int? sewingTeamId = null)
    {
        var order = await _uow.Repository<CustomerOrder>().Query().AsNoTracking()
            .FirstOrDefaultAsync(o => o.OrderId == orderId, ct);
        if (order is null) return WarehouseFailures.NotFound<IReadOnlyList<FgHandoverableLineDto>>();
        // QA/QC thuộc tổ may: đơn tổ không được chia và chưa kiểm đợt nào thì không xem được số liệu của tổ khác.
        if (sewingTeamId is { } team && !await IsTeamOrderAsync(team, orderId, ct))
            return Result<IReadOnlyList<FgHandoverableLineDto>>.Success([]);
        return Result<IReadOnlyList<FgHandoverableLineDto>>.Success(await HandoverableAsync(orderId, null, ct));
    }

    private async Task<bool> IsTeamOrderAsync(int teamId, int orderId, CancellationToken ct) =>
        await _uow.Repository<OrderLineTeam>().Query().AnyAsync(a => a.SewingTeamId == teamId && a.OrderLine.OrderId == orderId, ct)
        || await _uow.Repository<QcBatch>().Query().AnyAsync(b => b.SewingTeamId == teamId && b.OrderLine.OrderId == orderId, ct);

    public async Task<Result<FgHandoverDto>> CreateAsync(CreateFgHandoverDto dto, int inspectorId, CancellationToken ct)
    {
        var created = await _uow.InTransactionAsync(() => StoreHandoverAsync(dto, inspectorId, ct));
        return created.IsSuccess
            ? await GetByIdAsync(created.Data, inspectorId, ct)
            : WarehouseFailures.From<FgHandoverDto>(created);
    }

    /// <summary>Kiểm dòng đơn và số lượng rồi lưu phiếu bàn giao thành phẩm và báo Thủ kho.</summary>
    private async Task<Result<int>> StoreHandoverAsync(CreateFgHandoverDto dto, int inspectorId, CancellationToken ct)
    {
        var order = await _uow.Repository<CustomerOrder>().Query().FirstOrDefaultAsync(o => o.OrderId == dto.OrderId, ct);
        if (order is null) return WarehouseFailures.NotFound<int>();
        if (OrderStatuses.Closed.Contains(order.Status))
            return Result<int>.Failure(ErrorCodes.WarehouseOrderClosed, WarehouseMessages.OrderClosed);

        await _locks.AcquireAsync($"fg-handover:{order.OrderId}", ct);
        var remaining = (await HandoverableAsync(order.OrderId, dto.ProductId, ct)).ToDictionary(r => r.OrderLineId);
        if (dto.Lines.Any(l => !remaining.ContainsKey(l.OrderLineId)))
            return Result<int>.Failure(ErrorCodes.WarehouseInvalidReference, WarehouseMessages.FgLineNotInOrder);
        var over = dto.Lines.Where(l => l.HandedQty > remaining[l.OrderLineId].RemainingQty)
            .Select(l => $"{remaining[l.OrderLineId].Color}-{remaining[l.OrderLineId].SizeCode}: còn {remaining[l.OrderLineId].RemainingQty}, giao {l.HandedQty}")
            .ToList();
        if (over.Count > 0)
            return Result<int>.Failure(ErrorCodes.FgHandoverExceedsQc,
                $"{WarehouseMessages.FgHandoverExceedsQc}: {string.Join("; ", over)}.");

        var handover = new FgHandover
        {
            HandoverCode = await _codes.NextAsync<FgHandover>(DocumentPrefixes.FgHandover, h => h.HandoverCode, ct),
            OrderId = order.OrderId,
            ProductId = dto.ProductId,
            InspectorId = inspectorId,
            HandedAt = _clock.Now,
            Status = HandoverStatuses.Pending,
            FgHandoverLines = dto.Lines.Select(l => new FgHandoverLine { OrderLineId = l.OrderLineId, HandedQty = l.HandedQty }).ToList(),
        };
        await _uow.Repository<FgHandover>().AddAsync(handover);
        await _notifier.NotifyRoleAsync(RoleCodes.WarehouseKeeper, new NotificationMessage(NotificationSources.Warehouse,
            "Chờ nhận thành phẩm", $"QA/QC đã lập phiếu {handover.HandoverCode} cho đơn {order.OrderCode}, vui lòng đếm và nhận vào kho.",
            null), ct);
        await _uow.SaveChangesAsync();
        return Result<int>.Success(handover.FgHandoverId, WarehouseMessages.FgHandoverCreated);
    }

    public async Task<Result<IReadOnlyList<FgTeamHandoverableLineDto>>> GetTeamHandoverableAsync(int? teamId, CancellationToken ct) =>
        teamId is null
            ? Result<IReadOnlyList<FgTeamHandoverableLineDto>>.Failure(ErrorCodes.ProductionForbidden, Messages.QcSewingTeamRequired, ResultKind.Forbidden)
            : Result<IReadOnlyList<FgTeamHandoverableLineDto>>.Success(await TeamHandoverableAsync(teamId.Value, ct));

    /// <summary>DEV-ALL-183: QA/QC của tổ bàn giao thành phẩm còn lại của tổ (toàn bộ, hoặc chỉ các dòng đơn đã chọn); mỗi đơn + mã hàng một phiếu (phiếu vẫn một đơn một mã hàng).</summary>
    public Task<Result<FgHandoverAllResultDto>> CreateAllForTeamAsync(int? teamId, int inspectorId, IReadOnlyList<int>? orderLineIds, CancellationToken ct) =>
        _uow.InTransactionAsync(async () =>
        {
            if (teamId is null)
                return Result<FgHandoverAllResultDto>.Failure(ErrorCodes.ProductionForbidden, Messages.QcSewingTeamRequired, ResultKind.Forbidden);
            if (orderLineIds is { Count: 0 })
                return Result<FgHandoverAllResultDto>.Failure(ErrorCodes.CommonValidation, WarehouseMessages.FgNoLineSelected, ResultKind.Validation);
            var lines = (await TeamHandoverableAsync(teamId.Value, ct))
                .Where(l => orderLineIds is null || orderLineIds.Contains(l.OrderLineId)).ToList();
            if (lines.Count == 0)
                return Result<FgHandoverAllResultDto>.Failure(ErrorCodes.FgHandoverExceedsQc, WarehouseMessages.FgNothingToHandOver);

            var codes = new List<string>();
            foreach (var group in lines.GroupBy(l => (l.OrderId, l.ProductId)))
            {
                var dto = new CreateFgHandoverDto(group.Key.OrderId, group.Key.ProductId,
                    group.Select(l => new CreateHandoverLineDto(l.OrderLineId, l.RemainingQty)).ToList());
                var stored = await StoreHandoverAsync(dto, inspectorId, ct);
                if (!stored.IsSuccess) return WarehouseFailures.From<FgHandoverAllResultDto>(stored);
                codes.Add(await Handovers.AsNoTracking().Where(h => h.FgHandoverId == stored.Data).Select(h => h.HandoverCode).FirstAsync(ct));
            }
            var total = lines.Sum(l => l.RemainingQty);
            return Result<FgHandoverAllResultDto>.Success(new FgHandoverAllResultDto(codes.Count, total, codes),
                string.Format(WarehouseMessages.FgHandoverAllCreated, codes.Count, total));
        });

    public Task<Result> ConfirmAsync(int handoverId, ConfirmFgHandoverDto dto, int employeeId, CancellationToken ct) =>
        _uow.InTransactionAsync(async () =>
        {
            var handover = await Handovers.Include(h => h.FgHandoverLines).FirstOrDefaultAsync(h => h.FgHandoverId == handoverId, ct);
            if (handover is null) return WarehouseFailures.NotFound();
            if (handover.Status != HandoverStatuses.Pending) return WarehouseFailures.InvalidStatus();

            var byId = dto.Lines.ToDictionary(l => l.FgHandoverLineId);
            if (byId.Count != handover.FgHandoverLines.Count || handover.FgHandoverLines.Any(l => !byId.ContainsKey(l.FgHandoverLineId)))
                return Result.Failure(ErrorCodes.WarehouseInvalidReference, WarehouseMessages.LinesRequired);
            foreach (var line in handover.FgHandoverLines)
            {
                var input = byId[line.FgHandoverLineId];
                if (input.ConfirmedQty > line.HandedQty)
                    return Result.Failure(ErrorCodes.WarehouseInvalidReference, WarehouseMessages.HandoverConfirmedExceedsHanded);
                if (input.ConfirmedQty != line.HandedQty && string.IsNullOrWhiteSpace(input.DiscrepancyReason))
                    return Result.Failure(ErrorCodes.WarehouseInvalidReference, WarehouseMessages.DiscrepancyReasonRequired);
                line.ConfirmedQty = input.ConfirmedQty;
                line.DiscrepancyReason = input.ConfirmedQty == line.HandedQty ? null : input.DiscrepancyReason!.Trim();
            }

            var today = _clock.Today;
            var movements = handover.FgHandoverLines.Where(l => l.ConfirmedQty > 0)
                .Select(l => new StockMovement(StockKey.Finished(l.OrderLineId), l.ConfirmedQty!.Value,
                    StockDocTypes.FgHandover, handover.FgHandoverId, l.FgHandoverLineId, today)).ToList();
            if (movements.Count > 0)
            {
                var posted = await _stock.PostAsync(movements, ct);
                if (!posted.IsSuccess) return posted;
            }

            handover.Status = HandoverStatuses.Confirmed;
            handover.ConfirmedBy = employeeId;
            handover.ConfirmedAt = _clock.Now;
            _notifier.NotifyEmployees(new[] { handover.InspectorId }, new NotificationMessage(NotificationSources.Warehouse,
                "Đã nhận thành phẩm", $"Thủ kho đã nhận phiếu bàn giao {handover.HandoverCode} vào kho.", null,
                nameof(FgHandover), handover.FgHandoverId));
            await NotifyShortfallAsync(handover, ct);
            await _uow.SaveChangesAsync();
            await CompareWithKpiAsync(handover, ct);
            await _uow.SaveChangesAsync();
            _logger.LogInformation("FG handover {HandoverCode} confirmed by employee {EmployeeId}", handover.HandoverCode, employeeId);
            return Result.Success(WarehouseMessages.FgHandoverConfirmed);
        });

    /// <summary>Kho nhận ít hơn QA/QC bàn giao: báo QA/QC số giao, số nhận và lý do (DEV-ALL-196).</summary>
    private async Task NotifyShortfallAsync(FgHandover handover, CancellationToken ct)
    {
        var reduced = handover.FgHandoverLines.Where(l => l.ConfirmedQty < l.HandedQty).ToList();
        if (reduced.Count == 0) return;
        var labels = await ShortfallNotice.LoadLabelsAsync(_uow, reduced.Select(l => (int?)l.OrderLineId), [], ct);
        var text = ShortfallNotice.Build($"Phiếu bàn giao {handover.HandoverCode}",
            reduced.Select(l => new ShortfallLine(labels.Of(l.OrderLineId, null), l.HandedQty, l.ConfirmedQty ?? 0, l.DiscrepancyReason)));
        _notifier.NotifyEmployees(new[] { handover.InspectorId }, new NotificationMessage(NotificationSources.Warehouse,
            ShortfallNotice.Title, text!, $"{FgHandoverLink}?id={handover.FgHandoverId}", nameof(FgHandover), handover.FgHandoverId));
    }

    /// <summary>
    /// Swimlane "Compare & Notify KPI result": mỗi lần kho nhận thành phẩm, báo Quản đốc một lần cho mỗi đơn + mã hàng. Phiếu bàn
    /// giao không ghi tổ nên số kho nhận chỉ so với tổng chỉ tiêu các tổ; từng tổ đạt hay chưa tính theo QA/QC của tổ, như màn KPI
    /// và "Kết thúc đơn". Chỉ báo; chốt và đóng KPI vẫn qua "Kết thúc đơn" của Quản đốc.
    /// </summary>
    private async Task CompareWithKpiAsync(FgHandover handover, CancellationToken ct)
    {
        var pairs = (await _uow.Repository<FgHandoverLine>().Query().AsNoTracking()
                .Where(l => l.FgHandoverId == handover.FgHandoverId)
                .Select(l => new { l.OrderLine.OrderId, l.OrderLine.ProductId }).ToListAsync(ct))
            .Distinct().ToList();
        foreach (var pair in pairs)
        {
            var targets = await _uow.Repository<KpiTarget>().Query().AsNoTracking()
                .Where(k => k.OrderId == pair.OrderId && k.ProductId == pair.ProductId && k.Status == KpiStatuses.Active)
                .OrderBy(k => k.SewingTeam.TeamCode)
                .Select(k => new { k.KpiTargetId, k.TargetFinishedQty, OrderCode = k.Order.OrderCode, ProductCode = k.Product.ProductCode, Team = k.SewingTeam.TeamCode })
                .ToListAsync(ct);
            if (targets.Count == 0) continue;

            var received = await _uow.Repository<FgHandoverLine>().Query().AsNoTracking()
                .Where(l => l.FgHandover.Status == HandoverStatuses.Confirmed && l.OrderLine.OrderId == pair.OrderId
                            && l.OrderLine.ProductId == pair.ProductId)
                .SumAsync(l => l.ConfirmedQty ?? 0, ct);
            var finished = await _output.GetKpiFinishedTotalsAsync(targets.Select(t => t.KpiTargetId).ToList(), ct);
            var teams = targets.Select(t => (t.Team, Done: finished.GetValueOrDefault(t.KpiTargetId), Target: t.TargetFinishedQty)).ToList();
            var total = teams.Sum(t => t.Target);
            var percent = total > 0 ? Math.Round(100m * received / total, 1) : 0m;
            var verdict = received >= total ? "đã đạt tổng chỉ tiêu" : $"chưa đạt, còn thiếu {total - received}";
            var byTeam = string.Join(", ", teams.Select(t => $"{t.Team} {t.Done}/{t.Target}{(t.Done >= t.Target ? " (đạt)" : "")}"));
            var finishHint = teams.Any(t => t.Done >= t.Target) ? " Tổ đạt có thể bấm Kết thúc đơn để chốt KPI." : "";
            await _notifier.NotifyRoleAsync(RoleCodes.Manager, new NotificationMessage(NotificationSources.Production,
                "Kết quả KPI sau khi kho nhận thành phẩm",
                $"Đơn {targets[0].OrderCode} mã hàng {targets[0].ProductCode}: kho đã nhận {received}/{total} ({percent:0.#}%), {verdict}. QA/QC theo tổ: {byTeam}.{finishHint}",
                "/kpi/targets"), ct);
        }
    }

    public async Task<Result> RejectAsync(int handoverId, ReasonDto dto, int employeeId, CancellationToken ct)
    {
        var handover = await Handovers.FirstOrDefaultAsync(h => h.FgHandoverId == handoverId, ct);
        if (handover is null) return WarehouseFailures.NotFound();
        if (handover.Status != HandoverStatuses.Pending) return WarehouseFailures.InvalidStatus();

        handover.Status = HandoverStatuses.Rejected;
        handover.RejectReason = dto.Reason.Trim();
        handover.ConfirmedBy = employeeId;
        handover.ConfirmedAt = _clock.Now;
        _notifier.NotifyEmployees(new[] { handover.InspectorId }, new NotificationMessage(NotificationSources.Warehouse,
            "Phiếu bàn giao bị từ chối", $"Thủ kho từ chối phiếu {handover.HandoverCode}: {handover.RejectReason}", null,
            nameof(FgHandover), handover.FgHandoverId));
        await _uow.SaveChangesAsync();
        return Result.Success(WarehouseMessages.FgHandoverRejected);
    }

    public async Task<Result> CancelAsync(int handoverId, int inspectorId, CancellationToken ct)
    {
        var handover = await Handovers.FirstOrDefaultAsync(h => h.FgHandoverId == handoverId && h.InspectorId == inspectorId, ct);
        if (handover is null) return WarehouseFailures.NotFound();
        if (handover.Status != HandoverStatuses.Pending) return WarehouseFailures.InvalidStatus();

        handover.Status = HandoverStatuses.Cancelled;
        await _notifier.NotifyRoleAsync(RoleCodes.WarehouseKeeper, new NotificationMessage(NotificationSources.Warehouse,
            WarehouseMessages.FgHandoverCancelledNotifyTitle,
            string.Format(WarehouseMessages.FgHandoverCancelledNotifyBody, handover.HandoverCode), FgHandoverLink,
            nameof(FgHandover), handover.FgHandoverId), ct);
        await _uow.SaveChangesAsync();
        return Result.Success(WarehouseMessages.FgHandoverCancelled);
    }

    /// <summary>
    /// Số còn bàn giao của tổ: với mỗi dòng đơn chưa đóng mà tổ có QC đạt, = min(QC đạt của tổ, QC đạt mọi tổ − đã bàn giao). Dòng đơn
    /// thường chỉ thuộc một tổ (chia đơn theo tổ) nên hai số này trùng nhau.
    /// </summary>
    private async Task<IReadOnlyList<FgTeamHandoverableLineDto>> TeamHandoverableAsync(int teamId, CancellationToken ct)
    {
        var closed = OrderStatuses.Closed.ToArray();
        var teamQc = await _uow.Repository<QcBatch>().Query().AsNoTracking()
            .Where(b => b.SewingTeamId == teamId && !closed.Contains(b.OrderLine.Order.Status))
            .GroupBy(b => b.OrderLineId).Select(g => new { OrderLineId = g.Key, Qty = g.Sum(b => b.FinishedQty) })
            .ToDictionaryAsync(x => x.OrderLineId, x => x.Qty, ct);
        if (teamQc.Count == 0) return [];

        var ids = teamQc.Keys.ToList();
        var lines = await _uow.Repository<OrderLine>().Query().AsNoTracking()
            .Where(l => ids.Contains(l.OrderLineId))
            .OrderBy(l => l.Order.OrderCode).ThenBy(l => l.ProductVariant.Product.ProductCode)
            .ThenBy(l => l.ProductVariant.ProductColor.Color).ThenBy(l => l.ProductVariant.SizeCode)
            .Select(l => new { l.OrderLineId, l.OrderId, l.Order.OrderCode, l.ProductId, l.ProductVariant.Product.ProductCode,
                l.ProductVariant.ProductColor.Color, l.ProductVariant.SizeCode })
            .ToListAsync(ct);
        var qcAll = await _output.GetQcFinishedByOrderLineAsync(ids, ct);
        var handed = await _uow.Repository<FgHandoverLine>().Query()
            .Where(l => ids.Contains(l.OrderLineId)
                        && (l.FgHandover.Status == HandoverStatuses.Pending || l.FgHandover.Status == HandoverStatuses.Confirmed))
            .GroupBy(l => l.OrderLineId).Select(g => new
            {
                g.Key,
                Qty = g.Sum(l => l.FgHandover.Status == HandoverStatuses.Confirmed ? l.ConfirmedQty ?? l.HandedQty : l.HandedQty),
            })
            .ToDictionaryAsync(x => x.Key, x => x.Qty, ct);

        return lines
            .Select(l =>
            {
                var own = teamQc[l.OrderLineId];
                var h = handed.GetValueOrDefault(l.OrderLineId);
                var remaining = Math.Max(0, Math.Min(own, qcAll.GetValueOrDefault(l.OrderLineId) - h));
                return new FgTeamHandoverableLineDto(l.OrderId, l.OrderCode, l.OrderLineId, l.ProductId, l.ProductCode, l.Color,
                    l.SizeCode, own, h, remaining);
            })
            .Where(l => l.RemainingQty > 0)
            .ToList();
    }

    /// <summary>Số QC đạt − đã bàn giao (phiếu chờ nhận tính theo số QA/QC giao, phiếu đã nhận tính theo số thực nhận) của từng dòng đơn.</summary>
    private async Task<IReadOnlyList<FgHandoverableLineDto>> HandoverableAsync(int orderId, int? productId, CancellationToken ct)
    {
        var lines = await _uow.Repository<OrderLine>().Query().AsNoTracking()
            .Where(l => l.OrderId == orderId && (productId == null || l.ProductId == productId))
            .OrderBy(l => l.ProductVariant.Product.ProductCode).ThenBy(l => l.ProductVariant.ProductColor.Color).ThenBy(l => l.ProductVariant.SizeCode)
            .Select(l => new { l.OrderLineId, l.ProductId, l.ProductVariant.Product.ProductCode, l.ProductVariant.ProductColor.Color, l.ProductVariant.SizeCode })
            .ToListAsync(ct);
        var ids = lines.Select(l => l.OrderLineId).ToList();
        var qc = await _output.GetQcFinishedByOrderLineAsync(ids, ct);
        var handed = await _uow.Repository<FgHandoverLine>().Query()
            .Where(l => ids.Contains(l.OrderLineId)
                        && (l.FgHandover.Status == HandoverStatuses.Pending || l.FgHandover.Status == HandoverStatuses.Confirmed))
            .GroupBy(l => l.OrderLineId).Select(g => new
            {
                g.Key,
                Qty = g.Sum(l => l.FgHandover.Status == HandoverStatuses.Confirmed ? l.ConfirmedQty ?? l.HandedQty : l.HandedQty),
            })
            .ToDictionaryAsync(x => x.Key, x => x.Qty, ct);

        return lines.Select(l =>
        {
            var q = qc.GetValueOrDefault(l.OrderLineId);
            var h = handed.GetValueOrDefault(l.OrderLineId);
            return new FgHandoverableLineDto(l.OrderLineId, l.ProductId, l.ProductCode, l.Color, l.SizeCode, q, h, Math.Max(0, q - h));
        }).ToList();
    }
}
