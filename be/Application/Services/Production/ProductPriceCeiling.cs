using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// DEV-ALL-228: tổng tiền trả công của mã hàng phải nhỏ hơn giá trị thực tế (đơn giá CMT thấp nhất trên các đơn chưa đóng).
/// Mã chưa nằm trong đơn nào thì chưa có mốc để chặn. Thông báo không kèm đơn giá (GBR-02).
/// </summary>
public static class ProductPriceCeiling
{
    public static async Task<Result?> CheckAsync(IUnitOfWork uow, int productId, decimal totalPrice, CancellationToken ct)
    {
        var value = await uow.Repository<OrderLine>().Query().AsNoTracking()
            .Where(l => l.ProductId == productId && l.CmtUnitPrice > 0 && !OrderStatuses.Closed.Contains(l.Order.Status))
            .MinAsync(l => (decimal?)l.CmtUnitPrice, ct);
        return value is { } limit && totalPrice >= limit
            ? Result.Failure(ErrorCodes.ProductRateAboveValue, Messages.ProductRateAboveValue)
            : null;
    }
}
