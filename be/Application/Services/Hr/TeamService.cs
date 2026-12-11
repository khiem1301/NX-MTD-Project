using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Application.Validators;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>UC18: quản lý tổ (Admin + Quản đốc). Chuyển tổ và bổ nhiệm tổ trưởng / tổ phó.</summary>
public sealed class TeamService : ITeamService
{
    private const int MaxLogLength = 500;   // AuditLog.Reason / Summary

    private readonly ITeamRepository _teams;
    private readonly IEmployeeRepository _employees;
    private readonly IAuditLogService _audit;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly EmployeeScope _scope;
    private readonly IDailyWorkAllocationService _dailyAllocations;

    private readonly IAppLock _locks;

    public TeamService(ITeamRepository teams, IEmployeeRepository employees, IAuditLogService audit, IUnitOfWork uow,
        IClock clock, EmployeeScope scope, IDailyWorkAllocationService dailyAllocations, IAppLock locks)
    {
        _locks = locks;
        _teams = teams; _employees = employees; _audit = audit; _uow = uow; _clock = clock; _scope = scope;
        _dailyAllocations = dailyAllocations;
    }

    /// <summary>Danh sách tổ (không lọc loại). Lọc theo query <c>type</c> dùng overload <see cref="ListAsync(bool, string?, CancellationToken)"/>.</summary>
    public async Task<Result<IReadOnlyList<TeamListItemDto>>> ListAsync(bool includeDiscontinued, CancellationToken ct)
        => Result<IReadOnlyList<TeamListItemDto>>.Success(await LoadTeamsAsync(includeDiscontinued, ct));

    public async Task<Result<IReadOnlyList<TeamListItemDto>>> ListAsync(bool includeDiscontinued, string? type, CancellationToken ct)
    {
        var rows = await LoadTeamsAsync(includeDiscontinued, ct);
        if (string.IsNullOrWhiteSpace(type))
            return Result<IReadOnlyList<TeamListItemDto>>.Success(rows);
        var wanted = CanonicalTeamType(type);
        if (wanted is null)
            return InvalidList("type", "Loại tổ không hợp lệ.");
        return Result<IReadOnlyList<TeamListItemDto>>.Success(
            rows.Where(t => CanonicalTeamType(t.TeamType) == wanted).ToList());
    }

    public async Task<Result<TeamDetailDto>> GetAsync(int teamId, CancellationToken ct)
    {
        var detail = await _teams.GetDetailAsync(teamId, _scope.HiddenRoleCodes, ct);
        if (detail is null) return Fail.NotFound<TeamDetailDto>();
        var history = await _audit.GetHistoryAsync(nameof(Team), teamId, ct);
        return Result<TeamDetailDto>.Success(detail with { History = history });
    }

    public async Task<Result<int>> CreateAsync(SaveTeamDto dto, CancellationToken ct)
    {
        var invalid = ValidateTeam(dto);
        if (invalid is not null) return Fail.As<int>(invalid);
        var duplicate = await CheckDuplicateAsync(dto, null, ct);
        if (duplicate is not null) return Fail.As<int>(duplicate);
        var team = new Team
        {
            TeamCode = dto.TeamCode.Trim().ToUpperInvariant(),
            TeamType = CodeText.ToCode(dto.TeamType), Status = RecordStatus.Active, CreatedAt = _clock.Now,
        };
        return await _uow.InTransactionAsync(async () =>   // D17: log cần TeamId
        {
            await _teams.AddAsync(team);
            await _uow.SaveChangesAsync();
            _audit.Add(new AuditEntry(nameof(Team), team.TeamId, AuditActions.Insert, null, Snapshot(team)));
            await _uow.SaveChangesAsync();
            return Result<int>.Success(team.TeamId, Messages.Saved);
        });
    }

    public async Task<Result> UpdateAsync(int teamId, SaveTeamDto dto, CancellationToken ct)
    {
        var invalid = ValidateTeam(dto);
        if (invalid is not null) return invalid;
        var team = await _teams.GetByIdAsync(teamId);
        if (team is null) return Fail.NotFound();
        var duplicate = await CheckDuplicateAsync(dto, teamId, ct);
        if (duplicate is not null) return duplicate;

        var newType = CodeText.ToCode(dto.TeamType);
        if (newType != team.TeamType)
        {
            var members = await _teams.CountActiveMembersAsync(teamId, ct);
            if (members > 0)
                return Result.Failure(ErrorCodes.TeamHasActiveMembers, string.Format(Messages.TeamHasActiveMembers, members));
        }
        var before = Snapshot(team);
        team.TeamCode = dto.TeamCode.Trim().ToUpperInvariant();
        team.TeamType = newType;
        _audit.Add(new AuditEntry(nameof(Team), teamId, AuditActions.Update, before, Snapshot(team)));
        await _uow.SaveChangesAsync();
        return Result.Success(Messages.Saved);
    }

    public async Task<Result> DiscontinueAsync(int teamId, CancellationToken ct)
    {
        var team = await _teams.GetByIdAsync(teamId);
        if (team is null) return Fail.NotFound();
        if (team.Status != RecordStatus.Active) return Result.Failure(ErrorCodes.TeamNotActive, Messages.TeamNotActive);
        var members = await _teams.CountActiveMembersAsync(teamId, ct);
        if (members > 0) return Result.Failure(ErrorCodes.TeamHasActiveMembers, string.Format(Messages.TeamHasActiveMembers, members));

        team.Status = RecordStatus.Discontinued;
        _audit.Add(new AuditEntry(nameof(Team), teamId, AuditActions.Update, new { Status = RecordStatus.Active }, new { team.Status }));
        await _uow.SaveChangesAsync();
        return Result.Success(Messages.Saved);
    }

    /// <summary>Gọi lại khi tổ đã ACTIVE không lỗi, không đổi gì.</summary>
    public async Task<Result> ReactivateAsync(int teamId, CancellationToken ct)
    {
        var team = await _teams.GetByIdAsync(teamId);
        if (team is null) return Fail.NotFound();
        if (team.Status == RecordStatus.Active) return Result.Success(Messages.Saved);

        team.Status = RecordStatus.Active;
        _audit.Add(new AuditEntry(nameof(Team), teamId, AuditActions.Update, new { Status = RecordStatus.Discontinued }, new { team.Status }));
        await _uow.SaveChangesAsync();
        return Result.Success(Messages.Saved);
    }

    /// <summary>
    /// D32 / DEV-KH-10-1: ngày hiệu lực ≤ hôm nay; TeamId đổi ngay, ngày ghi trong AuditLog.
    /// DEV-KH-10-3: trước khi đổi tổ may, chốt sản lượng đã báo và thu hồi phần chưa làm xong ở tổ cũ.
    /// </summary>
    public async Task<Result> TransferInAsync(int targetTeamId, TransferMembersDto dto, CancellationToken ct)
    {
        var idsError = ValidateMemberIds(dto.EmployeeIds);
        if (idsError is not null) return idsError;
        if (dto.EffectiveDate > _clock.Today)
            return Result.Failure(ErrorCodes.TeamTransferFutureDate, Messages.TeamTransferFutureDate, ResultKind.Validation);
        var team = await _teams.GetByIdAsync(targetTeamId);
        if (team is null) return Fail.NotFound();
        if (team.Status != RecordStatus.Active) return Result.Failure(ErrorCodes.TeamNotActive, Messages.TeamNotActive);

        var people = await _employees.GetActiveByIdsAsync(dto.EmployeeIds.ToList(), ct);
        if (people.Count != dto.EmployeeIds.Count || people.Any(p => !_scope.CanSee(p.Role.RoleCode))) return Fail.NotFound();
        var leader = people.FirstOrDefault(p => p.Role.RoleCode is RoleCodes.TeamLeader or RoleCodes.TeamDeputy);
        if (leader is not null)
            return Result.Failure(ErrorCodes.TeamTransferLeader, string.Format(Messages.TeamTransferLeader, leader.FullName));
        var early = people.FirstOrDefault(p => dto.EffectiveDate < p.StartDate);
        if (early is not null)
            return Result.Failure(ErrorCodes.CommonValidation, $"Ngày hiệu lực không được trước ngày vào làm của {early.FullName} ({early.StartDate:dd/MM/yyyy}).",
                ResultKind.Validation);

        var moving = people.Where(p => p.TeamId != targetTeamId).ToList();
        return await _uow.InTransactionAsync(async () =>
        {
            var settledSewing = false;
            foreach (var group in moving.Where(p => p.TeamId is not null).GroupBy(p => p.TeamId!.Value))
            {
                var oldTeam = await _teams.GetByIdAsync(group.Key);
                var settle = await _dailyAllocations.SettleOnTeamLeaveAsync(group.Key, group.Select(p => p.EmployeeId).ToList(), ct);
                if (!settle.IsSuccess) return settle;
                if (oldTeam?.TeamType == TeamTypes.Sewing) settledSewing = true;
            }

            var oldTeams = moving.ToDictionary(p => p.EmployeeId, p => p.TeamId);
            var reason = $"Chuyển tổ, hiệu lực {dto.EffectiveDate:dd/MM/yyyy}. {dto.Reason?.Trim()}".Trim();
            foreach (var person in moving)
            {
                var oldTeam = person.TeamId;
                person.TeamId = targetTeamId;
                person.UpdatedAt = _clock.Now;
                if (person.Account is not null) person.Account.SecurityStamp = Guid.NewGuid();
                _audit.Add(new AuditEntry(nameof(Employee), person.EmployeeId, AuditActions.Update,
                    new { TeamId = oldTeam }, new { TeamId = targetTeamId }, reason));
            }
            LogTransfer(team, moving, oldTeams, dto.EffectiveDate);
            await _uow.SaveChangesAsync();
            var message = string.Format(Messages.TeamTransferred, moving.Count);
            if (settledSewing) message += Messages.TeamTransferSettledSuffix;
            return Result.Success(message);
        });
    }

    /// <summary>D31, D33: người đang giữ chức chuyển về Công nhân (giữ kiểu lương); hạ trước, lưu, rồi mới nâng để trigger không thấy 2 người.</summary>
    public async Task<Result> AppointAsync(int teamId, AppointDto dto, CancellationToken ct)
    {
        var team = await _teams.GetByIdAsync(teamId);
        if (team is null) return Fail.NotFound();
        if (team.Status != RecordStatus.Active || team.TeamType == TeamTypes.Office)
            return Result.Failure(ErrorCodes.TeamLeaderInvalidTeam, Messages.TeamLeaderInvalidTeam);
        var person = await _employees.GetFullAsync(dto.EmployeeId, ct);
        if (person is null || person.TeamId != teamId || person.Status != RecordStatus.Active || !_scope.CanSee(person.Role.RoleCode))
            return Result.Failure(ErrorCodes.TeamMemberNotInTeam, Messages.TeamMemberNotInTeam);
        if (person.Role.RoleCode is not (RoleCodes.Worker or RoleCodes.TeamLeader or RoleCodes.TeamDeputy))
            return Result.Failure(ErrorCodes.TeamMemberNotInTeam, Messages.TeamAppointInvalidRole);

        var roleCode = dto.Position == TeamPositions.Leader ? RoleCodes.TeamLeader : RoleCodes.TeamDeputy;
        if (person.Role.RoleCode == roleCode) return Result.Success(Messages.TeamAppointed);

        var holder = await _employees.FindTeamRoleHolderAsync(teamId, roleCode, person.EmployeeId, ct);
        var workerRoleId = await _employees.GetRoleIdAsync(RoleCodes.Worker, ct);
        var newRoleId = await _employees.GetRoleIdAsync(roleCode, ct);
        var label = dto.Position == TeamPositions.Leader ? "tổ trưởng" : "tổ phó";

        return await _uow.InTransactionAsync(async () =>
        {
            // Hai lần bổ nhiệm cùng lúc: xếp hàng theo tổ; người giữ chức đã đổi so với lúc đọc thì người đến sau phải tải lại.
            await _locks.AcquireAsync($"team-appoint:{teamId}", ct);
            var currentHolder = await _employees.FindTeamRoleHolderAsync(teamId, roleCode, person.EmployeeId, ct);
            if (currentHolder?.EmployeeId != holder?.EmployeeId)
                return Result.Failure(ErrorCodes.CommonConcurrencyConflict, Messages.ConcurrencyConflict);

            if (holder is not null)
            {
                ChangeRole(holder, workerRoleId, roleCode, RoleCodes.Worker, "Thôi giữ chức do bổ nhiệm người khác");
                await _uow.SaveChangesAsync();
            }
            ChangeRole(person, newRoleId, person.Role.RoleCode, roleCode, $"Bổ nhiệm {label} tổ {team.TeamCode}");
            LogTeam(teamId, holder is null
                ? $"Bổ nhiệm {person.FullName} làm {label}"
                : $"Bổ nhiệm {person.FullName} làm {label}, {holder.FullName} về Công nhân");
            await _uow.SaveChangesAsync();
            return Result.Success(Messages.TeamAppointed);
        });
    }

    /// <summary>Thôi giữ chức: người đó về Công nhân (giữ kiểu lương), vẫn ở lại tổ.</summary>
    public async Task<Result> DismissAsync(int teamId, DismissDto dto, CancellationToken ct)
    {
        var team = await _teams.GetByIdAsync(teamId);
        if (team is null) return Fail.NotFound();
        var person = await _employees.GetFullAsync(dto.EmployeeId, ct);
        if (person is null) return Fail.NotFound();
        if (person.TeamId != teamId || person.Status != RecordStatus.Active || !_scope.CanSee(person.Role.RoleCode))
            return Result.Failure(ErrorCodes.TeamMemberNotInTeam, Messages.TeamMemberNotInTeam);
        var oldCode = person.Role.RoleCode;
        if (oldCode is not (RoleCodes.TeamLeader or RoleCodes.TeamDeputy))
            return Result.Failure(ErrorCodes.TeamDismissInvalidRole, Messages.TeamDismissInvalidRole);

        var label = oldCode == RoleCodes.TeamLeader ? "tổ trưởng" : "tổ phó";
        ChangeRole(person, await _employees.GetRoleIdAsync(RoleCodes.Worker, ct), oldCode, RoleCodes.Worker,
            $"Thôi giữ chức {label} tổ {team.TeamCode}");
        LogTeam(teamId, $"{person.FullName} thôi giữ chức {label}, về Công nhân");
        await _uow.SaveChangesAsync();
        return Result.Success(Messages.TeamDismissed);
    }

    public async Task<Result<IReadOnlyList<EmployeeLookupDto>>> CandidatesAsync(CancellationToken ct)
        => Result<IReadOnlyList<EmployeeLookupDto>>.Success(
            await _employees.LookupUnassignedAsync(_scope.HiddenRoleCodes, ct));

    public async Task<Result<IReadOnlyList<EmployeeLookupDto>>> CandidatesAsync(int teamId, CancellationToken ct)
    {
        if (await _teams.GetByIdAsync(teamId) is null)
            return Fail.NotFound<IReadOnlyList<EmployeeLookupDto>>();
        return Result<IReadOnlyList<EmployeeLookupDto>>.Success(
            await _employees.LookupUnassignedAsync(_scope.HiddenRoleCodes, ct));
    }

    /// <summary>Thêm nhân viên chưa thuộc tổ nào vào tổ. Người đang ở tổ khác phải dùng chuyển tổ để có ngày hiệu lực.</summary>
    public async Task<Result> AddMembersAsync(int teamId, TeamMembersDto dto, CancellationToken ct)
    {
        var idsError = ValidateMemberIds(dto.EmployeeIds);
        if (idsError is not null) return idsError;
        var team = await _teams.GetByIdAsync(teamId);
        if (team is null) return Fail.NotFound();
        if (team.Status != RecordStatus.Active) return Result.Failure(ErrorCodes.TeamNotActive, Messages.TeamNotActive);
        var people = await _employees.GetActiveByIdsAsync(dto.EmployeeIds.ToList(), ct);
        if (people.Count != dto.EmployeeIds.Count || people.Any(p => !_scope.CanSee(p.Role.RoleCode))) return Fail.NotFound();
        var taken = people.FirstOrDefault(p => p.TeamId is not null);
        if (taken is not null)
            return Result.Failure(ErrorCodes.TeamMemberHasTeam, string.Format(Messages.TeamMemberHasTeam, taken.FullName));

        SetTeam(people, null, teamId, $"Thêm vào tổ {team.TeamCode}. {dto.Reason?.Trim()}".Trim());
        LogTeam(teamId, $"Thêm vào tổ: {Names(people)}. {dto.Reason?.Trim()}".Trim());
        await _uow.SaveChangesAsync();
        return Result.Success(string.Format(Messages.TeamMembersAdded, people.Count));
    }

    /// <summary>Loại khỏi tổ: TeamId về null, người đó chờ được thêm vào tổ khác. Tổ trưởng / tổ phó phải thôi giữ chức trước.</summary>
    public async Task<Result> RemoveMembersAsync(int teamId, TeamMembersDto dto, CancellationToken ct)
    {
        var idsError = ValidateMemberIds(dto.EmployeeIds);
        if (idsError is not null) return idsError;
        var team = await _teams.GetByIdAsync(teamId);
        if (team is null) return Fail.NotFound();
        var people = await _employees.GetActiveByIdsAsync(dto.EmployeeIds.ToList(), ct);
        if (people.Count != dto.EmployeeIds.Count || people.Any(p => !_scope.CanSee(p.Role.RoleCode))) return Fail.NotFound();
        if (people.Any(p => p.TeamId != teamId)) return Result.Failure(ErrorCodes.TeamMemberNotInTeam, Messages.TeamMemberNotInTeam);
        var leader = people.FirstOrDefault(p => p.Role.RoleCode is RoleCodes.TeamLeader or RoleCodes.TeamDeputy);
        if (leader is not null)
            return Result.Failure(ErrorCodes.TeamRemoveLeader, string.Format(Messages.TeamRemoveLeader, leader.FullName));

        return await _uow.InTransactionAsync(async () =>
        {
            var settle = await _dailyAllocations.SettleOnTeamLeaveAsync(teamId, people.Select(p => p.EmployeeId).ToList(), ct);
            if (!settle.IsSuccess) return settle;

            SetTeam(people, teamId, null, $"Loại khỏi tổ {team.TeamCode}. {dto.Reason?.Trim()}".Trim());
            LogTeam(teamId, $"Loại khỏi tổ: {Names(people)}. {dto.Reason?.Trim()}".Trim());
            await _uow.SaveChangesAsync();
            var message = string.Format(Messages.TeamMembersRemoved, people.Count);
            if (team.TeamType == TeamTypes.Sewing) message += Messages.TeamTransferSettledSuffix;
            return Result.Success(message);
        });
    }

    /// <summary>Lịch sử của tổ (tab Lịch sử): thành viên đổi, bổ nhiệm, thôi giữ chức. Lịch sử từng người nằm ở bản ghi Employee.</summary>
    private void LogTeam(int teamId, string text)
    {
        var shown = text.Length <= MaxLogLength ? text : text[..(MaxLogLength - 1)] + "…";
        _audit.Add(new AuditEntry(nameof(Team), teamId, AuditActions.Update, null, null, null, shown));
    }

    private static string Names(IEnumerable<Employee> people) => string.Join(", ", people.Select(p => p.FullName));

    /// <summary>Tổ nhận ghi người chuyển đến; mỗi tổ cũ ghi người chuyển đi.</summary>
    private void LogTransfer(Team target, List<Employee> moved, Dictionary<int, int?> oldTeams, DateOnly effectiveDate)
    {
        if (moved.Count == 0) return;
        LogTeam(target.TeamId, $"Nhận chuyển đến: {Names(moved)} (hiệu lực {effectiveDate:dd/MM/yyyy})");
        foreach (var group in moved.Where(p => oldTeams[p.EmployeeId] is not null).GroupBy(p => oldTeams[p.EmployeeId]!.Value))
            LogTeam(group.Key, $"Chuyển sang tổ {target.TeamCode}: {Names(group)} (hiệu lực {effectiveDate:dd/MM/yyyy})");
    }

    private void SetTeam(IEnumerable<Employee> people, int? from, int? to, string reason)
    {
        foreach (var person in people)
        {
            person.TeamId = to;
            person.UpdatedAt = _clock.Now;
            if (person.Account is not null) person.Account.SecurityStamp = Guid.NewGuid();
            _audit.Add(new AuditEntry(nameof(Employee), person.EmployeeId, AuditActions.Update,
                new { TeamId = from }, new { TeamId = to }, reason));
        }
    }

    private void ChangeRole(Employee e, int newRoleId, string oldCode, string newCode, string reason)
    {
        e.RoleId = newRoleId;
        e.UpdatedAt = _clock.Now;
        if (e.Account is not null) e.Account.SecurityStamp = Guid.NewGuid();
        _audit.Add(new AuditEntry(nameof(Employee), e.EmployeeId, AuditActions.Update,
            new { RoleCode = oldCode }, new { RoleCode = newCode }, reason));
    }

    private async Task<List<TeamListItemDto>> LoadTeamsAsync(bool includeDiscontinued, CancellationToken ct)
    {
        var rows = await _teams.ListAsync(includeDiscontinued, ct);
        return rows is null ? [] : rows.ToList();
    }

    private static string? CanonicalTeamType(string? type)
    {
        if (string.IsNullOrWhiteSpace(type)) return null;
        var match = HrRules.TeamTypeNames.FirstOrDefault(n => n.Equals(type.Trim(), StringComparison.OrdinalIgnoreCase));
        if (match is not null) return match;
        var pascal = CodeText.ToPascal(type.Trim());
        return HrRules.TeamTypeNames.FirstOrDefault(n => n.Equals(pascal, StringComparison.OrdinalIgnoreCase));
    }

    private static Result? ValidateTeam(SaveTeamDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.TeamCode) || dto.TeamCode.Trim().Length > 100)
            return Invalid("teamCode", string.IsNullOrWhiteSpace(dto.TeamCode) ? Messages.Required("mã tổ") : "Mã tổ tối đa 100 ký tự.");
        if (CanonicalTeamType(dto.TeamType) is null)
            return Invalid("teamType", "Loại tổ không hợp lệ.");
        return null;
    }

    private static Result? ValidateMemberIds(IReadOnlyList<int>? ids)
    {
        if (ids is null || ids.Count == 0)
            return Invalid("employeeIds", "Danh sách nhân viên không được trống.");
        if (ids.Distinct().Count() != ids.Count)
            return Invalid("employeeIds", "Danh sách nhân viên bị trùng.");
        return null;
    }

    private static Result Invalid(string field, string message) =>
        Result.Failure(ErrorCodes.CommonValidation, message, ResultKind.Validation,
            new Dictionary<string, string[]> { [field] = [message] });

    private static Result<IReadOnlyList<TeamListItemDto>> InvalidList(string field, string message) =>
        Result<IReadOnlyList<TeamListItemDto>>.Failure(ErrorCodes.CommonValidation, message, ResultKind.Validation,
            new Dictionary<string, string[]> { [field] = [message] });

    private async Task<Result?> CheckDuplicateAsync(SaveTeamDto dto, int? exceptId, CancellationToken ct)
    {
        if (await _teams.CodeExistsAsync(dto.TeamCode.Trim().ToUpperInvariant(), exceptId, ct))
            return Result.Failure(ErrorCodes.TeamCodeDuplicate, Messages.TeamCodeDuplicate);
        return null;
    }

    private static object Snapshot(Team t) => new { t.TeamCode, t.TeamType, t.Status };
}
