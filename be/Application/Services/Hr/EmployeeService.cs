using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

public sealed class EmployeeService : IEmployeeService
{
    private static readonly Regex EmployeeCodePattern = new("^[A-Za-z0-9._-]+$", RegexOptions.Compiled);

    private readonly IEmployeeRepository _employees;
    private readonly IAccountRepository _accounts;
    private readonly ITeamRepository _teams;
    private readonly IPasswordHasher _hasher;
    private readonly ITemporaryPasswordGenerator _passwords;
    private readonly IUsernameGenerator _usernames;
    private readonly IAuditLogService _audit;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUser _user;
    private readonly IClock _clock;
    private readonly EmployeeScope _scope;
    private readonly IDailyWorkAllocationService _dailyAllocations;

    public EmployeeService(IEmployeeRepository employees, IAccountRepository accounts, ITeamRepository teams,
        IPasswordHasher hasher, ITemporaryPasswordGenerator passwords, IUsernameGenerator usernames,
        IAuditLogService audit, IUnitOfWork uow, ICurrentUser user, IClock clock, EmployeeScope scope,
        IDailyWorkAllocationService dailyAllocations)
    {
        _employees = employees; _accounts = accounts; _teams = teams; _hasher = hasher; _passwords = passwords;
        _usernames = usernames; _audit = audit; _uow = uow; _user = user; _clock = clock; _scope = scope;
        _dailyAllocations = dailyAllocations;
    }

    public async Task<Result<PagedResult<EmployeeListItemDto>>> ListAsync(EmployeeQuery query, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(query.Role) && !Roles.IsKnown(query.Role))
            return BadFilter<PagedResult<EmployeeListItemDto>>("role");
        if (!string.IsNullOrWhiteSpace(query.Status) && query.Status is not ("Active" or "Resigned" or "All"))
            return BadFilter<PagedResult<EmployeeListItemDto>>("status");
        return Result<PagedResult<EmployeeListItemDto>>.Success(
            await _employees.ListAsync(query, _scope.HiddenRoleCodes, true, ct));
    }

    public async Task<Result<EmployeeDetailDto>> GetAsync(int employeeId, CancellationToken ct)
    {
        var detail = await _employees.GetDetailAsync(employeeId, true, ct);
        if (detail is null || !_scope.CanSee(Roles.ToRoleCode(detail.Role))) return Fail.NotFound<EmployeeDetailDto>();
        var history = await _audit.GetHistoryAsync(nameof(Employee), employeeId, ct);
        // Admin xem cả lịch sử thao tác tài khoản (khóa / mở khóa / đặt lại mật khẩu) gắn với nhân viên này.
        if (detail.Account is { } account)
        {
            var accountHistory = await _audit.GetHistoryAsync(nameof(Account), account.AccountId, ct);
            history = history.Concat(accountHistory).OrderBy(h => h.ChangedAt).ThenBy(h => h.AuditLogId).ToList();
        }
        return Result<EmployeeDetailDto>.Success(detail with { History = history });
    }

    /// <summary>UC17: luôn tạo kèm tài khoản, tên đăng nhập = mã NV, mật khẩu tạm hiện một lần (D29).
    /// Chỉ role văn phòng; công nhân / tổ trưởng / tổ phó tạo qua ImportFromRjAsync.</summary>
    public async Task<Result<CreatedEmployeeDto>> CreateAsync(CreateEmployeeDto dto, CancellationToken ct)
    {
        if (dto is null) throw new ArgumentNullException(nameof(dto));
        var nameError = InvalidName<CreatedEmployeeDto>(dto.FullName);
        if (nameError is not null) return nameError;
        var emailError = await DuplicateEmailAsync<CreatedEmployeeDto>(dto.Email, ct);
        if (emailError is not null) return emailError;

        var code = dto.EmployeeCode.Trim().ToUpperInvariant();
        if (await _employees.CodeExistsAsync(code, ct))
            return Result<CreatedEmployeeDto>.Failure(ErrorCodes.EmployeeCodeDuplicate, Messages.EmployeeCodeDuplicate);
        if (_user.Role is not (Roles.Admin or Roles.Manager))
            return Result<CreatedEmployeeDto>.Failure(ErrorCodes.AuthForbidden, Messages.EmployeeAccountManageForbidden,
                ResultKind.Forbidden);

        var roleCode = Roles.ToRoleCode(dto.Role);
        if (!RoleCodes.IsOfficeCreatable(roleCode))
            return Result<CreatedEmployeeDto>.Failure(ErrorCodes.EmployeeFloorRoleWebCreateForbidden,
                Messages.EmployeeFloorRoleWebCreateForbidden, ResultKind.Validation);
        // Quản đốc không tạo được nhân viên vai trò Admin / Quản đốc / Kế toán (GBR-01).
        if (!_scope.CanAssign(roleCode))
            return Result<CreatedEmployeeDto>.Failure(ErrorCodes.AuthForbidden, Messages.ManagerCannotAssignRole, ResultKind.Forbidden);
        var check = await CheckPlacementAsync(roleCode, dto.TeamId, dto.AttendanceCode, null, ct);
        if (!check.IsSuccess) return Fail.As<CreatedEmployeeDto>(check);

        return await CreateWithAccountAsync(code, dto.FullName.Trim(), dto.Gender, dto.DateOfBirth, Clean(dto.Phone),
            roleCode, dto.TeamId, CodeText.ToCode(dto.PayType), dto.StartDate, dto.AttendanceCode, Messages.EmployeeCreated, ct);
    }

    /// <summary>Import công nhân từ snapshot RJ: username = mã NV RJ (hoặc mã chấm công), mật khẩu tạm 6 số do hệ thống sinh
    /// (không lấy PassWord từ máy RJ). Chỉ Admin / Quản đốc.</summary>
    public async Task<Result<CreatedEmployeeDto>> ImportFromRjAsync(ImportEmployeeFromRjDto dto, CancellationToken ct)
    {
        if (_user.Role is not (Roles.Admin or Roles.Manager))
            return Result<CreatedEmployeeDto>.Failure(ErrorCodes.AuthForbidden, Messages.EmployeeAccountManageForbidden,
                ResultKind.Forbidden);

        var snap = await _uow.Repository<RjEmployeeSnapshot>().Query().AsNoTracking()
            .FirstOrDefaultAsync(s => s.AttendanceCode == dto.AttendanceCode, ct);
        if (snap is null)
            return Result<CreatedEmployeeDto>.Failure(ErrorCodes.EmployeeRjNotFound, Messages.EmployeeRjNotFound, ResultKind.NotFound);

        if (await _employees.AttendanceCodeTakenAsync(dto.AttendanceCode, null, ct))
            return Result<CreatedEmployeeDto>.Failure(ErrorCodes.EmployeeRjAlreadyImported, Messages.EmployeeRjAlreadyImported);

        var code = await ResolveRjEmployeeCodeAsync(snap, ct);
        if (code is null)
            return Result<CreatedEmployeeDto>.Failure(ErrorCodes.EmployeeCodeDuplicate, Messages.EmployeeCodeDuplicate);

        var roleCode = RoleCodes.Worker;
        var payType = string.IsNullOrWhiteSpace(dto.PayType) ? PayTypes.PieceRate : CodeText.ToCode(dto.PayType);
        var startDate = dto.StartDate ?? _clock.Today;
        var check = await CheckPlacementAsync(roleCode, dto.TeamId, dto.AttendanceCode, null, ct);
        if (!check.IsSuccess) return Fail.As<CreatedEmployeeDto>(check);

        // DEV-ALL-222: đặt bậc ngay khi tạo công nhân; bậc phải có trong danh mục và đang dùng.
        var gradeCode = string.IsNullOrWhiteSpace(dto.GradeCode) ? null : dto.GradeCode.Trim().ToUpperInvariant();
        if (gradeCode is not null && !await _uow.Repository<GradeLevelCode>().Query().AnyAsync(c => c.GradeCode == gradeCode && c.Status == GradeCodes.Active, ct))
            return Result<CreatedEmployeeDto>.Failure(ErrorCodes.GradeInvalid, Messages.GradeCodeInvalid, ResultKind.Validation);

        return await CreateWithAccountAsync(code, snap.FullName.Trim(), null, null, null,
            roleCode, dto.TeamId, payType, startDate, dto.AttendanceCode, Messages.EmployeeImportedFromRj, ct, gradeCode);
    }

    public async Task<Result> AdminUpdateAsync(int employeeId, AdminUpdateEmployeeDto dto, CancellationToken ct)
    {
        var employee = await _employees.GetFullAsync(employeeId, ct);
        if (employee is null) return Fail.NotFound();
        if (employee.Status != RecordStatus.Active) return Result.Failure(ErrorCodes.EmployeeNotActive, Messages.EmployeeNotActive);

        var roleCode = Roles.ToRoleCode(dto.Role);
        if (RoleCodes.IsFloorFromRj(roleCode) && !RoleCodes.IsFloorFromRj(employee.Role.RoleCode))
            return Result.Failure(ErrorCodes.EmployeeFloorRoleWebCreateForbidden, Messages.EmployeeFloorRoleWebCreateForbidden,
                ResultKind.Validation);
        if (dto.TeamId != employee.TeamId && employee.Role.RoleCode is RoleCodes.TeamLeader or RoleCodes.TeamDeputy)
            return Result.Failure(ErrorCodes.TeamTransferLeader, string.Format(Messages.TeamTransferLeader, employee.FullName));
        var attChanged = dto.AttendanceCode != employee.AttendanceCode;
        var check = await CheckPlacementAsync(roleCode, dto.TeamId, attChanged ? dto.AttendanceCode : null, employeeId, ct);
        if (!check.IsSuccess) return check;

        _employees.SetOriginalRowVersion(employee, dto.RowVer);
        var oldRole = employee.Role.RoleCode;
        var before = Snapshot(employee, oldRole);
        var oldTeamId = employee.TeamId;
        var teamChanged = oldTeamId != dto.TeamId;
        var identityChanged = oldRole != roleCode || teamChanged;
        if (oldRole != roleCode) employee.RoleId = await _employees.GetRoleIdAsync(roleCode, ct);
        ApplyProfile(employee, dto.FullName, dto.Gender, dto.DateOfBirth, dto.Phone, dto.StartDate);
        employee.PayType = CodeText.ToCode(dto.PayType);
        if (dto.AttendanceCode is null) employee.AttendanceCode = null;   // gán mã mới đi qua thủ tục bên dưới
        if (identityChanged) RotateStamp(employee);   // token cũ mang vai trò / tổ cũ (D29)
        var reason = teamChanged ? $"Chuyển tổ, hiệu lực {_clock.Today:dd/MM/yyyy}" : null;   // D32
        return await ApplyTeamChangeAndSaveAsync(employee, before, roleCode, dto.TeamId, oldTeamId, teamChanged,
            attChanged ? dto.AttendanceCode : null, reason, ct);
    }

    public async Task<Result> ManagerUpdateAsync(int employeeId, ManagerUpdateEmployeeDto dto, CancellationToken ct)
    {
        var employee = await _employees.GetFullAsync(employeeId, ct);
        if (employee is null || !_scope.CanSee(employee.Role.RoleCode)) return Fail.NotFound();
        if (_user.Role == Roles.Manager && _user.TeamId is int scopeTeam
            && employee.TeamId is int currentTeam && currentTeam != scopeTeam)
            return Fail.NotFound();
        if (employee.Status != RecordStatus.Active) return Result.Failure(ErrorCodes.EmployeeNotActive, Messages.EmployeeNotActive);

        // GBR-01: Quản đốc không được gán vai trò Admin / Quản đốc / Kế toán (cũng là những vai trò anh ta không nhìn thấy).
        var roleCode = Roles.ToRoleCode(dto.Role);
        if (RoleCodes.IsFloorFromRj(roleCode) && !RoleCodes.IsFloorFromRj(employee.Role.RoleCode))
            return Result.Failure(ErrorCodes.EmployeeFloorRoleWebCreateForbidden, Messages.EmployeeFloorRoleWebCreateForbidden,
                ResultKind.Validation);
        var roleChanged = roleCode != employee.Role.RoleCode;
        if (roleChanged && !(_scope.CanAssign(roleCode) && _scope.CanAssign(employee.Role.RoleCode)))
            return Result.Failure(ErrorCodes.AuthForbidden, Messages.ManagerCannotAssignRole, ResultKind.Forbidden);

        var attChanged = dto.AttendanceCode != employee.AttendanceCode;
        var check = await CheckPlacementAsync(roleCode, dto.TeamId, attChanged ? dto.AttendanceCode : null, employeeId, ct);
        if (!check.IsSuccess) return check;

        _employees.SetOriginalRowVersion(employee, dto.RowVer);
        var oldRole = employee.Role.RoleCode;
        var before = Snapshot(employee, oldRole);
        var oldTeamId = employee.TeamId;
        var teamChanged = oldTeamId != dto.TeamId;
        var identityChanged = oldRole != roleCode || teamChanged;
        if (oldRole != roleCode) employee.RoleId = await _employees.GetRoleIdAsync(roleCode, ct);
        ApplyProfile(employee, dto.FullName, dto.Gender, dto.DateOfBirth, dto.Phone, dto.StartDate);
        employee.PayType = CodeText.ToCode(dto.PayType);
        if (dto.AttendanceCode is null) employee.AttendanceCode = null;
        if (identityChanged) RotateStamp(employee);   // token cũ mang vai trò / tổ cũ (D29)
        var reason = teamChanged ? $"Chuyển tổ, hiệu lực {_clock.Today:dd/MM/yyyy}" : null;   // D32
        return await ApplyTeamChangeAndSaveAsync(employee, before, roleCode, dto.TeamId, oldTeamId, teamChanged,
            attChanged ? dto.AttendanceCode : null, reason, ct);
    }

    public async Task<Result> ResignAsync(int employeeId, ResignEmployeeDto dto, CancellationToken ct)
    {
        if (_user.Role is not (Roles.Admin or Roles.Manager))
            return Result.Failure(ErrorCodes.AuthForbidden, Messages.EmployeeAccountManageForbidden, ResultKind.Forbidden);
        if (employeeId == _user.EmployeeId) return Result.Failure(ErrorCodes.AccountCannotLockSelf, Messages.CannotActOnSelf);
        var employee = await _employees.GetFullAsync(employeeId, ct);
        if (employee is null || !_scope.CanSee(employee.Role.RoleCode)) return Fail.NotFound();
        if (employee.Status != RecordStatus.Active) return Result.Failure(ErrorCodes.EmployeeNotActive, Messages.EmployeeNotActive);
        if (dto.ResignDate < employee.StartDate)
            return Result.Failure(ErrorCodes.CommonValidation, "Ngày nghỉ không được trước ngày vào làm.", ResultKind.Validation,
                new Dictionary<string, string[]> { ["resignDate"] = new[] { "Ngày nghỉ không được trước ngày vào làm." } });
        if (dto.ResignDate > _clock.Today)
            return Result.Failure(ErrorCodes.CommonValidation, "Ngày nghỉ không được sau hôm nay.", ResultKind.Validation,
                new Dictionary<string, string[]> { ["resignDate"] = new[] { "Ngày nghỉ không được sau hôm nay." } });

        _employees.SetOriginalRowVersion(employee, dto.RowVer);

        async Task<Result> Apply()
        {
            if (employee.TeamId is int fromTeam)
            {
                var settle = await _dailyAllocations.SettleOnTeamLeaveAsync(fromTeam, [employee.EmployeeId], ct);
                if (!settle.IsSuccess) return settle;
                employee.TeamId = null;
            }

            var wasLeader = employee.Role.RoleCode is RoleCodes.TeamLeader or RoleCodes.TeamDeputy;
            var teamCode = employee.Team?.TeamCode;
            var leaderLabel = employee.Role.RoleCode == RoleCodes.TeamLeader ? "tổ trưởng" : "tổ phó";
            employee.Status = RecordStatus.Resigned;
            employee.ResignDate = dto.ResignDate;
            employee.UpdatedAt = _clock.Now;
            RotateStamp(employee);
            _audit.Add(new AuditEntry(nameof(Employee), employeeId, AuditActions.Update, new { Status = RecordStatus.Active },
                new { Status = RecordStatus.Resigned, ResignDate = dto.ResignDate }, dto.Reason.Trim()));
            await _uow.SaveChangesAsync();
            var message = wasLeader
                ? string.Format(Messages.ResignedWasLeader, teamCode, leaderLabel)
                : Messages.EmployeeResigned;
            return Result.Success(message);
        }

        if (employee.TeamId is not null)
            return await _uow.InTransactionAsync(Apply);
        return await Apply();
    }

    private async Task<Result<CreatedEmployeeDto>> CreateWithAccountAsync(
        string code, string fullName, string? gender, DateOnly? dateOfBirth, string? phone,
        string roleCode, int? teamId, string payType, DateOnly startDate, int? attendanceCode,
        string successMessage, CancellationToken ct, string? gradeCode = null)
    {
        var tempPassword = _passwords.Generate();
        var username = await AllocateUsernameAsync(fullName, ct);
        var employee = new Employee
        {
            EmployeeCode = code, FullName = fullName, Gender = gender, DateOfBirth = dateOfBirth,
            Phone = phone, RoleId = await _employees.GetRoleIdAsync(roleCode, ct), TeamId = teamId,
            PayType = payType, StartDate = startDate, Status = RecordStatus.Active, CreatedAt = _clock.Now, CurrentGradeCode = gradeCode,
            Account = new Account
            {
                Username = username,
                PasswordHash = _hasher.Hash(tempPassword), IsTemporaryPassword = true,
                SecurityStamp = Guid.NewGuid(), Status = RecordStatus.Active, CreatedAt = _clock.Now,
            },
        };

        return await _uow.InTransactionAsync(async () =>
        {
            await _employees.AddAsync(employee);
            await _uow.SaveChangesAsync();
            if (attendanceCode is int att)
                await _employees.MapAttendanceCodeAsync(att, employee.EmployeeId, _user.EmployeeId, ct);
            _audit.Add(new AuditEntry(nameof(Employee), employee.EmployeeId, AuditActions.Insert, null, Snapshot(employee, roleCode)));
            await _uow.SaveChangesAsync();
            return Result<CreatedEmployeeDto>.Success(
                new CreatedEmployeeDto(employee.EmployeeId, username, tempPassword), successMessage);
        });
    }

    /// <summary>ThaiPH → ThaiPH01 → ThaiPH02 … tối đa 99.</summary>
    private async Task<string> AllocateUsernameAsync(string fullName, CancellationToken ct)
    {
        var bas = _usernames.FromFullName(fullName);
        if (bas.Length > 48) bas = bas[..48];
        if (!await _accounts.UsernameExistsAsync(bas, ct)) return bas;
        for (var i = 1; i <= 99; i++)
        {
            var candidate = $"{bas}{i:D2}";
            if (!await _accounts.UsernameExistsAsync(candidate, ct)) return candidate;
        }
        // Hết 99 hậu tố: nối đuôi ngẫu nhiên, cắt phần gốc để tổng không quá 50 ký tự (tránh ArgumentOutOfRange → 500)
        var suffix = Guid.NewGuid().ToString("N")[..8];
        return $"{(bas.Length > 42 ? bas[..42] : bas)}{suffix}";
    }

    /// <summary>Ưu tiên mã NV trên RJ; nếu trùng / không hợp lệ thì dùng mã chấm công.</summary>
    private async Task<string?> ResolveRjEmployeeCodeAsync(RjEmployeeSnapshot snap, CancellationToken ct)
    {
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(snap.RjEmployeeCode))
        {
            var fromRj = snap.RjEmployeeCode.Trim().ToUpperInvariant();
            if (EmployeeCodePattern.IsMatch(fromRj)) candidates.Add(fromRj);
        }
        var fromAtt = snap.AttendanceCode.ToString();
        if (!candidates.Contains(fromAtt, StringComparer.Ordinal)) candidates.Add(fromAtt);

        foreach (var code in candidates)
        {
            if (!await _employees.CodeExistsAsync(code, ct)) return code;
        }
        return null;
    }

    /// <summary>Tổ hợp lệ, tổ trưởng / tổ phó đúng loại tổ và không trùng người (D31), mã chấm công chưa ai giữ.</summary>
    private async Task<Result> CheckPlacementAsync(string roleCode, int? teamId, int? attendanceCode, int? exceptEmployeeId,
        CancellationToken ct, bool checkTeam = true)
    {
        if (checkTeam && teamId is int tid)
        {
            var team = await _teams.GetByIdAsync(tid);
            if (team is null || team.Status != RecordStatus.Active) return Result.Failure(ErrorCodes.TeamNotActive, Messages.TeamNotActive);
            if (roleCode is RoleCodes.TeamLeader or RoleCodes.TeamDeputy)
            {
                if (team.TeamType == TeamTypes.Office) return Result.Failure(ErrorCodes.TeamLeaderInvalidTeam, Messages.TeamLeaderInvalidTeam);
                var holder = await _employees.FindTeamRoleHolderAsync(tid, roleCode, exceptEmployeeId, ct);
                if (holder is not null) return PositionTaken(roleCode, team.TeamCode, holder.FullName);
            }
            else if (!RoleFitsTeam(roleCode, team.TeamType))
                return Result.Failure(ErrorCodes.CommonValidation, Messages.EmployeeTeamTypeMismatch, ResultKind.Validation);
        }
        if (attendanceCode is int att && await _employees.AttendanceCodeTakenAsync(att, exceptEmployeeId, ct))
            return Result.Failure(ErrorCodes.EmployeeAttendanceCodeTaken, string.Format(Messages.EmployeeAttendanceCodeTaken, att));
        return Result.Success();
    }

    /// <summary>Công nhân không vào tổ văn phòng. Kế toán không vào tổ may. Vai trò văn phòng khác vẫn gắn được tổ sản xuất.</summary>
    private static bool RoleFitsTeam(string roleCode, string teamType) =>
        roleCode switch
        {
            RoleCodes.Worker when teamType == TeamTypes.Office => false,
            RoleCodes.Accountant when teamType == TeamTypes.Sewing => false,
            _ => true,
        };

    private async Task<Result<T>?> DuplicateEmailAsync<T>(string? email, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;
        if (!await _accounts.EmailExistsAsync(email, ct)) return null;
        return Result<T>.Failure(ErrorCodes.CommonDuplicate, Messages.EmployeeEmailDuplicate);
    }

    private static Result<T>? InvalidName<T>(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return Result<T>.Failure(ErrorCodes.CommonValidation, Messages.Required("họ tên"), ResultKind.Validation,
                new Dictionary<string, string[]> { ["fullName"] = [Messages.Required("họ tên")] });
        if (fullName.Trim().Length > 100)
            return Result<T>.Failure(ErrorCodes.CommonValidation, "Họ tên tối đa 100 ký tự.", ResultKind.Validation,
                new Dictionary<string, string[]> { ["fullName"] = ["Họ tên tối đa 100 ký tự."] });
        return null;
    }

    private static Result PositionTaken(string roleCode, string teamCode, string holderName) =>
        roleCode == RoleCodes.TeamLeader
            ? Result.Failure(ErrorCodes.TeamLeaderExists, string.Format(Messages.TeamLeaderExistsNamed, teamCode, holderName))
            : Result.Failure(ErrorCodes.TeamDeputyExists, string.Format(Messages.TeamDeputyExistsNamed, teamCode, holderName));

    /// <summary>Lưu thay đổi hồ sơ rồi mới gọi thủ tục map mã chấm công (thủ tục UPDATE Employee làm đổi RowVer, D30).</summary>
    /// <summary>DEV-KH-10-3: nếu đổi tổ may thì chốt/thu hồi sản lượng tổ cũ trước, rồi mới gán TeamId mới.</summary>
    private async Task<Result> ApplyTeamChangeAndSaveAsync(Employee employee, object before, string roleCode, int? newTeamId,
        int? oldTeamId, bool teamChanged, int? mapCode, string? reason, CancellationToken ct)
    {
        return await _uow.InTransactionAsync(async () =>
        {
            if (teamChanged && oldTeamId is int from)
            {
                var settle = await _dailyAllocations.SettleOnTeamLeaveAsync(from, [employee.EmployeeId], ct);
                if (!settle.IsSuccess) return settle;
            }
            employee.TeamId = newTeamId;
            employee.UpdatedAt = _clock.Now;
            _audit.Add(new AuditEntry(nameof(Employee), employee.EmployeeId, AuditActions.Update, before, Snapshot(employee, roleCode), reason));
            await _uow.SaveChangesAsync();
            if (mapCode is int att) await _employees.MapAttendanceCodeAsync(att, employee.EmployeeId, _user.EmployeeId, ct);
            return Result.Success(Messages.Saved);
        });
    }

    private async Task<Result> SaveAndMapAsync(Employee employee, object before, string roleCode, int? mapCode, string? reason,
        CancellationToken ct)
    {
        employee.UpdatedAt = _clock.Now;
        return await _uow.InTransactionAsync(async () =>
        {
            _audit.Add(new AuditEntry(nameof(Employee), employee.EmployeeId, AuditActions.Update, before, Snapshot(employee, roleCode), reason));
            await _uow.SaveChangesAsync();
            if (mapCode is int att) await _employees.MapAttendanceCodeAsync(att, employee.EmployeeId, _user.EmployeeId, ct);
            return Result.Success(Messages.Saved);
        });
    }

    private static void ApplyProfile(Employee e, string fullName, string? gender, DateOnly? dob, string? phone, DateOnly startDate)
    {
        e.FullName = fullName.Trim();
        e.Gender = gender;
        e.DateOfBirth = dob;
        e.Phone = Clean(phone);
        e.StartDate = startDate;
    }

    private static void RotateStamp(Employee e)
    {
        if (e.Account is not null) e.Account.SecurityStamp = Guid.NewGuid();
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Result<T> BadFilter<T>(string field) => Result<T>.Failure(ErrorCodes.CommonValidation, "Dữ liệu không hợp lệ.",
        ResultKind.Validation, new Dictionary<string, string[]> { [field] = new[] { "Giá trị không hợp lệ." } });

    /// <summary>Không chứa gì của tài khoản (mật khẩu, hash).</summary>
    private static object Snapshot(Employee e, string roleCode) => new
    {
        e.EmployeeCode, e.FullName, e.Gender, e.DateOfBirth, e.Phone, RoleCode = roleCode, e.TeamId, e.PayType,
        e.StartDate, e.AttendanceCode, e.Status, e.CurrentGradeCode,
    };
}
