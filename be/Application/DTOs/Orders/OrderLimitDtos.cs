using NX_MTD.Domain.Constants;

namespace NX_MTD.Application.DTOs;

/// <summary>
/// DEV-ALL-228: trần nhập liệu đơn hàng đang áp dụng. Hai trường <c>System*</c> chỉ trả về cho màn cấu hình (DEV-ALL-240).
/// </summary>
public sealed record OrderLimitsDto(int MaxQtyPerSize, decimal MaxUnitPrice)
{
    public int SystemMaxQtyPerSize => OrderInputCeiling.MaxQtyPerSize;
    public decimal SystemMaxUnitPrice => OrderInputCeiling.MaxUnitPrice;
}
