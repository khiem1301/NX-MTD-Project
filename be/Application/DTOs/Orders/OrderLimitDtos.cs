namespace NX_MTD.Application.DTOs;

/// <summary>DEV-ALL-228: trần nhập liệu đơn hàng; 0 = không giới hạn.</summary>
public sealed record OrderLimitsDto(int MaxQtyPerSize, decimal MaxUnitPrice);
