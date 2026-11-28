using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// Quy tắc dùng chung của luồng may + QC (KI-01…KI-11): tổ của người đăng nhập, hạn sửa (GBR-09), giờ hết ca,
/// khóa tháng (GBR-10), và quyền sửa sau hạn của Quản đốc (UC22, MSG20).
/// </summary>
public sealed class ProductionGuard
{
    private static readonly TimeOnly DefaultLunchStart = new(11, 30);
    private static readonly TimeOnly DefaultWorkEnd = new(16, 30);

    private readonly IUnitOfWork _uow;
    private readonly ICurrentUser _user;
    private readonly IClock _clock;
    private readonly ISystemSettingReader _settings;

    public ProductionGuard(IUnitOfWork uow, ICurrentUser user, IClock clock, ISystemSettingReader settings)
    {
        _uow = uow; _user = user; _clock = clock; _settings = settings;
    }

    /// <summary>Quản đốc, hoặc Admin (có toàn bộ chức năng của Quản đốc).</summary>
    public bool IsManager => _user.Role is Roles.Manager or Roles.Admin;

    /// <summary>Tổ may người đăng nhập thao tác. Quản đốc sửa hộ phải chọn tổ; tổ trưởng / tổ phó dùng tổ của mình
    /// và phải là tổ may.</summary>
    public Result<int> ResolveSewingTeam(int? requestedTeamId)
    {
        if (IsManager)
            return requestedTeamId is > 0
                ? Result<int>.Success(requestedTeamId.Value)
                : Result<int>.Failure(ErrorCodes.OutputInvalid, Messages.OutputTeamRequired, ResultKind.Validation);

        if (_user.TeamId is { } teamId && _user.TeamTypeCode == TeamTypes.Sewing)
            return Result<int>.Success(teamId);

        return Result<int>.Failure(ErrorCodes.ProductionForbidden, Messages.ProductionSewingTeamOnly, ResultKind.Forbidden);
    }

    /// <summary>Tổ may của đợt QC / bàn giao thành phẩm: QA/QC thuộc một tổ may nên dùng tổ của mình (không chọn tổ); Quản đốc phải chọn tổ.</summary>
    public Result<int> ResolveQcTeam(int? requestedTeamId)
    {
        if (IsManager) return ResolveSewingTeam(requestedTeamId);
        return _user.TeamId is { } teamId && _user.TeamTypeCode == TeamTypes.Sewing
            ? Result<int>.Success(teamId)
            : Result<int>.Failure(ErrorCodes.ProductionForbidden, Messages.QcSewingTeamRequired, ResultKind.Forbidden);
    }

    /// <summary>Thông báo lỗi nếu ngày làm việc nằm trước ngày nhận đơn (ngoài thời gian gia công); null nếu hợp lệ. Ngày tương lai kiểm riêng.</summary>
    public static string? BeforeOrderStart(DateOnly workDate, DateOnly orderReceivedDate) =>
        workDate < orderReceivedDate
            ? string.Format(Messages.WorkDateBeforeOrderStart, workDate.ToString("dd/MM/yyyy"), orderReceivedDate.ToString("dd/MM/yyyy"))
            : null;

    /// <summary>Hết ngày làm việc kế tiếp sau <paramref name="workDate"/>, bỏ qua Chủ nhật — cùng công thức
    /// <c>fn_NextWorkingDayEnd</c> trong DB.</summary>
    public static DateTime NextWorkingDayEnd(DateOnly workDate)
    {
        var next = workDate.AddDays(1);
        if (next.DayOfWeek == DayOfWeek.Sunday) next = next.AddDays(1);
        return next.ToDateTime(TimeOnly.MinValue).AddDays(1).AddSeconds(-1);
    }

    /// <summary>Hạn sửa của QA/QC: hết ca. Sáng đến đầu nghỉ trưa, chiều đến hết giờ làm (cả hai lấy từ
    /// SystemSetting), tăng ca đến hết ngày làm việc đó.</summary>
    public async Task<DateTime> ShiftEndAsync(DateOnly workDate, string shiftCode, CancellationToken ct)
    {
        var time = shiftCode switch
        {
            ShiftCodes.Morning => await _settings.GetTimeAsync(SettingKeys.LunchStartTime, DefaultLunchStart, ct),
            ShiftCodes.Afternoon => await _settings.GetTimeAsync(SettingKeys.WorkEndTime, DefaultWorkEnd, ct),
            _ => (TimeOnly?)null,
        };
        return time is { } t
            ? workDate.ToDateTime(t)
            : workDate.ToDateTime(TimeOnly.MinValue).AddDays(1).AddSeconds(-1);
    }

    /// <summary>Còn trong hạn thì ai có quyền cũng sửa được. Quá hạn: chỉ Quản đốc và bắt buộc lý do (UC22, MSG20).
    /// Trả null khi được phép; lý do nhập được dùng cho AuditLog.</summary>
    public Result? CheckEditWindow(DateTime editDeadline, string? reason)
    {
        if (_clock.Now <= editDeadline) return null;
        if (!IsManager)
            return Result.Failure(ErrorCodes.ProductionEditDeadlinePassed, Messages.ProductionEditDeadlinePassed,
                ResultKind.Forbidden);
        return string.IsNullOrWhiteSpace(reason)
            ? Result.Failure(ErrorCodes.CommonValidation, Messages.ReasonRequired, ResultKind.Validation)
            : null;
    }

    /// <summary>Hàng đang có trên chuyền = BTP tổ đã nhận − Σ QC đạt (trừ đợt <paramref name="exceptBatchId"/>) − Σ Scrap chưa hủy.</summary>
    public async Task<OnLineQtyDto> ComputeOnLineAsync(int teamId, int orderLineId, int? exceptBatchId, CancellationToken ct)
    {
        var received = (int)await _uow.Repository<MaterialIssueLine>().Query().AsNoTracking().ReceivedSets(teamId, orderLineId)
            .SumAsync(l => l.ConfirmedQty ?? 0, ct);
        var finished = await _uow.Repository<QcBatch>().Query().AsNoTracking()
            .Where(b => b.SewingTeamId == teamId && b.OrderLineId == orderLineId
                        && (exceptBatchId == null || b.QcBatchId != exceptBatchId))
            .SumAsync(b => (int?)b.FinishedQty, ct) ?? 0;
        var scrap = await _uow.Repository<DefectRecord>().Query().AsNoTracking()
            .Where(d => d.SewingTeamId == teamId && d.OrderLineId == orderLineId && DefectTypes.LostFromLine.Contains(d.DefectType)
                        && d.Status != DefectStatuses.Cancelled)
            .SumAsync(d => (int?)d.Quantity, ct) ?? 0;
        return new OnLineQtyDto(teamId, orderLineId, received, finished, scrap, Math.Max(0, received - finished - scrap));
    }

    /// <summary>
    /// Sản phẩm hoàn thiện tổ đang giữ ở dòng đơn sau khi QA/QC kiểm = số QC của tổ (đã trừ các lần QA/QC làm mất) nhưng không quá số QC
    /// của mọi tổ trừ phần đã bàn giao cho kho thành phẩm (cùng cách tính với "còn bàn giao được"). <paramref name="exceptDefectId"/>
    /// bỏ dòng QC âm của chính phiếu đang sửa (DEV-ALL-212).
    /// </summary>
    public async Task<int> ComputeTeamFinishedHoldingAsync(int teamId, int orderLineId, int? exceptDefectId, CancellationToken ct)
    {
        var batches = _uow.Repository<QcBatch>().Query().AsNoTracking()
            .Where(b => b.OrderLineId == orderLineId && (exceptDefectId == null || b.DefectRecordId != exceptDefectId));
        var own = await batches.Where(b => b.SewingTeamId == teamId).SumAsync(b => (int?)b.FinishedQty, ct) ?? 0;
        var all = await batches.SumAsync(b => (int?)b.FinishedQty, ct) ?? 0;
        var handed = await _uow.Repository<FgHandoverLine>().Query().AsNoTracking()
            .Where(l => l.OrderLineId == orderLineId
                        && (l.FgHandover.Status == HandoverStatuses.Pending || l.FgHandover.Status == HandoverStatuses.Confirmed))
            .SumAsync(l => (int?)(l.FgHandover.Status == HandoverStatuses.Confirmed ? l.ConfirmedQty ?? l.HandedQty : l.HandedQty), ct) ?? 0;
        return Math.Max(0, Math.Min(own, all - handed));
    }

    /// <summary>true nếu ngày thuộc tháng đã khóa (chặn bằng pre-check để trả lỗi sạch, ngoài trigger DB).</summary>
    public Task<bool> IsPeriodLockedAsync(DateOnly workDate, CancellationToken ct) =>
        _uow.Repository<AccountingPeriod>().Query().AsNoTracking()
            .AnyAsync(p => p.Status == RecordStatus.Locked && p.StartDate <= workDate && workDate <= p.EndDate, ct);

    public Result PeriodLockedFailure(DateOnly workDate) => Result.Failure(ErrorCodes.ProductionPeriodLocked,
        string.Format(Messages.ProductionPeriodLocked, workDate.ToString("yyyy-MM")));
}
