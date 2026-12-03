using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;

namespace NX_MTD.Application.Interfaces;

public interface IProductRateBudgetService
{
    /// <summary>DEV-ALL-224: giá tổng của mã hàng có vượt mức trả công Admin đặt ở đơn hàng không.</summary>
    Task<Result<ProductRateBudgetCheckDto>> CheckAsync(int productId, decimal totalPrice, CancellationToken ct);
}
