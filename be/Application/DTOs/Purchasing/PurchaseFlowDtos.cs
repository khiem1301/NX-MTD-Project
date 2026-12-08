using NX_MTD.Application.Common;

namespace NX_MTD.Application.DTOs;

// ---------- Nhà cung cấp (Admin quản lý, Quản đốc chọn khi đặt hàng) ----------

public sealed record SupplierDto(
    int SupplierId, string SupplierName, string? Phone, string? Email, string? Address, string? MaterialTypes,
    string? Note, string Status, DateTime CreatedAt, int PurchaseOrderCount, string? DiscontinueReason = null);

public sealed record SupplierDetailDto(SupplierDto Supplier, IReadOnlyList<AuditLogDto> History);

public sealed record SaveSupplierDto(
    string SupplierName, string? Phone, string? Email, string? Address, string? MaterialTypes, string? Note);

public sealed record SupplierQuery : PageQuery
{
    /// <summary>"Active" | "Discontinued"; trống = tất cả.</summary>
    public string? Status { get; init; }
}

/// <summary>DEV-ALL-227: một đơn mua đã đặt với nhà cung cấp, kèm NVL và trạng thái.</summary>
public sealed record SupplierPurchaseOrderDto(
    int PurchaseOrderId, string PoCode, int? OrderId, string? OrderCode, DateOnly? OrderDate, string GoodsStatus, string PaymentStatus,
    IReadOnlyList<SupplierPurchaseLineDto> Lines);

public sealed record SupplierPurchaseLineDto(
    int PurchaseOrderLineId, string MaterialCode, string MaterialName, string Unit, string? Color,
    decimal OrderedQty, decimal ReceivedQty, decimal NotReplenishedQty);

/// <summary>Ô chọn nhà cung cấp: chỉ nhà cung cấp đang hợp tác.</summary>
public sealed record SupplierOptionDto(int SupplierId, string SupplierName);

// ---------- Đơn mua: đặt hàng (Quản đốc) và thanh toán (Kế toán) ----------

public sealed record PurchaseOrderFlowQuery : PageQuery
{
    /// <summary>PascalCase, vd. "PendingFinalisation".</summary>
    public string? GoodsStatus { get; init; }

    /// <summary>"Unpaid" | "Paid" | "Returned".</summary>
    public string? PaymentStatus { get; init; }

    /// <summary>Server đặt true cho Kế toán: chỉ đơn đã đặt hàng với nhà cung cấp mới đến lượt thanh toán.</summary>
    public bool PayableOnly { get; init; }
}

public sealed record PurchaseOrderFlowListItemDto(
    int PurchaseOrderId, string PoCode, string? OrderCode, string? SupplierName, string GoodsStatus,
    string PaymentStatus, DateOnly? OrderDate, decimal TotalAmount, decimal? PaidAmount, DateTime CreatedAt);

/// <summary>Nút nào hiện được ở màn chi tiết: do server tính theo vai trò + trạng thái đơn (FE không tự suy).</summary>
public sealed record PurchaseOrderPermissionsDto(
    bool CanPlace, bool CanCancel, bool CanReprice, bool CanConfirmPayment, bool CanReturnPayment, bool CanSetActualAmount = false,
    bool CanEditOrder = false);

/// <summary>Một lần thanh toán đơn mua. <c>CanEdit</c>: Kế toán, trong 24 giờ kể từ lúc nhập (DEV-ALL-136).</summary>
public sealed record PurchasePaymentDto(
    int PurchasePaymentId, DateOnly PaymentDate, decimal Amount, string PaymentMethod, string? PaymentNote,
    DateTime CreatedAt, DateTime? UpdatedAt, string? EditReason, bool CanEdit);

public sealed record PurchaseOrderFlowDto(
    int PurchaseOrderId, string PoCode, int? OrderId, string? OrderCode, int? SupplierId, string? SupplierName,
    string GoodsStatus, string PaymentStatus, DateOnly? OrderDate, short? ExpectedDeliveryCount, int ReceivedCount, string? Note,
    string? RejectReason, string? PaymentReturnReason, DateOnly? PaymentDate, decimal? PaidAmount,
    string? PaymentMethod, string? PaymentNote, decimal TotalAmount, DateTime CreatedAt,
    byte[] RowVer, IReadOnlyList<PurchaseOrderLineDto> Lines, PurchaseOrderPermissionsDto Permissions,
    IReadOnlyList<AuditLogDto> History, DateOnly? ExpectedDeliveryDate = null, DateOnly? ExpectedDeliveryDateTo = null,
    IReadOnlyList<DateOnly>? ExpectedDeliveryDates = null, decimal? ActualAmount = null, decimal ReceivedAmount = 0,
    IReadOnlyList<PurchasePaymentDto>? Payments = null, DateTime? ActualAmountSetAt = null);

/// <summary>Đặt hàng phải gửi đủ mọi dòng của đơn: số lượng và đơn giá chốt lần cuối (sau đó khóa — GBR-18).</summary>
public sealed record PlacePurchaseLineDto(int PurchaseOrderLineId, decimal OrderedQty, decimal UnitPrice);

public sealed record PlacePurchaseOrderDto(
    int SupplierId, DateOnly OrderDate, short ExpectedDeliveryCount, string? Note,
    IReadOnlyList<PlacePurchaseLineDto> Lines, byte[] RowVer, IReadOnlyList<DateOnly>? ExpectedDeliveryDates = null);

/// <summary>Lý do ngừng hợp tác với nhà cung cấp (không bắt buộc, ghi vào nhật ký nếu có).</summary>
public sealed record DiscontinueSupplierDto(string? Reason);

public sealed record CancelPurchaseOrderDto(string Reason, byte[] RowVer);

/// <summary>Sau khi Kế toán trả lại: Quản đốc chỉ sửa đơn giá (không đổi số lượng, nhà cung cấp).</summary>
public sealed record RepricePurchaseLineDto(int PurchaseOrderLineId, decimal UnitPrice);

public sealed record RepricePurchaseOrderDto(string? Note, IReadOnlyList<RepricePurchaseLineDto> Lines, byte[] RowVer);

/// <summary>
/// PaymentMethod nhận PascalCase ("BankTransfer" | "Cash"). Ảnh chứng từ tải lên riêng qua Attachment. Đơn Chốt không bù phải
/// có giá trị thực tế (nhập riêng, DEV-ALL-185) trước khi thanh toán.
/// </summary>
public sealed record ConfirmPaymentDto(
    DateOnly PaymentDate, decimal PaidAmount, string PaymentMethod, string? PaymentNote, byte[] RowVer);

/// <summary>
/// DEV-ALL-185: giá trị thực tế của đơn Chốt không bù. Nhập một lần; sửa được trong 24 giờ kể từ lần nhập đầu tiên, khi sửa bắt buộc
/// <c>Reason</c>.
/// </summary>
public sealed record SetActualAmountDto(decimal Amount, string? Reason, byte[] RowVer);

/// <summary>Sửa một lần thanh toán: bắt buộc <c>Reason</c>; PaymentMethod PascalCase.</summary>
public sealed record UpdatePurchasePaymentDto(
    DateOnly PaymentDate, decimal Amount, string PaymentMethod, string? PaymentNote, string Reason, byte[] RowVer);

public sealed record ReturnPaymentDto(string Reason, byte[] RowVer);
