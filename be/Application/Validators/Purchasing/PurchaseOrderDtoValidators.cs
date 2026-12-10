using FluentValidation;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Domain.Constants;

namespace NX_MTD.Application.Validators;

public sealed class SavePurchaseOrderLineDtoValidator : AbstractValidator<SavePurchaseOrderLineDto>
{
    public SavePurchaseOrderLineDtoValidator()
    {
        RuleFor(x => x.MaterialId).GreaterThan(0).When(x => x.MaterialId.HasValue);
        RuleFor(x => x.NewMaterialName).NotEmpty().MaximumLength(200).When(x => !x.MaterialId.HasValue);
        RuleFor(x => x.NewMaterialUnit).NotEmpty().MaximumLength(20).When(x => !x.MaterialId.HasValue);
        RuleFor(x => x.NewMaterialColor).MaximumLength(50);
        RuleFor(x => x.OrderedQty).GreaterThan(0).WithMessage(WarehouseMessages.QtyMustBePositive);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0).WithMessage(WarehouseMessages.QtyMustNotBeNegative);
        // Mỗi dòng chỉ một trong hai: NVL có sẵn hoặc NVL mới.
        RuleFor(x => x).Must(x => string.IsNullOrWhiteSpace(x.NewMaterialName)).When(x => x.MaterialId.HasValue)
            .WithMessage(Messages.PurchaseOrderLineMaterialAmbiguous);
        RuleFor(x => x).Must(x => PurchaseNumberRules.Fits(x.OrderedQty, x.UnitPrice)).WithMessage(Messages.NumberTooLarge);
    }
}

/// <summary>Số lượng, đơn giá và thành tiền (cột tính DECIMAL(18,2)) phải nằm trong giới hạn lưu trữ.</summary>
internal static class PurchaseNumberRules
{
    public static bool Fits(decimal qty, decimal price) =>
        qty <= NumericLimits.MaxQuantity && price <= NumericLimits.MaxMoney
        && (qty <= 0 || price <= 0 || qty <= NumericLimits.MaxMoney / price);   // chia thay vì nhân để không tràn decimal
}

/// <summary>DEV-ALL-186: sửa đơn mua. Bắt buộc lý do và các quy tắc nghiệp vụ khác do service kiểm.</summary>
public sealed class UpdatePurchaseOrderDtoValidator : AbstractValidator<UpdatePurchaseOrderDto>
{
    public UpdatePurchaseOrderDtoValidator()
    {
        RuleFor(x => x.OrderDate).NotEqual(default(DateOnly)).WithMessage(Messages.Required("ngày đặt hàng"));
        RuleFor(x => x.ExpectedDeliveryDates)
            .Must((x, dates) => DocumentDateRules.CheckDeliveryDates(x.ExpectedDeliveryCount, dates) is null)
            .WithMessage((x, dates) => DocumentDateRules.CheckDeliveryDates(x.ExpectedDeliveryCount, dates));
        RuleFor(x => x.Note).MaximumLength(1000);
        RuleFor(x => x.Reason).MaxTrimmedLength(TextLimits.Reason, "Lý do");
        RuleForEach(x => x.Lines).Must(l => PurchaseNumberRules.Fits(l.OrderedQty, l.UnitPrice)).WithMessage(Messages.NumberTooLarge);
    }
}

public sealed class CreatePurchaseOrderDtoValidator : AbstractValidator<CreatePurchaseOrderDto>
{
    public CreatePurchaseOrderDtoValidator()
    {
        RuleFor(x => x.OrderId).GreaterThan(0).When(x => x.OrderId.HasValue);
        RuleFor(x => x.SupplierId).GreaterThan(0).WithMessage(Messages.Required("nhà cung cấp"));
        RuleFor(x => x.OrderDate).NotEqual(default(DateOnly)).WithMessage(Messages.Required("ngày đặt hàng"));
        RuleFor(x => x.ExpectedDeliveryCount).InclusiveBetween((short)1, DeliveryLimits.MaxCount)
            .WithMessage(Messages.PurchaseOrderDeliveryCountInvalid);
        RuleFor(x => x.ExpectedDeliveryDates).NotNull().WithMessage(WarehouseMessages.ExpectedDeliveryRequired)
            .Must((x, dates) => DocumentDateRules.CheckDeliveryDates(x.ExpectedDeliveryCount, dates) is null)
            .WithMessage((x, dates) => DocumentDateRules.CheckDeliveryDates(x.ExpectedDeliveryCount, dates));
        RuleFor(x => x.Note).MaximumLength(1000);
        RuleFor(x => x.Lines).NotEmpty().WithMessage(WarehouseMessages.LinesRequired);
        RuleForEach(x => x.Lines).SetValidator(new SavePurchaseOrderLineDtoValidator());
        RuleForEach(x => x.Lines).Must(l => l.UnitPrice > 0).WithMessage(Messages.PurchaseOrderPriceRequired);
        RuleFor(x => x.Lines).Must(l => l is null
                || l.Select(x => (x.MaterialId, Name: x.MaterialId.HasValue ? null : x.NewMaterialName?.Trim().ToLowerInvariant(),
                Color: x.MaterialId.HasValue ? null : x.NewMaterialColor?.Trim() ?? string.Empty)).Distinct().Count() == l.Count)
            .WithMessage(WarehouseMessages.DuplicateLine);
    }
}
