using FluentValidation;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Domain.Constants;

namespace NX_MTD.Application.Validators;

internal static class HrRules
{
    public static readonly string[] PayTypes = { "PieceRate", "Daily", "Monthly" };
    public static readonly string[] TeamTypeNames = { "Cutting", "Sewing", "Office" };
    public static readonly string[] Positions = { TeamPositions.Leader, TeamPositions.Deputy };

    public static bool IsKnownRole(string role) => Roles.IsKnown(role);
    /// <summary>Chỉ tổ trưởng / tổ phó bắt buộc có tổ; công nhân có thể chưa thuộc tổ nào, thêm vào tổ ở màn Tổ.</summary>
    public static bool NeedsTeam(string role) => role is Roles.TeamLeader or Roles.TeamDeputy;
}

public sealed class ChangePasswordDtoValidator : AbstractValidator<ChangePasswordDto>
{
    public ChangePasswordDtoValidator()
    {
        RuleFor(x => x.NewPassword).NotEmpty().WithMessage(Messages.Required("mật khẩu mới"))
            .MaximumLength(TextLimits.Password).WithMessage($"Mật khẩu tối đa {TextLimits.Password} ký tự.");
        RuleFor(x => x.ConfirmPassword).NotEmpty().WithMessage(Messages.Required("mật khẩu nhập lại"))
            .Equal(x => x.NewPassword).WithMessage(Messages.PasswordMismatch);   // MSG05
    }
}

public sealed class UpdateProfileDtoValidator : AbstractValidator<UpdateProfileDto>
{
    public UpdateProfileDtoValidator()
    {
        RuleFor(x => x.DateOfBirth).LessThan(DateOnly.FromDateTime(DateTime.Today)).When(x => x.DateOfBirth is not null);
        RuleFor(x => x.Phone).MustBePhone().When(x => !string.IsNullOrWhiteSpace(x.Phone));
    }
}

public sealed class CreateEmployeeDtoValidator : AbstractValidator<CreateEmployeeDto>
{
    public CreateEmployeeDtoValidator()
    {
        RuleFor(x => x.EmployeeCode).NotEmpty().WithMessage(Messages.Required("mã nhân viên")).MaximumLength(20)
            .Must(c => System.Text.RegularExpressions.Regex.IsMatch(c.Trim(), "^[A-Za-z0-9._-]+$"))
            .WithMessage("Mã nhân viên chỉ gồm chữ, số và . _ -");
        RuleFor(x => x.FullName).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(Messages.Required("họ tên")).MaximumLength(100)
            .MustBePersonName();
        RuleFor(x => x.Gender).Must(g => g is "M" or "F").When(x => x.Gender is not null).WithMessage("Giới tính chỉ nhận M hoặc F.");
        RuleFor(x => x.DateOfBirth).LessThan(DateOnly.FromDateTime(DateTime.Today)).When(x => x.DateOfBirth is not null);
        RuleFor(x => x.Phone).MustBePhone().When(x => !string.IsNullOrWhiteSpace(x.Phone));
        // Cascade Stop: vai trò lạ báo "không hợp lệ" ngay, không đi tiếp xuống ToRoleCode (sẽ ném ngoại lệ).
        // Không dùng .When(IsKnownRole) ở cuối chuỗi: nó áp dụng cho cả rule IsKnownRole và làm mất lỗi này.
        RuleFor(x => x.Role).Cascade(CascadeMode.Stop)
            .Must(HrRules.IsKnownRole).WithMessage("Vai trò không hợp lệ.")
            .Must(r => RoleCodes.IsOfficeCreatable(Roles.ToRoleCode(r))).WithMessage(Messages.EmployeeFloorRoleWebCreateForbidden);
        RuleFor(x => x.StartDate).NotEmpty().WithMessage(Messages.Required("ngày vào làm"));
        RuleFor(x => x.PayType).Must(HrRules.PayTypes.Contains).WithMessage("Kiểu lương không hợp lệ.");
        RuleFor(x => x.AttendanceCode).InclusiveBetween(1, 99_999_999).When(x => x.AttendanceCode is not null);
        RuleFor(x => x.TeamId).NotNull().When(x => HrRules.NeedsTeam(x.Role)).WithMessage(Messages.Required("tổ"));
        RuleFor(x => x.Email).MustBeEmail().When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}

public sealed class ImportEmployeeFromRjDtoValidator : AbstractValidator<ImportEmployeeFromRjDto>
{
    public ImportEmployeeFromRjDtoValidator()
    {
        RuleFor(x => x.AttendanceCode).InclusiveBetween(1, 99_999_999);
        RuleFor(x => x.PayType).Must(HrRules.PayTypes.Contains).When(x => !string.IsNullOrWhiteSpace(x.PayType))
            .WithMessage("Kiểu lương không hợp lệ.");
        RuleFor(x => x.GradeCode).Must(c => GradeCodes.IsWellFormed(c?.Trim().ToUpperInvariant()))
            .When(x => !string.IsNullOrWhiteSpace(x.GradeCode)).WithMessage(Messages.GradeCodeMalformed);
    }
}

public sealed class AdminUpdateEmployeeDtoValidator : AbstractValidator<AdminUpdateEmployeeDto>
{
    public AdminUpdateEmployeeDtoValidator()
    {
        RuleFor(x => x.FullName).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(Messages.Required("họ tên")).MaximumLength(100)
            .MustBePersonName();
        RuleFor(x => x.Gender).Must(g => g is "M" or "F").When(x => x.Gender is not null).WithMessage("Giới tính chỉ nhận M hoặc F.");
        RuleFor(x => x.Phone).MustBePhone().When(x => !string.IsNullOrWhiteSpace(x.Phone));
        RuleFor(x => x.Role).Must(HrRules.IsKnownRole).WithMessage("Vai trò không hợp lệ.");
        RuleFor(x => x.PayType).Must(HrRules.PayTypes.Contains).WithMessage("Kiểu lương không hợp lệ.");
        RuleFor(x => x.AttendanceCode).InclusiveBetween(1, 99_999_999).When(x => x.AttendanceCode is not null);
        RuleFor(x => x.TeamId).NotNull().When(x => HrRules.NeedsTeam(x.Role)).WithMessage(Messages.Required("tổ"));
        RuleFor(x => x.RowVer).NotEmpty();
    }
}

public sealed class ManagerUpdateEmployeeDtoValidator : AbstractValidator<ManagerUpdateEmployeeDto>
{
    public ManagerUpdateEmployeeDtoValidator()
    {
        RuleFor(x => x.FullName).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(Messages.Required("họ tên")).MaximumLength(100)
            .MustBePersonName();
        RuleFor(x => x.Gender).Must(g => g is "M" or "F").When(x => x.Gender is not null).WithMessage("Giới tính chỉ nhận M hoặc F.");
        RuleFor(x => x.Phone).MustBePhone().When(x => !string.IsNullOrWhiteSpace(x.Phone));
        RuleFor(x => x.Role).Must(HrRules.IsKnownRole).WithMessage("Vai trò không hợp lệ.");
        RuleFor(x => x.PayType).Must(HrRules.PayTypes.Contains).WithMessage("Kiểu lương không hợp lệ.");
        RuleFor(x => x.TeamId).NotNull().When(x => HrRules.NeedsTeam(x.Role)).WithMessage(Messages.Required("tổ"));
        RuleFor(x => x.AttendanceCode).InclusiveBetween(1, 99_999_999).When(x => x.AttendanceCode is not null);
        RuleFor(x => x.RowVer).NotEmpty();
    }
}

public sealed class ResignEmployeeDtoValidator : AbstractValidator<ResignEmployeeDto>
{
    public ResignEmployeeDtoValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().WithMessage(Messages.ReasonRequired).MaximumLength(TextLimits.Reason);   // MSG09
        RuleFor(x => x.RowVer).NotEmpty();
    }
}

public sealed class LockAccountDtoValidator : AbstractValidator<LockAccountDto>
{
    public LockAccountDtoValidator() =>
        RuleFor(x => x.Reason).NotEmpty().WithMessage(Messages.ReasonRequired).MaximumLength(300);   // MSG09
}

public sealed class SaveTeamDtoValidator : AbstractValidator<SaveTeamDto>
{
    public SaveTeamDtoValidator()
    {
        RuleFor(x => x.TeamCode).NotEmpty().WithMessage(Messages.Required("mã tổ")).MaximumLength(20)
            .Must(c => System.Text.RegularExpressions.Regex.IsMatch(c.Trim(), "^[A-Za-z0-9._-]+$"))
            .WithMessage("Mã tổ chỉ gồm chữ, số và . _ -");
        RuleFor(x => x.TeamType).Must(HrRules.TeamTypeNames.Contains).WithMessage("Loại tổ không hợp lệ.");
    }
}

public sealed class TransferMembersDtoValidator : AbstractValidator<TransferMembersDto>
{
    public TransferMembersDtoValidator()
    {
        RuleFor(x => x.EmployeeIds).NotEmpty().Must(l => l.Count <= 200).WithMessage("Tối đa 200 nhân viên.")
            .Must(l => l.Distinct().Count() == l.Count).WithMessage("Danh sách nhân viên bị trùng.");
        RuleFor(x => x.EffectiveDate).NotEmpty().WithMessage(Messages.Required("ngày hiệu lực"));
        RuleFor(x => x.Reason).MaximumLength(TextLimits.Reason);
    }
}

public sealed class TeamMembersDtoValidator : AbstractValidator<TeamMembersDto>
{
    public TeamMembersDtoValidator()
    {
        RuleFor(x => x.EmployeeIds).NotEmpty().Must(l => l.Count <= 200).WithMessage("Tối đa 200 nhân viên.")
            .Must(l => l.Distinct().Count() == l.Count).WithMessage("Danh sách nhân viên bị trùng.");
        RuleFor(x => x.Reason).MaximumLength(TextLimits.Reason);
    }
}

public sealed class DismissDtoValidator : AbstractValidator<DismissDto>
{
    public DismissDtoValidator() => RuleFor(x => x.EmployeeId).GreaterThan(0);
}

public sealed class AppointDtoValidator : AbstractValidator<AppointDto>
{
    public AppointDtoValidator()
    {
        RuleFor(x => x.EmployeeId).GreaterThan(0);
        RuleFor(x => x.Position).Must(HrRules.Positions.Contains).WithMessage("Chức vụ chỉ nhận Leader hoặc Deputy.");
    }
}

public sealed class EmployeeQueryValidator : PageQueryValidatorBase<EmployeeQuery> { }
