using FluentValidation;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Domain.Constants;

namespace NX_MTD.Application.Validators;

public sealed class ProductRateQueryValidator : PageQueryValidatorBase<ProductRateQuery>
{
    public ProductRateQueryValidator() => RuleFor(x => x.Status).MaximumLength(20);
}

public sealed class SetProductRateDtoValidator : AbstractValidator<SetProductRateDto>
{
    public SetProductRateDtoValidator()
    {
        RuleFor(x => x.ProductId).GreaterThan(0);
        RuleFor(x => x.TotalPrice).Must(p => p > 0 && p <= PieceRateLimits.MaxRate && decimal.Round(p, 2) == p)
            .WithMessage(string.Format(Messages.OperationImportTotalInvalid, PieceRateLimits.MaxRate));
        RuleFor(x => x.EffectiveDate).NotEmpty().WithMessage(Messages.Required("ngày hiệu lực"));
    }
}

public sealed class RejectProductRateDtoValidator : AbstractValidator<RejectProductRateDto>
{
    public RejectProductRateDtoValidator() =>
        RuleFor(x => x.Reason).NotEmpty().WithMessage(Messages.ReasonRequired).MaximumLength(TextLimits.Reason);   // MSG09
}
