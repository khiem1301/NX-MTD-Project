using NX_MTD.Application.Common;

namespace NX_MTD.Application.DTOs;

// ---- Hồ sơ + đổi mật khẩu (UC03, UC04) ----
/// <summary>UC04: không có kiểu lương, mã chấm công, trạng thái tài khoản. Chỉ ngày sinh và số điện thoại tự sửa được (UpdateProfileDto).</summary>
public sealed record ProfileDto(int EmployeeId, string EmployeeCode, string Username, string FullName, string? Gender,
    DateOnly? DateOfBirth, string? Phone, string? AvatarUrl, string Role, string RoleName, string? TeamCode,
    DateOnly StartDate, string? CurrentGradeCode, bool IsTemporaryPassword);

/// <summary>UC04: người dùng tự cập nhật ngày sinh và số điện thoại của mình; để trống thì xóa giá trị.</summary>
public sealed record UpdateProfileDto(DateOnly? DateOfBirth, string? Phone);

public sealed record ChangePasswordDto(string? CurrentPassword, string NewPassword, string ConfirmPassword);

// ---- Nhân viên (UC16, UC17) ----
public sealed record EmployeeQuery : PageQuery
{
    public int? TeamId { get; init; }
    public string? Role { get; init; }     // PascalCase
    public string? Status { get; init; }   // Active / Resigned / All; null = Active
}

public sealed record EmployeeListItemDto(int EmployeeId, string EmployeeCode, string FullName, string Role, string RoleName,
    int? TeamId, string? TeamCode, string PayType, string? CurrentGradeCode, int? AttendanceCode, string Status,
    string? AccountStatus, DateOnly StartDate);

public sealed record AccountInfoDto(int AccountId, string Username, string Status, bool IsTemporaryPassword,
    DateTime? LockedAt, string? LockReason);

public sealed record EmployeeDetailDto
{
    public int EmployeeId { get; init; }
    public string EmployeeCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string? Gender { get; init; }
    public DateOnly? DateOfBirth { get; init; }
    public string? Phone { get; init; }
    public string? AvatarUrl { get; init; }
    public string Role { get; init; } = string.Empty;
    public string RoleName { get; init; } = string.Empty;
    public int? TeamId { get; init; }
    public string? TeamCode { get; init; }
    public string PayType { get; init; } = string.Empty;
    public string? CurrentGradeCode { get; init; }
    public int? AttendanceCode { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly? ResignDate { get; init; }
    public string Status { get; init; } = string.Empty;
    public byte[] RowVer { get; init; } = Array.Empty<byte>();

    /// <summary>Chỉ Admin; Quản đốc nhận null.</summary>
    public AccountInfoDto? Account { get; init; }
    public IReadOnlyList<AuditLogDto> History { get; init; } = Array.Empty<AuditLogDto>();
}

/// <param name="Role">PascalCase: chỉ role văn phòng (Admin, Manager, Accountant, WarehouseKeeper, QaQc, Electrician).</param>
/// <param name="PayType">PascalCase: PieceRate, Daily, Monthly.</param>
public sealed record CreateEmployeeDto(string EmployeeCode, string FullName, string? Gender, DateOnly? DateOfBirth, string? Phone,
    string Role, int? TeamId, string PayType, DateOnly StartDate, int? AttendanceCode, string? Email = null);

/// <summary>Tạo công nhân từ snapshot RJ (mã chấm công + họ tên). Vai trò mặc định Worker; tổ trưởng/phó bổ nhiệm sau.</summary>
/// <param name="GradeCode">DEV-ALL-222: bậc thợ đặt ngay khi tạo (không bắt buộc); phải có trong danh mục và đang dùng.</param>
public sealed record ImportEmployeeFromRjDto(
    int AttendanceCode,
    int? TeamId,
    string? PayType,
    DateOnly? StartDate,
    string? GradeCode = null);

/// <summary>Trả MỘT lần (D29). Không log, không lưu bản rõ.</summary>
public sealed record CreatedEmployeeDto(int EmployeeId, string Username, string TemporaryPassword);
public sealed record TemporaryPasswordDto(string Username, string TemporaryPassword);

public sealed record AdminUpdateEmployeeDto(string FullName, string? Gender, DateOnly? DateOfBirth, string? Phone,
    string Role, int? TeamId, string PayType, DateOnly StartDate, int? AttendanceCode, byte[] RowVer);

/// <summary>UC16: Quản đốc sửa đủ các trường như Admin (hồ sơ, tổ, vai trò, kiểu lương...) nhưng không gán được vai trò
/// Admin / Quản đốc / Kế toán và không thấy nhân viên thuộc các vai trò đó.</summary>
public sealed record ManagerUpdateEmployeeDto(string FullName, string? Gender, DateOnly? DateOfBirth, string? Phone,
    string Role, int? TeamId, string PayType, DateOnly StartDate, int? AttendanceCode, byte[] RowVer);

public sealed record ResignEmployeeDto(DateOnly ResignDate, string Reason, byte[] RowVer);
public sealed record LockAccountDto(string Reason);

// ---- Tổ (UC18) ----
public sealed record TeamListItemDto(int TeamId, string TeamCode, string TeamType, string Status,
    string? LeaderName, string? DeputyName, int MemberCount);

public sealed record TeamMemberDto(int EmployeeId, string EmployeeCode, string FullName, string Role, string RoleName,
    string PayType, string? CurrentGradeCode);

public sealed record TeamDetailDto(int TeamId, string TeamCode, string TeamType, string Status,
    IReadOnlyList<TeamMemberDto> Members, IReadOnlyList<AuditLogDto> History);

/// <param name="TeamType">PascalCase: Cutting, Sewing, Office.</param>
public sealed record SaveTeamDto(string TeamCode, string TeamType);
public sealed record TransferMembersDto(IReadOnlyList<int> EmployeeIds, DateOnly EffectiveDate, string? Reason);

/// <summary>Thêm nhân viên chưa có tổ vào tổ, hoặc loại khỏi tổ.</summary>
public sealed record TeamMembersDto(IReadOnlyList<int> EmployeeIds, string? Reason);

/// <summary>Thôi giữ chức tổ trưởng / tổ phó: người đó về Công nhân của tổ.</summary>
public sealed record DismissDto(int EmployeeId);

/// <param name="Position">Leader hoặc Deputy.</param>
public sealed record AppointDto(int EmployeeId, string Position);

// ---- Tra cứu dùng chung (Minh, Kiều) ----
public sealed record TeamLookupDto(int TeamId, string TeamCode, string TeamType);
public sealed record EmployeeLookupDto(int EmployeeId, string EmployeeCode, string FullName, string Role, int? TeamId, string PayType,
    string? CurrentGradeCode = null);
