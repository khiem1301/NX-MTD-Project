using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// UC53 / UC54 / UC60: tổ trưởng may chia việc cho công nhân (database 26/10): mỗi lần giao là số lần làm một công đoạn
/// × màu × size (không còn đếm BTP giao kèm). Tổng số lần giao của một công đoạn không vượt số bộ BTP tổ đã nhận (50050);
/// số lần đã giao là trần sản lượng của công nhân ở đúng công đoạn đó (<c>vw_WorkerOutputCap</c>, 50052).
/// Service kiểm trước để báo lỗi rõ; trigger <c>trg_WorkAllocation_Check</c> là chốt chặn cuối.
/// </summary>
public sealed partial class WorkAllocationService : IWorkAllocationService
{
    private readonly IUnitOfWork _uow;
    private readonly INotificationService _notifier;
    private readonly IAuditLogService _audit;
    private readonly IAppLock _locks;
    private readonly IClock _clock;
    private readonly IPieceRateService _rates;

    public WorkAllocationService(IUnitOfWork uow, INotificationService notifier,
        IAuditLogService audit, IAppLock locks, IClock clock, IPieceRateService rates)
    {
        _uow = uow; _notifier = notifier; _audit = audit; _locks = locks; _clock = clock; _rates = rates;
    }

    private IQueryable<WorkAllocation> Allocations => _uow.Repository<WorkAllocation>().Query();

    public async Task<Result<PagedResult<WorkAllocationDto>>> GetPagedAsync(WorkAllocationQuery query, int? teamId,
        int? workerId, CancellationToken ct)
    {
        var keyword = query.Keyword?.Trim();
        var page = await Allocations.AsNoTracking()
                .Where(m => teamId == null || m.SewingTeamId == teamId)
                .Where(m => workerId == null || m.WorkerId == workerId)
                .Where(m => query.WorkerId == null || m.WorkerId == query.WorkerId)
                .Where(m => string.IsNullOrEmpty(query.Status) || m.Status == query.Status)
                .Where(m => string.IsNullOrEmpty(query.MovementType) || m.MovementType == query.MovementType)
                .Where(m => query.OrderId == null || m.OrderLine.OrderId == query.OrderId)
                .Where(m => string.IsNullOrEmpty(keyword) || m.Worker.FullName.Contains(keyword)
                            || m.Worker.EmployeeCode.Contains(keyword) || m.OrderLine.Order.OrderCode.Contains(keyword)
                            || m.Operation.OperationName.Contains(keyword))
                .OrderByDescending(m => m.WorkAllocationId)
            .ToPagedAsync(AllocationProjection, query, ct);
        return Result<PagedResult<WorkAllocationDto>>.Success(await WithRatesAsync(page, ct));
    }

    /// <summary>DEV-ALL-182: một dòng mỗi công nhân của tổ; phân trang theo công nhân, xếp theo mã công nhân.</summary>
    public async Task<Result<PagedResult<WorkerAllocationSummaryDto>>> GetWorkerSummariesAsync(WorkAllocationQuery query,
        int teamId, CancellationToken ct)
    {
        var keyword = query.Keyword?.Trim();
        var page = await Allocations.AsNoTracking()
            .Where(m => m.SewingTeamId == teamId)
            .Where(m => query.WorkerId == null || m.WorkerId == query.WorkerId)
            .Where(m => string.IsNullOrEmpty(query.Status) || m.Status == query.Status)
            .Where(m => string.IsNullOrEmpty(query.MovementType) || m.MovementType == query.MovementType)
            .Where(m => query.OrderId == null || m.OrderLine.OrderId == query.OrderId)
            .Where(m => string.IsNullOrEmpty(keyword) || m.Worker.FullName.Contains(keyword)
                        || m.Worker.EmployeeCode.Contains(keyword) || m.OrderLine.Order.OrderCode.Contains(keyword)
                        || m.Operation.OperationName.Contains(keyword))
            .GroupBy(m => new { m.WorkerId, m.Worker.EmployeeCode, m.Worker.FullName })
            .OrderBy(g => g.Key.EmployeeCode)
            .ToPagedAsync(g => new WorkerAllocationSummaryDto(
                g.Key.WorkerId, g.Key.EmployeeCode, g.Key.FullName, g.Count(),
                g.Where(m => m.Status != HandoverStatuses.Rejected && m.MovementType == PieceMovementTypes.Handover).Sum(m => m.Quantity),
                g.Where(m => m.Status != HandoverStatuses.Rejected && m.MovementType == PieceMovementTypes.Retrieval).Sum(m => m.Quantity),
                g.Count(m => m.Status == HandoverStatuses.Pending),
                g.Where(m => m.Status == HandoverStatuses.Pending && m.MovementType == PieceMovementTypes.Handover).Sum(m => m.Quantity),
                g.Where(m => m.Status == HandoverStatuses.Pending && m.MovementType == PieceMovementTypes.Retrieval).Sum(m => m.Quantity)), query, ct);
        return Result<PagedResult<WorkerAllocationSummaryDto>>.Success(page);
    }

    public async Task<Result<WorkAllocationBoardDto>> GetBoardAsync(int teamId, int? orderId, CancellationToken ct)
    {
        var operations = await (
            from v in _uow.Repository<VwOperationAllocationProgress>().Query().AsNoTracking()
            join l in _uow.Repository<OrderLine>().Query() on v.OrderLineId equals l.OrderLineId
            join o in _uow.Repository<Operation>().Query() on v.OperationId equals o.OperationId
            where v.SewingTeamId == teamId && (orderId == null || l.OrderId == orderId)
            orderby l.Order.OrderCode, l.ProductVariant.ProductColor.Color, l.ProductVariant.SizeCode, o.StationSequence
            select new OperationProgressDto(l.OrderLineId, l.Order.OrderCode, l.ProductVariant.Product.ProductCode,
                l.ProductVariant.ProductColor.Color, l.ProductVariant.SizeCode, o.OperationId, o.OperationCode, o.OperationName,
                o.OperationGroup == null ? null : o.OperationGroup.GroupName, v.RequiredQty ?? 0,
                v.AllocatedQty, v.PendingQty, v.UnallocatedQty ?? 0, v.OutputQty)).ToListAsync(ct);

        var rows = await Allocations.AsNoTracking()
            .Where(m => m.SewingTeamId == teamId && (orderId == null || m.OrderLine.OrderId == orderId))
            .GroupBy(m => new { m.WorkerId, m.Worker.EmployeeCode, m.Worker.FullName, m.OrderLineId, m.OperationId })
            .Select(g => new
            {
                g.Key.WorkerId,
                g.Key.EmployeeCode,
                g.Key.FullName,
                g.Key.OrderLineId,
                g.Key.OperationId,
                Held = g.Where(m => m.Status == HandoverStatuses.Confirmed)
                    .Sum(m => m.MovementType == PieceMovementTypes.Handover ? m.ConfirmedQty ?? 0 : -(m.ConfirmedQty ?? 0)),
                PendingRetrieval = g.Where(m => m.Status == HandoverStatuses.Pending && m.MovementType == PieceMovementTypes.Retrieval)
                    .Sum(m => m.Quantity),
            }).ToListAsync(ct);
        var outputs = await _uow.Repository<OutputRecord>().Query().AsNoTracking()
            .Where(r => r.SewingTeamId == teamId && (orderId == null || r.OrderLine.OrderId == orderId))
            .GroupBy(r => new { r.WorkerId, r.OrderLineId, r.OperationId })
            .Select(g => new { g.Key.WorkerId, g.Key.OrderLineId, g.Key.OperationId, Qty = g.Sum(r => r.Quantity) })
            .ToDictionaryAsync(x => (x.WorkerId, x.OrderLineId, x.OperationId), x => x.Qty, ct);
        var workers = rows.Where(r => r.Held > 0 || r.PendingRetrieval > 0)
            .OrderBy(r => r.FullName).ThenBy(r => r.OrderLineId).ThenBy(r => r.OperationId)
            .Select(r =>
            {
                var output = outputs.GetValueOrDefault((r.WorkerId, r.OrderLineId, r.OperationId));
                return new WorkerAllocationLineDto(r.WorkerId, r.EmployeeCode, r.FullName, r.OrderLineId, r.OperationId, r.Held,
                    r.PendingRetrieval, output, Math.Max(0, r.Held - r.PendingRetrieval - output));
            }).ToList();
        return Result<WorkAllocationBoardDto>.Success(new WorkAllocationBoardDto(operations, workers));
    }

    public async Task<Result<WorkAllocationDto>> CreateAsync(CreateWorkAllocationDto dto, int teamId, CancellationToken ct)
    {
        var created = await _uow.InTransactionAsync(() => CreateInTransactionAsync(dto, teamId, ct));
        return created.IsSuccess ? await GetOneAsync(created.Data, ct) : WarehouseFailures.From<WorkAllocationDto>(created);
    }

    private sealed record AllocationRefs(Result<int>? Failure, OrderLine? Line = null, Operation? Operation = null);

    private async Task<Result<int>> CreateInTransactionAsync(CreateWorkAllocationDto dto, int teamId, CancellationToken ct)
    {
        var refs = await ValidateReferencesAsync(dto, teamId, ct);
        if (refs.Failure is not null) return refs.Failure;
        var (line, operation) = (refs.Line!, refs.Operation!);

        await _locks.AcquireAsync($"work-allocation:{teamId}:{dto.OrderLineId}", ct);
        var excess = await CheckQuantityAsync(dto, teamId, ct);
        if (excess is not null) return excess;

        var allocation = new WorkAllocation
        {
            MovementType = dto.MovementType,
            SewingTeamId = teamId,
            WorkerId = dto.WorkerId,
            OrderLineId = dto.OrderLineId,
            OperationId = dto.OperationId,
            Quantity = dto.Quantity,
            RetrievalReason = dto.MovementType == PieceMovementTypes.Retrieval ? dto.RetrievalReason : null,
            WorkDate = _clock.Today,   // ngày làm việc theo đồng hồ hệ thống, không dựa vào mặc định của DB
            ConfirmMode = ConfirmModes.Worker,
            Status = HandoverStatuses.Pending,
            CreatedAt = _clock.Now,
        };
        await _uow.Repository<WorkAllocation>().AddAsync(allocation);
        var verb = dto.MovementType == PieceMovementTypes.Handover ? "giao" : "thu hồi";
        _notifier.NotifyEmployees(new[] { dto.WorkerId }, new NotificationMessage(NotificationSources.Production,
            dto.MovementType == PieceMovementTypes.Handover ? "Bạn được giao việc" : "Việc được thu hồi từ bạn",
            $"Tổ trưởng ghi {verb} {dto.Quantity} lần \"{operation.OperationName}\" ({line.ProductVariant.ProductColor.Color} - {line.ProductVariant.SizeCode})"
            + ", vui lòng kiểm tra và xác nhận.",
            null));
        await _uow.SaveChangesAsync();
        return Result<int>.Success(allocation.WorkAllocationId, WarehouseMessages.PieceMovementCreated);
    }

    /// <summary>Kiểm tra tổ may, công nhân (đúng tổ, còn làm), dòng đơn (chưa đóng) và công đoạn thuộc mã hàng của dòng đơn.</summary>
    private async Task<AllocationRefs> ValidateReferencesAsync(CreateWorkAllocationDto dto, int teamId, CancellationToken ct)
    {
        var team = await _uow.Repository<Team>().Query().AsNoTracking().FirstOrDefaultAsync(t => t.TeamId == teamId, ct);
        if (team is null || team.TeamType != TeamTypes.Sewing) return new AllocationRefs(WarehouseFailures.TeamMismatch<int>());

        var worker = await _uow.Repository<Employee>().Query().AsNoTracking()
            .FirstOrDefaultAsync(e => e.EmployeeId == dto.WorkerId, ct);
        // QA/QC thuộc tổ may nhưng không được giao / thu hồi việc công đoạn (DEV-ALL-184).
        if (worker is null || worker.TeamId != teamId || worker.Status != RecordStatus.Active || worker.Role?.RoleCode == RoleCodes.QaQc)
            return new AllocationRefs(Result<int>.Failure(ErrorCodes.WarehouseTeamMismatch, WarehouseMessages.WorkerNotInTeam,
                ResultKind.Forbidden));

        var line = await _uow.Repository<OrderLine>().Query().AsNoTracking().Include(l => l.Order).Include(l => l.ProductVariant).ThenInclude(v => v.ProductColor)
            .FirstOrDefaultAsync(l => l.OrderLineId == dto.OrderLineId, ct);
        if (line is null) return new AllocationRefs(WarehouseFailures.NotFound<int>());
        if (OrderStatuses.Closed.Contains(line.Order.Status))
            return new AllocationRefs(Result<int>.Failure(ErrorCodes.WarehouseOrderClosed, WarehouseMessages.OrderClosed));

        // THROW 50044: công đoạn phải thuộc mã hàng của dòng đơn; chỉ chia việc công đoạn may đang dùng (như vw_OperationAllocationProgress).
        var operation = await _uow.Repository<Operation>().Query().AsNoTracking()
            .FirstOrDefaultAsync(o => o.OperationId == dto.OperationId && o.ProductId == line.ProductId, ct);
        if (operation is null)
            return new AllocationRefs(Result<int>.Failure(ErrorCodes.WarehouseInvalidReference, WarehouseMessages.OperationNotOfProduct));
        if (dto.MovementType == PieceMovementTypes.Handover
            && (operation.Status != RecordStatus.Active || operation.TeamType != TeamTypes.Sewing))
            return new AllocationRefs(Result<int>.Failure(ErrorCodes.WarehouseInvalidReference, WarehouseMessages.OperationNotAllocatable));
        if (dto.MovementType == PieceMovementTypes.Handover)
        {
            var noRate = await AllocationRateCheck.FindMissingAsync(_uow, [operation.OperationId], _clock.Today, ct);
            if (noRate is not null) return new AllocationRefs(Result<int>.Failure(ErrorCodes.PieceRateNotApproved, noRate));
        }
        return new AllocationRefs(null, line, operation);
    }

    /// <summary>Giao: tổ đã nhận bán thành phẩm và không giao quá phần còn lại; thu hồi: không thu quá phần công nhân đang giữ.</summary>
    private async Task<Result<int>?> CheckQuantityAsync(CreateWorkAllocationDto dto, int teamId, CancellationToken ct)
    {
        if (dto.MovementType != PieceMovementTypes.Handover)
        {
            var retrievable = await WorkerRetrievableAsync(dto.WorkerId, dto.OrderLineId, dto.OperationId, ct);
            return dto.Quantity > retrievable
                ? Result<int>.Failure(ErrorCodes.PieceRetrievalExceedsHolding,
                    $"{WarehouseMessages.PieceRetrievalExceedsHolding}: còn {retrievable}, yêu cầu {dto.Quantity}.")
                : null;
        }

        var received = await TeamReceivedAsync(teamId, dto.OrderLineId, ct);
        if (received == 0)
            return Result<int>.Failure(ErrorCodes.AllocationExceedsRequired, WarehouseMessages.AllocationNoPiecesReceived);
        var unallocated = await UnallocatedAsync(teamId, dto.OrderLineId, dto.OperationId, ct);
        return dto.Quantity > unallocated
            ? Result<int>.Failure(ErrorCodes.AllocationExceedsRequired,
                $"{WarehouseMessages.AllocationExceedsRequired}: tổ đã nhận {received} bộ, còn giao được {unallocated}, yêu cầu {dto.Quantity}.")
            : null;
    }

    public Task<Result> ConfirmByWorkerAsync(int allocationId, int workerId, CancellationToken ct) =>
        DecideAsync(allocationId, ct, m => m.WorkerId == workerId, m => ApplyConfirmAsync(m, ConfirmModes.Worker, null, ct),
            notifyLeaders: true);

    public Task<Result> ConfirmOnBehalfAsync(int allocationId, ConfirmOnBehalfDto dto, int teamId, CancellationToken ct) =>
        DecideAsync(allocationId, ct, m => m.SewingTeamId == teamId, m => ApplyConfirmAsync(m, ConfirmModes.OnBehalf,
            dto.OnBehalfReason.Trim(), ct), notifyLeaders: false);

    public Task<Result> RejectByWorkerAsync(int allocationId, ReasonDto dto, int workerId, CancellationToken ct) =>
        DecideAsync(allocationId, ct, m => m.WorkerId == workerId, m =>
        {
            m.Status = HandoverStatuses.Rejected;
            m.RejectReason = dto.Reason.Trim();
            m.ConfirmedAt = _clock.Now;
            return Task.FromResult(Result.Success(WarehouseMessages.PieceMovementRejected));
        }, notifyLeaders: true);

    // ---------- Nội bộ ----------

    private Task<Result> DecideAsync(int allocationId, CancellationToken ct, Func<WorkAllocation, bool> allowed,
        Func<WorkAllocation, Task<Result>> apply, bool notifyLeaders) =>
        _uow.InTransactionAsync(async () =>
        {
            var (allocation, failure) = await LoadPendingAsync(allocationId, allowed, ct);
            if (allocation is null) return failure!;
            var result = await apply(allocation);
            if (!result.IsSuccess) return result;

            AuditDecision(allocation);
            if (notifyLeaders)
            {
                var leaders = await LeaderIdsAsync(allocation.SewingTeamId, ct);
                _notifier.NotifyEmployees(leaders, new NotificationMessage(NotificationSources.Production,
                    allocation.Status == HandoverStatuses.Confirmed ? "Công nhân đã xác nhận việc được giao" : "Công nhân từ chối phiếu giao việc",
                    $"{allocation.Operation.OperationName} ({allocation.OrderLine.ProductVariant.ProductColor.Color} - {allocation.OrderLine.ProductVariant.SizeCode}): {(allocation.Status == HandoverStatuses.Confirmed ? "đã xác nhận" : "bị từ chối")}.",
                    null));
            }
            await _uow.SaveChangesAsync();
            return result;
        });

    /// <summary>Tải phiếu đang chờ của đúng người được quyết định và khóa theo tổ × dòng đơn.</summary>
    private async Task<(WorkAllocation? Allocation, Result? Failure)> LoadPendingAsync(int allocationId,
        Func<WorkAllocation, bool> allowed, CancellationToken ct)
    {
        var allocation = await Allocations.Include(m => m.OrderLine).ThenInclude(l => l.ProductVariant).ThenInclude(v => v.ProductColor)
            .Include(m => m.Operation).FirstOrDefaultAsync(m => m.WorkAllocationId == allocationId, ct);
        if (allocation is null || !allowed(allocation)) return (null, WarehouseFailures.NotFound());
        if (allocation.Status != HandoverStatuses.Pending) return (null, WarehouseFailures.InvalidStatus());

        await _locks.AcquireAsync($"work-allocation:{allocation.SewingTeamId}:{allocation.OrderLineId}", ct);
        // Đọc lại sau khi có khóa: công nhân và tổ trưởng cùng bấm thì người đến sau thấy phiếu đã được quyết định.
        var status = await Allocations.Where(m => m.WorkAllocationId == allocationId).Select(m => m.Status).FirstAsync(ct);
        return status == HandoverStatuses.Pending ? (allocation, null) : (null, WarehouseFailures.InvalidStatus());
    }

    /// <summary>Phiếu chỉ được quyết định khi đang chờ, nên trạng thái trước luôn là PENDING.</summary>
    private void AuditDecision(WorkAllocation allocation) =>
        _audit.Add(new AuditEntry(nameof(WorkAllocation), allocation.WorkAllocationId, AuditActions.Update,
            new { Status = HandoverStatuses.Pending },
            new { allocation.Status, allocation.ConfirmedQty, allocation.ConfirmMode },
            allocation.OnBehalfReason ?? allocation.RejectReason));

    private Task<List<int>> LeaderIdsAsync(int teamId, CancellationToken ct) =>
        _uow.Repository<Employee>().Query().AsNoTracking()
            .Where(e => e.TeamId == teamId && e.Status == RecordStatus.Active
                        && (e.Role.RoleCode == RoleCodes.TeamLeader || e.Role.RoleCode == RoleCodes.TeamDeputy))
            .Select(e => e.EmployeeId).ToListAsync(ct);

    /// <summary>
    /// Xác nhận số tổ trưởng giao là đúng (DEV-ALL-198): số xác nhận luôn bằng số trên phiếu, không có lệch số. Không đúng thì công
    /// nhân từ chối kèm lý do.
    /// </summary>
    private async Task<Result> ApplyConfirmAsync(WorkAllocation m, string mode, string? onBehalfReason, CancellationToken ct)
    {
        // Thu hồi: kiểm lại đến lúc này vì công nhân có thể đã báo thêm sản lượng (50050 / 50052).
        if (m.MovementType == PieceMovementTypes.Retrieval)
        {
            var retrievable = await WorkerRetrievableAsync(m.WorkerId, m.OrderLineId, m.OperationId, ct, excludeId: m.WorkAllocationId);
            if (m.Quantity > retrievable)
                return Result.Failure(ErrorCodes.PieceRetrievalExceedsHolding, WarehouseMessages.PieceRetrievalExceedsHolding);
        }

        m.ConfirmedQty = m.Quantity;
        m.DiscrepancyReason = null;
        m.ConfirmMode = mode;
        m.OnBehalfReason = onBehalfReason;
        m.Status = HandoverStatuses.Confirmed;
        m.ConfirmedAt = _clock.Now;
        return Result.Success(WarehouseMessages.PieceMovementConfirmed);
    }

    /// <summary>Số lần còn giao được của công đoạn = cần làm − đã giao − đang chờ xác nhận (vw_OperationAllocationProgress).</summary>
    private async Task<int> UnallocatedAsync(int teamId, int orderLineId, int operationId, CancellationToken ct)
    {
        var row = await _uow.Repository<VwOperationAllocationProgress>().Query().AsNoTracking()
            .Where(v => v.SewingTeamId == teamId && v.OrderLineId == orderLineId && v.OperationId == operationId)
            .Select(v => new { v.UnallocatedQty }).FirstOrDefaultAsync(ct);
        return Math.Max(0, row?.UnallocatedQty ?? 0);
    }

    /// <summary>Số bộ BTP tổ đã nhận của dòng đơn (trần giao việc của trigger 50050).</summary>
    private async Task<int> TeamReceivedAsync(int teamId, int orderLineId, CancellationToken ct) =>
        (int)await _uow.Repository<MaterialIssueLine>().Query().AsNoTracking().ReceivedSets(teamId, orderLineId)
            .SumAsync(l => l.ConfirmedQty ?? 0, ct);

    /// <summary>Số lần công nhân đang giữ ở công đoạn (đã nhận − đã thu hồi) − chờ thu hồi − đã báo sản lượng.</summary>
    private async Task<int> WorkerRetrievableAsync(int workerId, int orderLineId, int operationId, CancellationToken ct,
        int? excludeId = null)
    {
        var rows = await Allocations.Where(m => m.WorkerId == workerId && m.OrderLineId == orderLineId && m.OperationId == operationId)
            .ToListAsync(ct);
        var held = rows.Where(m => m.Status == HandoverStatuses.Confirmed)
            .Sum(m => m.MovementType == PieceMovementTypes.Handover ? m.ConfirmedQty ?? 0 : -(m.ConfirmedQty ?? 0));
        var pending = rows.Where(m => m.Status == HandoverStatuses.Pending && m.MovementType == PieceMovementTypes.Retrieval
                                      && m.WorkAllocationId != excludeId).Sum(m => m.Quantity);
        var output = await _uow.Repository<OutputRecord>().Query()
            .Where(r => r.WorkerId == workerId && r.OrderLineId == orderLineId && r.OperationId == operationId)
            .SumAsync(r => (int?)r.Quantity, ct) ?? 0;
        return Math.Max(0, held - pending - output);
    }

    private async Task<Result<WorkAllocationDto>> GetOneAsync(int id, CancellationToken ct)
    {
        var dto = await Project(Allocations.AsNoTracking().Where(m => m.WorkAllocationId == id)).FirstOrDefaultAsync(ct);
        if (dto is null) return WarehouseFailures.NotFound<WorkAllocationDto>();
        var rates = await _rates.FindEffectiveManyAsync(new[] { dto.OperationId }, dto.WorkDate, ct);
        rates.TryGetValue(dto.OperationId, out var rate);
        return Result<WorkAllocationDto>.Success(dto with { UnitRate = rate?.Rate, RateApproved = rate is not null });
    }

    private async Task<PagedResult<WorkAllocationDto>> WithRatesAsync(PagedResult<WorkAllocationDto> page, CancellationToken ct)
    {
        if (page.Items.Count == 0) return page;
        var rateByKey = new Dictionary<(DateOnly Date, int OperationId), EffectivePieceRate>();
        foreach (var group in page.Items.GroupBy(i => i.WorkDate))
        {
            var rates = await _rates.FindEffectiveManyAsync(group.Select(i => i.OperationId).Distinct().ToList(), group.Key, ct);
            foreach (var (operationId, rate) in rates) rateByKey[(group.Key, operationId)] = rate;
        }
        var items = page.Items.Select(m =>
        {
            rateByKey.TryGetValue((m.WorkDate, m.OperationId), out var rate);
            return m with { UnitRate = rate?.Rate, RateApproved = rate is not null };
        }).ToList();
        return new PagedResult<WorkAllocationDto>(items, page.Page, page.PageSize, page.TotalItems);
    }

    private static readonly System.Linq.Expressions.Expression<Func<WorkAllocation, WorkAllocationDto>> AllocationProjection = m => new WorkAllocationDto(m.WorkAllocationId, m.WorkDate, m.MovementType, m.SewingTeamId,
            m.SewingTeam.TeamCode, m.WorkerId, m.Worker.EmployeeCode, m.Worker.FullName, m.OrderLineId,
            m.OrderLine.Order.OrderCode, m.OrderLine.ProductVariant.Product.ProductCode, m.OrderLine.ProductVariant.ProductColor.Color,
            m.OrderLine.ProductVariant.SizeCode, m.OperationId, m.Operation.OperationCode, m.Operation.OperationName,
            m.Quantity, m.ConfirmedQty,
            m.DiscrepancyReason, m.RetrievalReason, m.RetrievalNote, m.ConfirmMode, m.OnBehalfReason, m.Status, m.RejectReason,
            m.CreatedAt, m.ConfirmedAt, null, false);

    private static IQueryable<WorkAllocationDto> Project(IQueryable<WorkAllocation> q) => q.Select(AllocationProjection);
}
