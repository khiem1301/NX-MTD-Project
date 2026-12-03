using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;

namespace NX_MTD.Application.Interfaces;

/// <summary>DEV-ALL-228: Admin cấu hình trần nhập liệu đơn hàng.</summary>
public interface IOrderLimitService
{
    Task<Result<OrderLimitsDto>> GetAsync(CancellationToken ct);
    Task<Result<OrderLimitsDto>> UpdateAsync(OrderLimitsDto dto, CancellationToken ct);
}
