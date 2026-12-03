using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;

namespace NX_MTD.Application.Interfaces;

public interface IPurchaseBudgetService
{
    /// <summary>DEV-ALL-224: tiền mua NVL đã có của đơn hàng cộng thêm <paramref name="amount"/> có vượt ngưỡng không.</summary>
    Task<Result<PurchaseBudgetCheckDto>> CheckAsync(int orderId, decimal amount, CancellationToken ct);
}
