using FluentValidation;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;

namespace NX_MTD.Application.Validators;

public sealed class SkillFactorsDtoValidator : AbstractValidator<SkillFactorsDto>
{
    public SkillFactorsDtoValidator()
    {
        // DEV-ALL-217: bậc liên tiếp 1, 2, 3... (không trùng, không hở số).
        RuleFor(x => x.Factors).NotEmpty().WithMessage(Messages.SkillFactorRequired)
            .Must(f => f is null || f.Select(i => (int)i.SkillLevel).Order().SequenceEqual(Enumerable.Range(1, f.Count)))
            .WithMessage(Messages.SkillFactorNotSequential);
        RuleForEach(x => x.Factors).ChildRules(item =>
        {
            item.RuleFor(i => i.SkillLevel)
                .InclusiveBetween((byte)OperationLimits.MinSkillLevel, (byte)OperationLimits.MaxSkillLevel)
                .WithMessage(Messages.OperationImportSkillRange);
            item.RuleFor(i => i.Factor).GreaterThan(0).WithMessage(Messages.SkillFactorInvalid)
                .LessThanOrEqualTo(OperationLimits.MaxSkillFactor).WithMessage(Messages.SkillFactorInvalid)
                .Must(v => decimal.Round(v, OperationLimits.SkillFactorDecimals) == v).WithMessage(Messages.SkillFactorInvalid);
        });
    }
}
