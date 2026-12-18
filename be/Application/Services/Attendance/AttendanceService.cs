using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// UC61 (đồng bộ Ronald Jack Pro) và UC28 (map mã chấm công, bảng công ngày).
/// Bỏ trùng, bỏ tháng khóa và tính lại bảng công do thủ tục usp_Attendance_IngestBatch lo;
/// service lo kiểm tra đầu vào, phạm vi xem theo vai trò và dựng kết quả trả về.
/// </summary>
public sealed class AttendanceService : IAttendanceService
{
    /// <summary>Số phiên đồng bộ hiện trên màn hình theo dõi.</summary>
    private const int RecentSessionTake = 20;

    private const string AttendanceLink = "/attendance";

    private readonly IAttendanceRepository _attendance;
    private readonly IMealRegistrationSeeder _mealSeeder;
    private readonly ISystemSettingReader _settings;
    private readonly IUnitOfWork _uow;
    private readonly INotificationService _notifier;
    private readonly IClock _clock;
    private readonly IExcelAttendanceParser _excelParser;
    private readonly ILogger<AttendanceService> _logger;

    public AttendanceService(IAttendanceRepository attendance, IMealRegistrationSeeder mealSeeder,
        ISystemSettingReader settings, IUnitOfWork uow, INotificationService notifier, IClock clock,
        IExcelAttendanceParser excelParser, ILogger<AttendanceService> logger)
    {
        _attendance = attendance;
        _mealSeeder = mealSeeder;
        _settings = settings;
        _uow = uow;
        _notifier = notifier;
        _clock = clock;
        _excelParser = excelParser;
        _logger = logger;
    }

    public async Task<Result<IngestResultDto>> IngestAsync(IngestPunchesDto dto, string source, CancellationToken ct)
    {
        if (dto.Punches.Count == 0)
            return Result<IngestResultDto>.Failure(ErrorCodes.AttendanceEmptyBatch, Messages.AttendanceEmptyBatch);

        var result = await _attendance.IngestBatchAsync(dto.Punches, source, dto.FileName, ct);

        if (result.Inserted > 0)
        {
            var dates = dto.Punches.Select(p => DateOnly.FromDateTime(p.PunchTime)).Distinct();
            await _mealSeeder.SeedForDatesAsync(dates, ct);
        }

        _logger.LogInformation(
            "Attendance ingest {Source}: session {SessionId}, received {Received}, inserted {Inserted}, " +
            "duplicates {Duplicates}, locked {Locked}, unmapped {Unmapped}",
            source, result.SyncSessionId, result.Received, result.Inserted, result.Duplicates,
            result.SkippedLockedMonth, result.Unmapped);

        return Result<IngestResultDto>.Success(result, BuildIngestMessage(result));
    }

    public async Task<Result<SyncCursorDto>> GetCursorAsync(CancellationToken ct)
    {
        var lastId = await _attendance.GetLastSourceRecordIdAsync(ct);
        var lastAt = await _attendance.GetLastSucceededAtAsync(ct);
        var interval = await _settings.GetIntAsync(SettingKeys.AttendanceSyncMinutes, 10, ct);
        var syncEmployees = await _settings.GetAsync(SettingKeys.RjEmployeeSyncRequested, ct) == "1";

        return Result<SyncCursorDto>.Success(new SyncCursorDto(lastId, lastAt, interval, syncEmployees));
    }

    public async Task<Result> RecordAgentHeartbeatAsync(CancellationToken ct)
    {
        await _attendance.RecordAgentHeartbeatAsync(_clock.Now, ct);
        return Result.Success();
    }

    public async Task<Result<SyncHealthDto>> GetHealthAsync(CancellationToken ct)
    {
        var lastAt = await _attendance.GetLastSucceededAtAsync(ct);
        var threshold = await _settings.GetIntAsync(SettingKeys.AttendanceAlertMinutes, 30, ct);
        var unmapped = await _attendance.CountUnmappedCodesAsync(ct);

        var minutes = lastAt is null ? (int?)null : (int)Math.Floor((_clock.Now - lastAt.Value).TotalMinutes);
        var overdue = minutes is null || minutes > threshold;

        return Result<SyncHealthDto>.Success(
            new SyncHealthDto(lastAt, minutes, threshold, overdue, unmapped),
            overdue ? Messages.AttendanceSyncOverdue : null);
    }

    public async Task AlertSyncOverdueAsync(CancellationToken ct)
    {
        var health = await GetHealthAsync(ct);
        if (health.Data?.IsOverdue != true) return;

        // Một đợt quá hạn chỉ báo một lần; sau khi đồng bộ lại thành công (LastSucceededAt đổi) mới báo lần sau.
        var since = health.Data.LastSucceededAt ?? DateTime.MinValue;
        var alreadySent = await _uow.Repository<Notification>().Query().AsNoTracking()
            .AnyAsync(n => n.RefTable == NotificationRefs.AttendanceSyncOverdue && n.CreatedAt > since, ct);
        if (alreadySent) return;

        var lastText = health.Data.LastSucceededAt is { } at
            ? at.ToString("dd/MM/yyyy HH:mm")
            : "chưa từng đồng bộ";
        await _notifier.NotifyRoleAsync(RoleCodes.Admin, new NotificationMessage(
            NotificationSources.System,
            Messages.NotifyAttendanceSyncOverdueTitle,
            string.Format(Messages.NotifyAttendanceSyncOverdueBody, health.Data.AlertThresholdMinutes, lastText),
            AttendanceLink,
            NotificationRefs.AttendanceSyncOverdue), ct);
        await _uow.SaveChangesAsync();

        _logger.LogWarning(
            "Attendance sync overdue. Đã báo Admin: chưa đồng bộ được chấm công hơn {Threshold} phút (lần cuối: {LastSucceededAt})",
            health.Data.AlertThresholdMinutes, health.Data.LastSucceededAt);
    }

    public async Task<Result<IReadOnlyList<SyncSessionDto>>> GetSessionsAsync(int take, string? status, CancellationToken ct)
    {
        var code = string.IsNullOrWhiteSpace(status) ? null : CodeText.ToCode(status);
        if (code is not null && !SyncStatus.All.Contains(code))
            return Result<IReadOnlyList<SyncSessionDto>>.Failure(
                ErrorCodes.CommonValidation, Messages.AttendanceSyncStatusInvalid, ResultKind.Validation);

        var limit = take is < 1 or > Paging.MaxPageSize ? RecentSessionTake : take;
        var sessions = await _attendance.GetRecentSessionsAsync(limit, code, ct);
        return Result<IReadOnlyList<SyncSessionDto>>.Success(sessions);
    }

    public async Task<Result<IReadOnlyList<UnmappedCodeDto>>> GetUnmappedCodesAsync(CancellationToken ct)
    {
        var codes = await _attendance.GetUnmappedCodesAsync(ct);
        return Result<IReadOnlyList<UnmappedCodeDto>>.Success(codes);
    }

    public async Task<Result> MapCodeAsync(MapAttendanceCodeDto dto, int changedBy, CancellationToken ct)
    {
        var employee = await _attendance.GetEmployeeAsync(dto.EmployeeId, ct);
        if (employee is null)
            return Result.Failure(ErrorCodes.AttendanceEmployeeNotFound, Messages.AttendanceEmployeeNotFound,
                ResultKind.NotFound);

        if (employee.AttendanceCode is { } existing && existing != dto.AttendanceCode)
            return Result.Failure(ErrorCodes.AttendanceEmployeeHasCode, Messages.AttendanceEmployeeHasCode);

        var holder = await _attendance.GetEmployeeByAttendanceCodeAsync(dto.AttendanceCode, ct);
        if (holder is not null && holder.EmployeeId != dto.EmployeeId)
            return Result.Failure(ErrorCodes.AttendanceCodeAlreadyMapped, Messages.AttendanceCodeAlreadyMapped);

        var known = await _attendance.HasPunchesForCodeAsync(dto.AttendanceCode, ct)
                    || await _attendance.HasRjEmployeeAsync(dto.AttendanceCode, ct);
        if (!known)
            return Result.Failure(ErrorCodes.AttendanceCodeNotFound, Messages.AttendanceCodeNotFound,
                ResultKind.NotFound);

        await _attendance.MapCodeAsync(dto.AttendanceCode, dto.EmployeeId, changedBy, ct);

        _logger.LogInformation("Mapped attendance code {Code} to employee {EmployeeId} by {ChangedBy}",
            dto.AttendanceCode, dto.EmployeeId, changedBy);

        return Result.Success(Messages.Saved);
    }

    public async Task<Result> SyncRjEmployeesAsync(SyncRjEmployeesDto dto, CancellationToken ct)
    {
        await _attendance.ReplaceRjEmployeesAsync(dto.Employees, _clock.Now, ct);
        await _settings.SetAsync(SettingKeys.RjEmployeeSyncRequested, "0",
            "Yêu cầu đồng bộ NV từ RJ (1 = chờ agent)", ct);
        _logger.LogInformation("RJ employee snapshot: {Count} dòng", dto.Employees.Count);
        return Result.Success(Messages.Saved);
    }

    public async Task<Result> RequestRjEmployeeSyncAsync(CancellationToken ct)
    {
        await _settings.SetAsync(SettingKeys.RjEmployeeSyncRequested, "1",
            "Yêu cầu đồng bộ NV từ RJ (1 = chờ agent)", ct);
        _logger.LogInformation("Đã ghi yêu cầu đồng bộ nhân viên RJ; chờ agent đọc máy.");
        return Result.Success(Messages.AttendanceRjEmployeeSyncRequested);
    }

    public async Task<Result<IReadOnlyList<RjEmployeeDto>>> GetRjEmployeesAsync(
        bool onlyUnmapped, CancellationToken ct)
    {
        var rows = await _attendance.GetRjEmployeesAsync(onlyUnmapped, ct);
        return Result<IReadOnlyList<RjEmployeeDto>>.Success(rows);
    }

    public async Task<Result<PagedResult<DailyTimesheetDto>>> GetTimesheetsAsync(
        TimesheetQuery query, TimesheetScope scope, CancellationToken ct)
    {
        var scoped = Normalize(query, scope);
        var (items, total) = await _attendance.GetTimesheetsAsync(scoped, ct);

        return Result<PagedResult<DailyTimesheetDto>>.Success(
            new PagedResult<DailyTimesheetDto>(items, scoped.Page, scoped.PageSize, total),
            items.Count == 0 ? Messages.NoData : null);
    }

    public async Task<Result<TimesheetSummaryDto>> GetSummaryAsync(
        TimesheetQuery query, TimesheetScope scope, CancellationToken ct)
    {
        var summary = await _attendance.GetTimesheetSummaryAsync(Normalize(query, scope), ct);
        return Result<TimesheetSummaryDto>.Success(summary);
    }

    // ---------- Chấm bù (UC29) ----------

    public async Task<Result> CreateAdjustmentAsync(CreateAttendanceAdjustmentDto dto, int changedBy, CancellationToken ct)
    {
        if (await _attendance.IsPeriodLockedAsync(dto.WorkDate, ct))
            return Result.Failure(ErrorCodes.AttendancePeriodLocked,
                string.Format(Messages.AttendancePeriodLockedMessage, dto.WorkDate.ToString("yyyy-MM")));

        var employee = await _attendance.GetEmployeeStatusAsync(dto.EmployeeId, ct);
        if (employee is null)
            return Result.Failure(ErrorCodes.AttendanceEmployeeNotFound, Messages.AttendanceEmployeeNotFound,
                ResultKind.NotFound);

        if (employee.Status != RecordStatus.Active)
            return Result.Failure(ErrorCodes.AttendanceEmployeeInactive, Messages.AttendanceEmployeeInactive);

        if (await _attendance.HasAdjustmentAsync(dto.EmployeeId, dto.WorkDate, ct))
            // Cùng mã với lỗi UNIQUE của DB: hai request đồng thời hay gửi lại đều nhận một mã.
            return Result.Failure(ErrorCodes.CommonDuplicate, Messages.AttendanceAdjustmentExists);

        var requestCheck = await CheckApprovedRequestAsync(dto.AdjustmentType, dto.RequestId, ct);
        if (requestCheck is not null) return requestCheck;

        await _attendance.ApplyAdjustmentAsync(dto, changedBy, ct);

        _logger.LogInformation("Applied attendance adjustment for employee {EmployeeId} on {WorkDate} by {ChangedBy}",
            dto.EmployeeId, dto.WorkDate, changedBy);

        return Result.Success(Messages.Saved);
    }

    /// <summary>Loại "theo đơn": đơn phải là đơn Chấm công bù đã duyệt. Trả null khi hợp lệ hoặc không phải loại theo đơn.</summary>
    private async Task<Result?> CheckApprovedRequestAsync(string adjustmentType, int? requestId, CancellationToken ct)
    {
        if (adjustmentType != AdjustmentType.ApprovedRequest) return null;

        var request = await _attendance.GetAdjustmentRequestAsync(requestId!.Value, ct);
        if (request is null || request.RequestTypeCode != RequestTypes.AttendanceCorrection)
            return Result.Failure(ErrorCodes.AttendanceRequestInvalid, Messages.AttendanceAdjustmentRequestRequired,
                ResultKind.NotFound);

        return request.Status == RequestStatuses.Approved
            ? null
            : Result.Failure(ErrorCodes.AttendanceRequestInvalid, Messages.AttendanceRequestInvalid);
    }

    /// <summary>
    /// DEV-ALL-249: chấm hộ nhiều nhân viên cùng ngày / giờ / lý do. Kiểm hết trước (tháng khóa, đơn, từng nhân viên) rồi ghi tất cả
    /// trong một transaction: một người không hợp lệ thì không lưu ai, thông báo nêu rõ từng người để Kế toán bỏ ra rồi chấm lại.
    /// </summary>
    public async Task<Result> CreateAdjustmentsAsync(CreateAttendanceAdjustmentBatchDto dto, int changedBy, CancellationToken ct)
    {
        if (await _attendance.IsPeriodLockedAsync(dto.WorkDate, ct))
            return Result.Failure(ErrorCodes.AttendancePeriodLocked,
                string.Format(Messages.AttendancePeriodLockedMessage, dto.WorkDate.ToString("yyyy-MM")));

        var requestCheck = await CheckApprovedRequestAsync(dto.AdjustmentType, dto.RequestId, ct);
        if (requestCheck is not null) return requestCheck;

        var ids = dto.EmployeeIds.Distinct().ToList();
        var targets = (await _attendance.GetAdjustmentTargetsAsync(ids, ct)).ToDictionary(t => t.EmployeeId);
        var adjusted = (await _attendance.GetAdjustedEmployeeIdsAsync(ids, dto.WorkDate, ct)).ToHashSet();

        var problems = new List<string>();
        foreach (var id in ids)
        {
            if (!targets.TryGetValue(id, out var target))
                problems.Add(string.Format(Messages.AttendanceAdjustmentBatchNotFound, id));
            else if (target.Status != RecordStatus.Active)
                problems.Add(string.Format(Messages.AttendanceAdjustmentBatchInactive, $"{target.EmployeeCode} - {target.FullName}"));
            else if (adjusted.Contains(id))
                problems.Add(string.Format(Messages.AttendanceAdjustmentBatchExists, $"{target.EmployeeCode} - {target.FullName}"));
        }
        if (problems.Count > 0)
            return Result.Failure(ErrorCodes.CommonValidation,
                string.Format(Messages.AttendanceAdjustmentBatchFailed, string.Join("; ", problems)), ResultKind.Validation);

        var result = await _uow.InTransactionAsync(async () =>
        {
            foreach (var id in ids)
                await _attendance.ApplyAdjustmentAsync(new CreateAttendanceAdjustmentDto(
                    id, dto.WorkDate, dto.AdjustmentType, dto.Reason, dto.RequestId, dto.CheckIn, dto.CheckOut), changedBy, ct);
            return Result.Success(string.Format(Messages.AttendanceAdjustmentBatchSaved, ids.Count));
        });

        if (result.IsSuccess)
            _logger.LogInformation("Applied attendance adjustment for {Count} employees on {WorkDate} by {ChangedBy}",
                ids.Count, dto.WorkDate, changedBy);
        return result;
    }

    public async Task<Result<AttendanceCorrectionRequestDto>> GetCorrectionRequestAsync(int requestId, CancellationToken ct)
    {
        var request = await _attendance.GetAdjustmentRequestAsync(requestId, ct);
        if (request is null || request.RequestTypeCode != RequestTypes.AttendanceCorrection)
            return Result<AttendanceCorrectionRequestDto>.Failure(ErrorCodes.AttendanceRequestInvalid,
                Messages.AttendanceAdjustmentRequestRequired, ResultKind.NotFound);

        var content = AttendanceCorrectionContent.TryParse(request.Content);
        if (content is null)
            return Result<AttendanceCorrectionRequestDto>.Success(new AttendanceCorrectionRequestDto(
                request.RequestId, request.RequestCode, request.Status, request.Title, request.TargetDate,
                null, null, request.Content, [], []));

        var targets = await _attendance.GetAdjustmentTargetsByCodeAsync(content.EmployeeCodes, ct);
        var byCode = targets.ToDictionary(t => t.EmployeeCode, StringComparer.OrdinalIgnoreCase);
        var adjusted = request.TargetDate is { } workDate && targets.Count > 0
            ? (await _attendance.GetAdjustedEmployeeIdsAsync(targets.Select(t => t.EmployeeId).ToList(), workDate, ct)).ToHashSet()
            : [];

        var employees = content.EmployeeCodes.Where(byCode.ContainsKey).Select(code => byCode[code])
            .Select(t => new AttendanceCorrectionEmployeeDto(t.EmployeeId, t.EmployeeCode, t.FullName, t.TeamCode,
                t.Status == RecordStatus.Active, adjusted.Contains(t.EmployeeId)))
            .ToList();
        var unknown = content.EmployeeCodes.Where(code => !byCode.ContainsKey(code)).ToList();

        return Result<AttendanceCorrectionRequestDto>.Success(new AttendanceCorrectionRequestDto(
            request.RequestId, request.RequestCode, request.Status, request.Title, request.TargetDate,
            content.CheckIn, content.CheckOut, content.Note, employees, unknown));
    }

    public async Task<Result<PagedResult<AttendanceAdjustmentDto>>> GetAdjustmentsAsync(
        AdjustmentQuery query, CancellationToken ct)
    {
        var scoped = query with
        {
            Page = Paging.NormalizePage(query.Page),
            PageSize = Paging.NormalizePageSize(query.PageSize),
        };

        var (items, total) = await _attendance.GetAdjustmentsAsync(scoped, ct);

        return Result<PagedResult<AttendanceAdjustmentDto>>.Success(
            new PagedResult<AttendanceAdjustmentDto>(items, scoped.Page, scoped.PageSize, total),
            items.Count == 0 ? Messages.NoData : null);
    }

    // ---------- Import Excel chấm công (UC29) ----------

    public Task<Result<AttendanceExcelPreviewDto>> PreviewExcelAsync(Stream stream, string fileName,
        CancellationToken ct)
    {
        if (!TryParseExcel(stream, out var rows, out var errorCode, out var errorMessage))
            return Task.FromResult(Result<AttendanceExcelPreviewDto>.Failure(
                errorCode!, errorMessage!, ResultKind.Validation));

        if (rows!.Count == 0)
            return Task.FromResult(Result<AttendanceExcelPreviewDto>.Failure(
                ErrorCodes.AttendanceExcelEmpty, Messages.AttendanceExcelEmpty));

        var punches = rows.SelectMany(ToPunches).ToList();
        return Task.FromResult(Result<AttendanceExcelPreviewDto>.Success(
            new AttendanceExcelPreviewDto(rows.Count, punches.Count, rows)));
    }

    public async Task<Result<IngestResultDto>> ImportExcelAsync(Stream stream, string fileName,
        CancellationToken ct)
    {
        if (!TryParseExcel(stream, out var rows, out var errorCode, out var errorMessage))
            return Result<IngestResultDto>.Failure(errorCode!, errorMessage!, ResultKind.Validation);

        if (rows!.Count == 0)
            return Result<IngestResultDto>.Failure(ErrorCodes.AttendanceExcelEmpty, Messages.AttendanceExcelEmpty);

        var punches = rows.SelectMany(ToPunches).ToList();
        if (punches.Count == 0)
            return Result<IngestResultDto>.Failure(ErrorCodes.AttendanceExcelEmpty, Messages.AttendanceExcelEmpty);

        var result = await _attendance.IngestBatchAsync(punches, SyncSource.ExcelImport, fileName, ct);

        if (result.Inserted > 0)
        {
            var dates = punches.Select(p => DateOnly.FromDateTime(p.PunchTime)).Distinct();
            await _mealSeeder.SeedForDatesAsync(dates, ct);
        }

        _logger.LogInformation(
            "Attendance Excel import {FileName}: received {Received}, inserted {Inserted}, duplicates {Duplicates}, " +
            "locked {Locked}, unmapped {Unmapped}",
            fileName, result.Received, result.Inserted, result.Duplicates, result.SkippedLockedMonth, result.Unmapped);

        return Result<IngestResultDto>.Success(result, BuildIngestMessage(result));
    }

    /// <summary>Parse file Excel; file sai định dạng trả về false kèm mã lỗi để Service dựng 400.</summary>
    private bool TryParseExcel(Stream stream, out IReadOnlyList<AttendanceExcelRowDto>? rows,
        out string? errorCode, out string? errorMessage)
    {
        rows = null;
        errorCode = null;
        errorMessage = null;
        try
        {
            rows = _excelParser.Parse(stream);
            return true;
        }
        catch (InvalidDataException ex)
        {
            errorCode = ErrorCodes.AttendanceExcelInvalid;
            errorMessage = ex.Message;
            return false;
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
        {
            _logger.LogWarning(ex, "Attendance Excel parse failed");
            errorCode = ErrorCodes.AttendanceExcelInvalid;
            errorMessage = Messages.AttendanceExcelInvalid;
            return false;
        }
    }

    /// <summary>Một dòng Excel (mã, ngày, vào, ra) → tối đa 2 lượt quẹt: giờ vào và giờ ra.</summary>
    private static IEnumerable<AttendancePunchDto> ToPunches(AttendanceExcelRowDto row)
    {
        if (row.CheckIn is { } checkIn)
            yield return new AttendancePunchDto(null, row.AttendanceCode,
                row.WorkDate.ToDateTime(checkIn));
        if (row.CheckOut is { } checkOut)
            yield return new AttendancePunchDto(null, row.AttendanceCode,
                row.WorkDate.ToDateTime(checkOut));
    }

    /// <summary>Ép bộ lọc về đúng phạm vi vai trò được xem (GBR-01) và chuẩn hóa phân trang.</summary>
    private static TimesheetQuery Normalize(TimesheetQuery query, TimesheetScope scope) => query with
    {
        TeamId = scope.OnlyTeamId ?? query.TeamId,
        EmployeeId = scope.OnlyEmployeeId ?? query.EmployeeId,
        Page = Paging.NormalizePage(query.Page),
        PageSize = Paging.NormalizePageSize(query.PageSize),
    };

    /// <summary>MSG24: {a} dòng hợp lệ, {b} dòng lỗi, {c} dòng trùng.</summary>
    private static string BuildIngestMessage(IngestResultDto r) =>
        $"{r.Inserted} dòng hợp lệ, {r.SkippedLockedMonth} dòng thuộc tháng đã khóa, {r.Duplicates} dòng trùng. " +
        "Chỉ các dòng hợp lệ được nhập.";
}
