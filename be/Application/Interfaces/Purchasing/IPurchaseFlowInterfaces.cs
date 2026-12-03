using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;

namespace NX_MTD.Application.Interfaces;

/// <summary>MI-07 — nhà cung cấp (UC14): Admin thêm / sửa / ngừng hợp tác; Quản đốc chỉ chọn nhà cung cấp đang hợp tác.</summary>
public interface ISupplierService
{
    Task<Result<PagedResult<SupplierDto>>> ListAsync(SupplierQuery query, CancellationToken ct);
    Task<Result<SupplierDetailDto>> GetAsync(int supplierId, CancellationToken ct);
    Task<Result<int>> CreateAsync(SaveSupplierDto dto, CancellationToken ct);
    Task<Result> UpdateAsync(int supplierId, SaveSupplierDto dto, CancellationToken ct);
    Task<Result> DiscontinueAsync(int supplierId, DiscontinueSupplierDto dto, CancellationToken ct);
    Task<Result> ReactivateAsync(int supplierId, CancellationToken ct);

    /// <summary>DEV-ALL-227: các đơn mua của nhà cung cấp (mới nhất trước), kèm NVL và trạng thái.</summary>
    Task<Result<PagedResult<SupplierPurchaseOrderDto>>> ListPurchaseOrdersAsync(int supplierId, PageQuery query,
        CancellationToken ct);

    /// <summary>Chỉ nhà cung cấp đang hợp tác, sắp theo tên (ô chọn khi đặt hàng).</summary>
    Task<Result<IReadOnlyList<SupplierOptionDto>>> GetActiveOptionsAsync(CancellationToken ct);
}

/// <summary>
/// MI-07 — đơn mua NVL (UC23, UC34), nối tiếp bước tạo đơn của Thái (<see cref="IPurchaseOrderService"/>):
/// Quản đốc chọn nhà cung cấp và chốt đặt hàng (hoặc hủy), Kế toán xác nhận thanh toán kèm ảnh chứng từ hoặc trả lại.
/// Phân quyền theo vai trò ở controller; service chỉ kiểm trạng thái đơn.
/// </summary>
public interface IPurchaseOrderFlowService
{
    Task<Result<PagedResult<PurchaseOrderFlowListItemDto>>> ListAsync(PurchaseOrderFlowQuery query, CancellationToken ct);
    Task<Result<PurchaseOrderFlowDto>> GetAsync(int purchaseOrderId, CancellationToken ct);

    // ---------- Quản đốc ----------

    /// <summary>PENDING_FINALISATION → ORDERED: chọn nhà cung cấp đang hợp tác, ngày đặt, chốt số lượng + đơn giá.</summary>
    Task<Result> PlaceAsync(int purchaseOrderId, PlacePurchaseOrderDto dto, CancellationToken ct);

    /// <summary>PENDING_FINALISATION → REJECTED (bắt buộc lý do). Đã đặt hàng thì không hủy được.</summary>
    Task<Result> CancelAsync(int purchaseOrderId, CancelPurchaseOrderDto dto, CancellationToken ct);

    /// <summary>Sau khi Kế toán trả lại: sửa đơn giá rồi gửi thanh toán lại (RETURNED → UNPAID).</summary>
    Task<Result> RepriceAsync(int purchaseOrderId, RepricePurchaseOrderDto dto, CancellationToken ct);

    // ---------- Kế toán ----------

    /// <summary>Thêm một lần thanh toán (UNPAID / PARTIALLY_PAID → PARTIALLY_PAID / PAID): ngày, số tiền (không quá số còn phải trả), hình thức; ảnh chứng từ tùy chọn (Attachment). Không sửa nhà cung cấp / số lượng (GBR-18).</summary>
    Task<Result> ConfirmPaymentAsync(int purchaseOrderId, ConfirmPaymentDto dto, CancellationToken ct);

    /// <summary>DEV-ALL-185: Kế toán nhập giá trị thực tế của đơn Chốt không bù: một lần, sửa trong 24 giờ kể từ lần đầu (kèm lý do).</summary>
    Task<Result> SetActualAmountAsync(int purchaseOrderId, SetActualAmountDto dto, CancellationToken ct);

    /// <summary>UNPAID → RETURNED (bắt buộc lý do): trả lại Quản đốc sửa.</summary>
    Task<Result> ReturnPaymentAsync(int purchaseOrderId, ReturnPaymentDto dto, CancellationToken ct);
}

/// <summary>DEV-ALL-136: sửa lần thanh toán đơn mua (24 giờ, bắt buộc lý do). Không có thao tác xóa.</summary>
public interface IPurchasePaymentService
{
    Task<Result> UpdatePaymentAsync(int purchaseOrderId, int paymentId, UpdatePurchasePaymentDto dto, CancellationToken ct);
}
