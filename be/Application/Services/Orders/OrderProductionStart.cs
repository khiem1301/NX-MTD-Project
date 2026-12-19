using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// Đơn tự chuyển NEW → IN_PRODUCTION khi có bước sản xuất đầu tiên (lập lệnh cắt, tổ may nhận BTP) và NVL không còn chờ.
/// Nút "Chuyển sang sản xuất" của Admin vẫn dùng được; bước nào đến trước thì đổi trạng thái. Người gọi tự SaveChanges.
/// </summary>
internal static class OrderProductionStart
{
    public static async Task ApplyAsync(IUnitOfWork uow, IAuditLogService audit, DateTime now, int orderId, string reason,
        CancellationToken ct)
    {
        var order = await uow.Repository<CustomerOrder>().Query().FirstOrDefaultAsync(o => o.OrderId == orderId, ct);
        if (order is null || order.Status != OrderStatuses.New || order.MaterialStatus == OrderMaterialStatuses.Awaiting) return;
        order.Status = OrderStatuses.InProduction;
        order.UpdatedAt = now;
        audit.Add(new AuditEntry(nameof(CustomerOrder), order.OrderId, AuditActions.Update,
            new { Status = OrderStatuses.New }, new { order.Status }, reason));
    }
}
