using FluentValidation;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Domain.Constants;

namespace NX_MTD.Application.Validators;

/// <summary>Mã hàng / mã đơn: service sẽ Trim + chữ hoa nên validator cũng kiểm sau khi Trim.</summary>
internal static class CodePattern
{
    private static readonly System.Text.RegularExpressions.Regex Regex = new(@"^[A-Za-z0-9._-]+$");
    public static bool IsMatch(string value) => Regex.IsMatch(value);
}

public sealed class CustomerQueryValidator : PageQueryValidatorBase<CustomerQuery>
{
    public CustomerQueryValidator()
    {
        RuleFor(x => x.Status).Must(s => s is "Active" or "Discontinued")
            .When(x => !string.IsNullOrWhiteSpace(x.Status)).WithMessage("Trạng thái khách hàng không hợp lệ.");
    }
}

public sealed class DiscontinueCustomerDtoValidator : AbstractValidator<DiscontinueCustomerDto>
{
    public DiscontinueCustomerDtoValidator() =>
        RuleFor(x => x.Reason).MaxTrimmedLength(TextLimits.Reason, "Lý do");
}

public sealed class SaveCustomerDtoValidator : AbstractValidator<SaveCustomerDto>
{
    public SaveCustomerDtoValidator()
    {
        RuleFor(x => x.CustomerName).NotEmpty().WithMessage(Messages.Required("tên khách hàng"))
            .MaxTrimmedLength(200, "Tên khách hàng");
        RuleFor(x => x.Phone).NotEmpty().WithMessage(Messages.Required("số điện thoại"))
            .MustBePhone();
        RuleFor(x => x.Email).NotEmpty().WithMessage(Messages.Required("email"))
            .MaxTrimmedLength(100, "Email").MustBeEmail();
        RuleFor(x => x.DefaultAddress).NotEmpty().WithMessage(Messages.Required("địa chỉ"))
            .MaxTrimmedLength(500, "Địa chỉ");
    }
}

public sealed class SaveProductDtoValidator : AbstractValidator<SaveProductDto>
{
    public SaveProductDtoValidator()
    {
        RuleFor(x => x.ProductCode).NotEmpty().WithMessage(Messages.Required("mã hàng"))
            .Must(c => c.Trim().Length <= 30).WithMessage("Mã hàng tối đa 30 ký tự.")
            .Must(c => CodePattern.IsMatch(c.Trim())).WithMessage("Mã hàng chỉ gồm chữ, số và . _ -");
        RuleFor(x => x.SampleImageUrl).MaximumLength(500)
            .Must(u => SampleImageKey.IsValid(u.Trim()) || (Uri.TryCreate(u, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
            .When(x => !string.IsNullOrWhiteSpace(x.SampleImageUrl)).WithMessage("Ảnh mẫu không hợp lệ, vui lòng chọn lại ảnh.");
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.ExtraImages).Cascade(CascadeMode.Stop)
            .Must(l => l!.Count <= ProductImageLimits.MaxExtra).WithMessage($"Tối đa {ProductImageLimits.MaxExtra} ảnh phụ.")
            .Must(l => l!.All(k => k is not null && SampleImageKey.IsValid(k.Trim()))).WithMessage("Ảnh phụ không hợp lệ, vui lòng chọn lại ảnh.")
            .Must(l => l!.Select(k => k.Trim()).Distinct().Count() == l!.Count).WithMessage("Không dùng một ảnh hai lần.")
            .When(x => x.ExtraImages is not null);
    }
}

public sealed class OrderLineInputValidator : AbstractValidator<OrderLineInput>
{
    public OrderLineInputValidator()
    {
        RuleFor(x => x.ProductId).NotEqual(0).WithMessage("Vui lòng chọn mã hàng.");
        RuleFor(x => x.Color).NotEmpty().WithMessage(Messages.Required("màu")).MaximumLength(50);
        RuleFor(x => x.SizeCode).NotEmpty().WithMessage(Messages.Required("size")).MaximumLength(10)
            .Matches(@"^[A-Za-z0-9]+$").WithMessage("Size chỉ gồm chữ và số.");
        RuleFor(x => x.OrderedQty).InclusiveBetween(1, OrderInputCeiling.MaxQtyPerSize);
        RuleFor(x => x.CmtUnitPrice).GreaterThan(0).WithMessage("Đơn giá CMT phải lớn hơn 0.")
            .LessThanOrEqualTo(OrderInputCeiling.MaxUnitPrice)
            .PrecisionScale(18, 2, false).WithMessage("Đơn giá tối đa 2 số lẻ.");
    }
}

/// <summary>Luật chung của tạo / sửa đơn hàng.</summary>
public abstract class OrderInputValidatorBase<T> : AbstractValidator<T> where T : IOrderInput
{
    /// <summary>Khớp độ rộng cột CustomerOrder.DeliveryAddress.</summary>
    private const int DeliveryAddressMaxLength = 500;

    protected OrderInputValidatorBase()
    {
        RuleFor(x => x.OrderCode).NotEmpty().WithMessage(Messages.Required("mã đơn hàng"))
            .Must(c => c.Trim().Length <= 30).WithMessage("Mã đơn hàng tối đa 30 ký tự.")
            .Must(c => CodePattern.IsMatch(c.Trim())).WithMessage("Mã đơn hàng chỉ gồm chữ, số và . _ -");
        RuleFor(x => x.CustomerId).GreaterThan(0).WithMessage(Messages.Required("khách hàng"));
        RuleFor(x => x.ReceivedDate).NotEmpty().WithMessage(Messages.Required("ngày nhận"));
        RuleFor(x => x.DueDate).NotEmpty().WithMessage(Messages.Required("ngày giao"))
            .Must((x, d) => d >= x.ReceivedDate).WithMessage("Ngày giao phải sau hoặc bằng ngày nhận.");
        RuleFor(x => x.DeliveryAddress).NotEmpty().WithMessage(Messages.Required("địa chỉ giao hàng"))
            .MaximumLength(DeliveryAddressMaxLength);
        RuleFor(x => x.Note).MaximumLength(1000);
        RuleFor(x => x.MaterialBudgetPercent).NotNull().WithMessage(Messages.Required("tỷ lệ tiền mua NVL"))
            .InclusiveBetween(0, 100).WithMessage(Messages.OrderBudgetPercentInvalid);
        RuleFor(x => x.LaborBudgetPercent).NotNull().WithMessage(Messages.Required("tỷ lệ tiền trả công"))
            .InclusiveBetween(0, 100).WithMessage(Messages.OrderBudgetPercentInvalid);
        RuleFor(x => x.LaborBudgetPercent)
            .Must((x, labor) => (x.MaterialBudgetPercent ?? 0) + (labor ?? 0) < 100)
            .WithMessage(Messages.OrderBudgetTotalInvalid);
        RuleFor(x => x.Lines).NotEmpty().WithMessage("Vui lòng nhập ít nhất một dòng màu × size.");
        RuleForEach(x => x.Lines).SetValidator(new OrderLineInputValidator());
        RuleFor(x => x.Lines).Custom((list, ctx) =>
        {
            var seen = new HashSet<(int, string, string)>();
            foreach (var l in list)
            {
                if (!seen.Add((l.ProductId, l.Color.Trim().ToLowerInvariant(), l.SizeCode.Trim().ToUpperInvariant())))
                    ctx.AddFailure($"Dòng mã hàng #{l.ProductId} / {l.Color} / {l.SizeCode} bị lặp.");
            }
            // Một mã hàng chỉ khai một lần trong đơn (một đơn giá); thêm màu / size khác vào cùng khối mã hàng đó.
            foreach (var g in list.GroupBy(l => l.ProductId).Where(g => g.Select(x => x.CmtUnitPrice).Distinct().Count() > 1))
                ctx.AddFailure($"Mã hàng #{g.Key} đã có trong đơn với đơn giá khác: mỗi mã hàng chỉ khai một lần, thêm màu / size vào cùng khối.");
        });
        // DEV-ALL-151: dòng ProductId âm phải khớp một mã hàng khai cùng đơn; mã đó phải qua luật mã hàng.
        RuleFor(x => x).Custom((order, ctx) =>
        {
            var staged = order.StagedProducts ?? [];
            var tempIds = new HashSet<int>();
            var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var productValidator = new SaveProductDtoValidator();
            for (var i = 0; i < staged.Count; i++)
            {
                var item = staged[i];
                if (item.TempId >= 0)
                    ctx.AddFailure($"StagedProducts[{i}].TempId", "Mã hàng mới phải dùng mã tạm âm.");
                else if (!tempIds.Add(item.TempId))
                    ctx.AddFailure($"StagedProducts[{i}].TempId", "Mã tạm bị trùng.");
                var code = item.ProductCode?.Trim() ?? "";
                if (code.Length > 0 && !codes.Add(code))
                    ctx.AddFailure($"StagedProducts[{i}].ProductCode", "Mã hàng bị trùng trong đơn.");
                var check = productValidator.Validate(new SaveProductDto(item.ProductCode ?? "", item.SampleImageUrl, item.Description, item.ExtraImages));
                foreach (var failure in check.Errors)
                    ctx.AddFailure($"StagedProducts[{i}].{failure.PropertyName}", failure.ErrorMessage);
            }
            var lineIds = order.Lines.Select(l => l.ProductId).ToHashSet();
            if (tempIds.Any(id => !lineIds.Contains(id)))
                ctx.AddFailure(nameof(order.StagedProducts), "Mã hàng mới không có dòng nào trong đơn.");
            if (order.Lines.Any(l => l.ProductId < 0 && !tempIds.Contains(l.ProductId)))
                ctx.AddFailure(nameof(order.Lines), Messages.StagedProductUnbound);
        });
    }
}

public sealed class CreateOrderDtoValidator : OrderInputValidatorBase<CreateOrderDto> { }

public sealed class UpdateOrderDtoValidator : OrderInputValidatorBase<UpdateOrderDto>
{
    public UpdateOrderDtoValidator() => RuleFor(x => x.RowVer).NotEmpty();
}

public sealed class StopOrderDtoValidator : AbstractValidator<StopOrderDto>
{
    public StopOrderDtoValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().WithMessage(Messages.ReasonRequired).MaximumLength(TextLimits.Reason);   // MSG09
        RuleFor(x => x.RowVer).NotEmpty();
    }
}

public sealed class CancelOrderDtoValidator : AbstractValidator<CancelOrderDto>
{
    public CancelOrderDtoValidator()
    {
        RuleFor(x => x.Reason).MaximumLength(TextLimits.Reason);
        RuleFor(x => x.RowVer).NotEmpty();
    }
}

public sealed class ProductQueryValidator : PageQueryValidatorBase<ProductQuery> { }

public sealed class OrderLookupQueryValidator : PageQueryValidatorBase<OrderLookupQuery> { }

public sealed class OrderQueryValidator : PageQueryValidatorBase<OrderQuery>
{
    public OrderQueryValidator() =>
        RuleFor(x => x.DueTo).Must((x, to) => to >= x.DueFrom).When(x => x.DueFrom is not null && x.DueTo is not null)
            .WithMessage("Đến ngày phải sau hoặc bằng từ ngày.");
}
