using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;

namespace NX_MTD.Application.Interfaces;

public interface IAttendanceService
{
    /// <summary>UC61: nhận lô lượt quẹt từ agent RJ hoặc từ file Excel dự phòng.</summary>
    Task<Result<IngestResultDto>> IngestAsync(IngestPunchesDto dto, string source, CancellationToken ct);

    /// <summary>Mốc đọc tiếp cho agent.</summary>
    Task<Result<SyncCursorDto>> GetCursorAsync(CancellationToken ct);

    /// <summary>Agent báo đã chạy chu kỳ xong dù không có lượt quẹt mới (cập nhật sức khỏe đồng bộ).</summary>
    Task<Result> RecordAgentHeartbeatAsync(CancellationToken ct);

    /// <summary>Tình trạng đồng bộ để cảnh báo MSG23.</summary>
    Task<Result<SyncHealthDto>> GetHealthAsync(CancellationToken ct);

    /// <summary>
    /// Job giám sát: nếu đồng bộ RJ quá hạn thì gửi thông báo hộp thư cho Admin (một lần mỗi đợt quá hạn).
    /// </summary>
    Task AlertSyncOverdueAsync(CancellationToken ct);

    Task<Result<IReadOnlyList<SyncSessionDto>>> GetSessionsAsync(int take, string? status, CancellationToken ct);

    Task<Result<IReadOnlyList<UnmappedCodeDto>>> GetUnmappedCodesAsync(CancellationToken ct);

    /// <summary>UC28: Kế toán gán mã chấm công chưa có chủ cho nhân viên.</summary>
    Task<Result> MapCodeAsync(MapAttendanceCodeDto dto, int changedBy, CancellationToken ct);

    /// <summary>Agent đẩy danh sách NHANVIEN (mã + tên) từ RJData.mdb.</summary>
    Task<Result> SyncRjEmployeesAsync(SyncRjEmployeesDto dto, CancellationToken ct);

    /// <summary>Web yêu cầu agent đồng bộ lại snapshot NHANVIEN từ máy RJ.</summary>
    Task<Result> RequestRjEmployeeSyncAsync(CancellationToken ct);

    /// <summary>Danh sách NV trên máy RJ (snapshot) để gán mã / tạo NV.</summary>
    Task<Result<IReadOnlyList<RjEmployeeDto>>> GetRjEmployeesAsync(bool onlyUnmapped, CancellationToken ct);

    /// <summary>UC28 / UC58: bảng công ngày. Truyền scope để giới hạn phạm vi xem theo vai trò (R1).</summary>
    Task<Result<PagedResult<DailyTimesheetDto>>> GetTimesheetsAsync(
        TimesheetQuery query, TimesheetScope scope, CancellationToken ct);

    Task<Result<TimesheetSummaryDto>> GetSummaryAsync(TimesheetQuery query, TimesheetScope scope, CancellationToken ct);

    // ---------- Chấm bù (UC29) ----------

    /// <summary>Kế toán chấm bù cho nhân viên (GBR-25: bắt buộc lý do).</summary>
    Task<Result> CreateAdjustmentAsync(CreateAttendanceAdjustmentDto dto, int changedBy, CancellationToken ct);

    /// <summary>Kế toán chấm bù cho nhiều nhân viên một lần (DEV-ALL-249): kiểm hết trước, có một người không hợp lệ thì không lưu ai.</summary>
    Task<Result> CreateAdjustmentsAsync(CreateAttendanceAdjustmentBatchDto dto, int changedBy, CancellationToken ct);

    /// <summary>Đọc nhân viên, ngày, giờ vào / ra từ đơn Chấm công bù để điền sẵn form chấm hộ (DEV-ALL-249).</summary>
    Task<Result<AttendanceCorrectionRequestDto>> GetCorrectionRequestAsync(int requestId, CancellationToken ct);

    /// <summary>Danh sách chấm bù của Kế toán.</summary>
    Task<Result<PagedResult<AttendanceAdjustmentDto>>> GetAdjustmentsAsync(AdjustmentQuery query, CancellationToken ct);

    // ---------- Import Excel chấm công (UC29) ----------

    /// <summary>Xem trước file Excel dự phòng: parse ra các dòng, chưa ghi DB.</summary>
    Task<Result<AttendanceExcelPreviewDto>> PreviewExcelAsync(Stream stream, string fileName, CancellationToken ct);

    /// <summary>Nhập file Excel dự phòng vào AttendanceLog rồi tính lại bảng công (Source = EXCEL_IMPORT).</summary>
    Task<Result<IngestResultDto>> ImportExcelAsync(Stream stream, string fileName, CancellationToken ct);
}

/// <summary>
/// Giới hạn dữ liệu người gọi được xem (GBR-01). Service không biết role, chỉ nhận phạm vi:
/// Kế toán xem tất cả, tổ trưởng chỉ tổ mình, công nhân chỉ bản thân.
/// </summary>
public sealed record TimesheetScope(int? OnlyTeamId, int? OnlyEmployeeId)
{
    public static readonly TimesheetScope All = new(null, null);
    public static TimesheetScope ForTeam(int teamId) => new(teamId, null);
    public static TimesheetScope ForEmployee(int employeeId) => new(null, employeeId);
}
