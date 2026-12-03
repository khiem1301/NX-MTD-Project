using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// DEV-ALL-224: mức trả công của mã hàng = đơn giá CMT trên dòng đơn × % trả công của đơn. Mã hàng nằm ở nhiều đơn chưa đóng thì lấy
/// mức thấp nhất; không đơn nào đặt % thì không cảnh báo.
/// </summary>
public sealed class ProductRateBudgetService : IProductRateBudgetService
{
    private const decimal Percent = 100m;
    private readonly IUnitOfWork _uow;

    public ProductRateBudgetService(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<ProductRateBudgetCheckDto>> CheckAsync(int productId, decimal totalPrice, CancellationToken ct)
    {
        var limit = await _uow.Repository<OrderLine>().Query().AsNoTracking()
            .Where(l => l.ProductId == productId && l.Order.LaborBudgetPercent != null
                        && !OrderStatuses.Closed.Contains(l.Order.Status))
            .MinAsync(l => (decimal?)(l.CmtUnitPrice * l.Order.LaborBudgetPercent!.Value), ct);
        var isAboveValue = await ProductPriceCeiling.CheckAsync(_uow, productId, totalPrice, ct) is not null;
        return Result<ProductRateBudgetCheckDto>.Success(
            new ProductRateBudgetCheckDto(limit is { } value && totalPrice > value / Percent, isAboveValue));
    }
}
