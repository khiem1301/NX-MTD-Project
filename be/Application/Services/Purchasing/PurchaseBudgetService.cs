using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// DEV-ALL-224: ngưỡng mua NVL của đơn hàng = Σ(số đặt × đơn giá CMT) × % NVL. Tiền đã mua = tổng các đơn mua của đơn,
/// trừ đơn khách cấp và đơn bị từ chối. Đơn chưa đặt % thì không cảnh báo.
/// </summary>
public sealed class PurchaseBudgetService : IPurchaseBudgetService
{
    private const decimal Percent = 100m;
    private readonly IUnitOfWork _uow;

    public PurchaseBudgetService(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<PurchaseBudgetCheckDto>> CheckAsync(int orderId, decimal amount, CancellationToken ct)
    {
        var order = await _uow.Repository<CustomerOrder>().Query().AsNoTracking()
            .Where(o => o.OrderId == orderId)
            .Select(o => new { o.MaterialBudgetPercent, Revenue = o.OrderLines.Sum(l => l.OrderedQty * l.CmtUnitPrice) })
            .FirstOrDefaultAsync(ct);
        if (order is null) return WarehouseFailures.NotFound<PurchaseBudgetCheckDto>();
        if (order.MaterialBudgetPercent is not { } percent)
            return Result<PurchaseBudgetCheckDto>.Success(new PurchaseBudgetCheckDto(false));

        var purchases = await _uow.Repository<PurchaseOrder>().Query().AsNoTracking()
            .Include(p => p.PurchaseOrderLines)
            .Where(p => p.OrderId == orderId && p.GoodsStatus != PurchaseGoodsStatuses.CustomerSupplied
                        && p.GoodsStatus != PurchaseGoodsStatuses.Rejected)
            .ToListAsync(ct);
        var spent = purchases.Sum(PurchaseAmounts.Actual);
        var limit = order.Revenue * percent / Percent;
        return Result<PurchaseBudgetCheckDto>.Success(new PurchaseBudgetCheckDto(spent + amount > limit));
    }
}
