using NX_MTD.Application.DTOs;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Interfaces;

/// <summary>
/// Truy cập dữ liệu chấm công. Các thủ tục đã có sẵn trong DB (usp_Attendance_*) được gọi lại,
/// không viết lại bằng LINQ (Rules mục 6.4).
/// </summary>
public interface IAttendanceRepository
{
    /// <summary>Gọi usp_Attendance_IngestBatch: bỏ trùng, bỏ tháng khóa, map nhân viên, tính lại bảng công.</summary>
    Task<IngestResultDto> IngestBatchAsync(IReadOnlyList<AttendancePunchDto> punches, string source,
        string? fileName, CancellationToken ct);

    /// <summary>Gọi usp_Attendance_MapCode: gán mã cho nhân viên, nhận lượt cũ, tính lại công.</summary>
    Task MapCodeAsync(int attendanceCode, int employeeId, int changedBy, CancellationToken ct);

    /// <summary>CheckInOut.ID lớn nhất đã đọc được, lấy từ các phiên SUCCEEDED.</summary>
    Task<int?> GetLastSourceRecordIdAsync(CancellationToken ct);

    Task<DateTime?> GetLastSucceededAtAsync(CancellationToken ct);

    /// <summary>Ghi phiên RJ_SYNC thành công 0 lượt — agent đã liên lạc được, không có quẹt mới.</summary>
    Task RecordAgentHeartbeatAsync(DateTime at, CancellationToken ct);

    Task<IReadOnlyList<SyncSessionDto>> GetRecentSessionsAsync(int take, string? status, CancellationToken ct);

    Task<IReadOnlyList<UnmappedCodeDto>> GetUnmappedCodesAsync(CancellationToken ct);

    Task<int> CountUnmappedCodesAsync(CancellationToken ct);

    /// <summary>Có lượt quẹt nào mang mã này chưa (để chặn map mã không tồn tại).</summary>
    Task<bool> HasPunchesForCodeAsync(int attendanceCode, CancellationToken ct);

    /// <summary>Mã có trong snapshot RJ (đã đồng bộ từ NHANVIEN) chưa.</summary>
    Task<bool> HasRjEmployeeAsync(int attendanceCode, CancellationToken ct);

    /// <summary>Xóa hết rồi ghi lại snapshot NV từ agent.</summary>
    Task ReplaceRjEmployeesAsync(IReadOnlyList<RjEmployeePunchDto> employees, DateTime syncedAt, CancellationToken ct);

    Task<IReadOnlyList<RjEmployeeDto>> GetRjEmployeesAsync(bool onlyUnmapped, CancellationToken ct);

    Task<Employee?> GetEmployeeAsync(int employeeId, CancellationToken ct);

    /// <summary>Nhân viên đang giữ mã chấm công này, nếu có.</summary>
    Task<Employee?> GetEmployeeByAttendanceCodeAsync(int attendanceCode, CancellationToken ct);

    Task<(IReadOnlyList<DailyTimesheetDto> Items, int TotalItems)> GetTimesheetsAsync(
        TimesheetQuery query, CancellationToken ct);

    Task<TimesheetSummaryDto> GetTimesheetSummaryAsync(TimesheetQuery query, CancellationToken ct);

    // ---------- Chấm bù (UC29) ----------

    /// <summary>Ngày công có thuộc tháng đã khóa không (fn_IsPeriodLocked).</summary>
    Task<bool> IsPeriodLockedAsync(DateOnly workDate, CancellationToken ct);

    /// <summary>Nhân viên đã có chấm bù cho ngày này chưa (UQ_AA EmployeeId+WorkDate).</summary>
    Task<bool> HasAdjustmentAsync(int employeeId, DateOnly workDate, CancellationToken ct);

    /// <summary>Nhân viên (kèm trạng thái) để kiểm tra còn làm việc trước khi chấm bù.</summary>
    Task<Employee?> GetEmployeeStatusAsync(int employeeId, CancellationToken ct);

    /// <summary>Đơn xin chấm công bù: bảng Request không lưu nhân viên được bù (chỉ lưu người tạo
    /// là tổ trưởng), nên chỉ lấy theo id để service kiểm tra loại đơn và trạng thái đã duyệt.</summary>
    Task<Request?> GetAdjustmentRequestAsync(int requestId, CancellationToken ct);

    /// <summary>Nhân viên theo id (mã, tên, tổ, trạng thái) cho chấm hộ nhiều người; id không có thì không trả.</summary>
    Task<IReadOnlyList<AdjustmentTarget>> GetAdjustmentTargetsAsync(IReadOnlyCollection<int> employeeIds, CancellationToken ct);

    /// <summary>Nhân viên theo mã (so khớp không phân biệt hoa thường) — đọc đơn Chấm công bù.</summary>
    Task<IReadOnlyList<AdjustmentTarget>> GetAdjustmentTargetsByCodeAsync(IReadOnlyCollection<string> employeeCodes, CancellationToken ct);

    /// <summary>Id các nhân viên (trong danh sách) đã có chấm bù ngày này.</summary>
    Task<IReadOnlyList<int>> GetAdjustedEmployeeIdsAsync(IReadOnlyCollection<int> employeeIds, DateOnly workDate, CancellationToken ct);

    /// <summary>Gọi usp_Attendance_ApplyAdjustment rồi trả id vừa tạo.</summary>
    Task<int> ApplyAdjustmentAsync(CreateAttendanceAdjustmentDto dto, int changedBy, CancellationToken ct);

    Task<(IReadOnlyList<AttendanceAdjustmentDto> Items, int TotalItems)> GetAdjustmentsAsync(
        AdjustmentQuery query, CancellationToken ct);
}

/// <summary>Nhân viên được chấm hộ: đủ thông tin để báo lỗi theo mã và tên.</summary>
public sealed record AdjustmentTarget(int EmployeeId, string EmployeeCode, string FullName, string? TeamCode, string Status);
