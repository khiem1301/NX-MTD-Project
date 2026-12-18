namespace NX_MTD.Application.DTOs;

// ---------- Ingest: agent RJ gửi lô lượt quẹt lên (UC61) ----------

/// <summary>Một lượt quẹt đọc từ CheckInOut của Ronald Jack Pro.</summary>
public sealed record AttendancePunchDto(int? SourceRecordId, int AttendanceCode, DateTime PunchTime);

/// <summary>Lô lượt quẹt agent gửi lên; FileName chỉ dùng khi nhập từ file Excel dự phòng.</summary>
public sealed record IngestPunchesDto(IReadOnlyList<AttendancePunchDto> Punches, string? FileName);

/// <summary>Tổng kết một lần nhận lô (dùng cho MSG24).</summary>
public sealed record IngestResultDto(
    int SyncSessionId, int Received, int Inserted, int SkippedLockedMonth, int Duplicates, int Unmapped);

/// <summary>Mốc để agent biết đọc tiếp từ CheckInOut.ID nào; SyncEmployeesRequested = web vừa bấm đồng bộ NV RJ.</summary>
public sealed record SyncCursorDto(
    int? LastSourceRecordId, DateTime? LastSucceededAt, int SyncIntervalMinutes, bool SyncEmployeesRequested);

// ---------- Theo dõi đồng bộ (UC28) ----------

public sealed record SyncSessionDto(
    int SyncSessionId, string Source, DateTime StartedAt, DateTime? FinishedAt,
    int? LastSourceRecordId, int RecordsReceived, int RecordsInserted,
    string Status, string? ErrorMessage, string? FileName);

/// <summary>Tình trạng đồng bộ hiện tại, để hiện cảnh báo MSG23 khi quá hạn.</summary>
public sealed record SyncHealthDto(
    DateTime? LastSucceededAt, int? MinutesSinceLastSuccess, int AlertThresholdMinutes,
    bool IsOverdue, int UnmappedCodeCount);

// ---------- Map mã chấm công (UC28) ----------

/// <summary>Mã chấm công có lượt quẹt nhưng chưa gắn với nhân viên nào.</summary>
public sealed record UnmappedCodeDto(int AttendanceCode, int PunchCount, DateTime FirstPunchAt, DateTime LastPunchAt);

public sealed record MapAttendanceCodeDto(int AttendanceCode, int EmployeeId);

// ---------- Snapshot nhân viên RJ (để gán mã / tạo NV) ----------

/// <summary>Một dòng NHANVIEN từ agent (chỉ mã + tên, không vân tay/mật khẩu).</summary>
public sealed record RjEmployeePunchDto(int AttendanceCode, string FullName, string? RjEmployeeCode);

/// <summary>Lô snapshot agent đẩy lên; backend replace-all.</summary>
public sealed record SyncRjEmployeesDto(IReadOnlyList<RjEmployeePunchDto> Employees);

/// <summary>Dòng hiển thị trên web kèm trạng thái đã gắn nhân viên hệ thống chưa.</summary>
public sealed record RjEmployeeDto(
    int AttendanceCode, string FullName, string? RjEmployeeCode,
    bool IsMapped, int? EmployeeId, string? EmployeeCode, string? EmployeeFullName,
    DateTime SyncedAt);

// ---------- Bảng công ngày (UC28, UC58) ----------

public sealed record DailyTimesheetDto(
    int DailyTimesheetId, int EmployeeId, string EmployeeCode, string FullName, string? TeamCode,
    DateOnly WorkDate, DateTime? CheckIn, DateTime? CheckOut,
    decimal WorkedHours, decimal WorkdayValue, decimal OvertimeHours,
    bool IsMissingPunch, bool HasExtraPunch, bool IsSunday,
    string Source, string? Note, DateTime UpdatedAt);

/// <summary>Bộ lọc bảng công: khoảng ngày bắt buộc, lọc thêm theo tổ / nhân viên / chỉ dòng thiếu giờ.</summary>
public sealed record TimesheetQuery(
    DateOnly FromDate, DateOnly ToDate, int? TeamId, int? EmployeeId, bool? OnlyMissingPunch,
    string? Keyword, int Page = 1, int PageSize = 20, string? SortBy = null, string? SortDir = null);

/// <summary>Tổng hợp cho thẻ số liệu đầu màn hình bảng công.</summary>
public sealed record TimesheetSummaryDto(
    int EmployeeCount, decimal TotalWorkdays, decimal TotalOvertimeHours, int MissingPunchCount);

// ---------- Chấm bù (UC29) ----------

/// <summary>Kế toán chấm bù cho một nhân viên trong một ngày (GBR-25: bắt buộc lý do).</summary>
public sealed record CreateAttendanceAdjustmentDto(
    int EmployeeId, DateOnly WorkDate, string AdjustmentType, string Reason,
    int? RequestId, TimeOnly? CheckIn, TimeOnly? CheckOut);

/// <summary>Kế toán chấm bù cho nhiều nhân viên cùng một ngày, cùng loại, giờ vào / ra và lý do (DEV-ALL-249). Tất cả hoặc không ai.</summary>
public sealed record CreateAttendanceAdjustmentBatchDto(
    IReadOnlyList<int> EmployeeIds, DateOnly WorkDate, string AdjustmentType, string Reason,
    int? RequestId, TimeOnly? CheckIn, TimeOnly? CheckOut);

/// <summary>Một nhân viên được nêu trong đơn Chấm công bù, kèm trạng thái để Kế toán biết chấm được hay không.</summary>
public sealed record AttendanceCorrectionEmployeeDto(
    int EmployeeId, string EmployeeCode, string FullName, string? TeamCode, bool IsActive, bool AlreadyAdjusted);

/// <summary>Nội dung đơn Chấm công bù đã đọc ra để điền sẵn form chấm hộ (DEV-ALL-249).
/// UnknownCodes = mã trong đơn không còn nhân viên nào; đơn viết tay kiểu cũ thì Employees rỗng và Note là cả nội dung.</summary>
public sealed record AttendanceCorrectionRequestDto(
    int RequestId, string RequestCode, string Status, string? Title, DateOnly? WorkDate,
    TimeOnly? CheckIn, TimeOnly? CheckOut, string? Note,
    IReadOnlyList<AttendanceCorrectionEmployeeDto> Employees, IReadOnlyList<string> UnknownCodes);

/// <summary>Một dòng chấm bù để hiển thị trong danh sách.</summary>
public sealed record AttendanceAdjustmentDto(
    int AttendanceAdjustmentId, int EmployeeId, string EmployeeCode, string FullName,
    DateOnly WorkDate, string AdjustmentType, string Reason, int? RequestId,
    TimeOnly? CheckIn, TimeOnly? CheckOut, DateTime RecordedAt);

/// <summary>Bộ lọc danh sách chấm bù của Kế toán.</summary>
public sealed record AdjustmentQuery(
    DateOnly FromDate, DateOnly ToDate, int? EmployeeId, string? Keyword, int Page = 1, int PageSize = 20,
    string? SortBy = null, string? SortDir = null);

// ---------- Import Excel chấm công (UC29) ----------

/// <summary>Một dòng đọc từ file Excel dự phòng (cột: mã chấm công, ngày, giờ vào, giờ ra).</summary>
public sealed record AttendanceExcelRowDto(int AttendanceCode, DateOnly WorkDate, TimeOnly? CheckIn, TimeOnly? CheckOut);

/// <summary>Kết quả xem trước file Excel trước khi nhập (chưa ghi DB).</summary>
public sealed record AttendanceExcelPreviewDto(int RowCount, int PunchCount, IReadOnlyList<AttendanceExcelRowDto> Rows);
