using NX_MTD.Application.Common;

namespace NX_MTD.Application.DTOs;

// ---- Khách hàng ----
public sealed record CustomerDto(int CustomerId, string CustomerName, string? Phone, string? Email, string? DefaultAddress, string Status,
    string? DiscontinueReason = null);

/// <summary>Lọc và phân trang danh mục khách hàng: Status = Active | Discontinued (PascalCase như Supplier); Keyword tìm theo tên hoặc số điện thoại.</summary>
public sealed record CustomerQuery : PageQuery
{
    public string? Status { get; init; }
}

/// <summary>Khách hàng rút gọn cho ô chọn (form đơn hàng, bộ lọc đơn hàng): không phân trang, không có SĐT / email / địa chỉ.</summary>
public sealed record CustomerOptionDto(int CustomerId, string CustomerName, string Status, string? DefaultAddress = null);
/// <summary>Lý do ngừng hợp tác với khách hàng (bắt buộc, lưu vào hồ sơ và nhật ký).</summary>
public sealed record DiscontinueCustomerDto(string? Reason);
public sealed record SaveCustomerDto(string CustomerName, string? Phone, string? Email, string? DefaultAddress);

// ---- Mã hàng ----
public sealed record ProductQuery : PageQuery
{
    public string? Status { get; init; }   // PascalCase: Active / Discontinued; null = tất cả
}

/// <param name="ExtraImages">Khóa các ảnh phụ theo thứ tự hiển thị (tối đa 5); ảnh chính là SampleImageUrl.</param>
public sealed record ProductListItemDto(int ProductId, string ProductCode, string? SampleImageUrl,
    string Status, bool IsUsed, DateTime CreatedAt, IReadOnlyList<string> ExtraImages);

/// <param name="Colors">Các màu áo đã có biến thể (do đơn hàng tạo).</param>
public sealed record ProductDetailDto(int ProductId, string ProductCode, string? SampleImageUrl,
    string? Description, string Status, bool IsUsed, DateTime CreatedAt,
    IReadOnlyList<string> ExtraImages, IReadOnlyList<string> Colors,
    IReadOnlyList<AuditLogDto> History);

/// <param name="SampleImageUrl">Ảnh chính: khóa ảnh tải từ máy, hoặc đường dẫn http/https (dữ liệu cũ).</param>
/// <param name="ExtraImages">Ảnh phụ (tối đa 5, khóa ảnh tải từ máy, theo thứ tự hiển thị). null = giữ nguyên, danh sách rỗng = xóa hết.</param>
public sealed record SaveProductDto(string ProductCode, string? SampleImageUrl, string? Description,
    IReadOnlyList<string>? ExtraImages = null);

// ---- Đơn hàng ----
/// <param name="OrderLineId">null = dòng mới; có giá trị = dòng cũ (sửa).</param>
/// <param name="ProductId">Mã hàng đã có (dương). Âm = mã hàng tạo cùng đơn, trùng <see cref="StagedProductDto.TempId"/>.</param>
public sealed record OrderLineInput(int? OrderLineId, int ProductId, string Color, string SizeCode, int OrderedQty, decimal CmtUnitPrice);

/// <summary>DEV-ALL-151: mã hàng khai trên form đơn, chưa ghi danh mục. Ghi trong cùng giao dịch với đơn.</summary>
public sealed record StagedProductDto(int TempId, string ProductCode, string? SampleImageUrl, string? Description,
    IReadOnlyList<string>? ExtraImages = null);

/// <summary>Mã hàng vừa tạo cùng đơn: TempId trên form → ProductId thật.</summary>
public sealed record CreatedProductDto(int TempId, int ProductId, string ProductCode);

/// <summary>Kết quả lưu đơn. Products rỗng khi đơn không tạo mã hàng mới.</summary>
public sealed record OrderSaveResultDto(int OrderId, IReadOnlyList<CreatedProductDto> Products);

/// <summary>Phần chung của tạo / sửa đơn hàng, để dùng chung validator.</summary>
public interface IOrderInput
{
    string OrderCode { get; }
    int CustomerId { get; }
    DateOnly ReceivedDate { get; }
    DateOnly DueDate { get; }
    string DeliveryAddress { get; }
    string? Note { get; }
    IReadOnlyList<OrderLineInput> Lines { get; }
    /// <summary>DEV-ALL-224: % tiền gia công của đơn cho mua NVL / trả công (ngưỡng cảnh báo); null = không đặt.</summary>
    decimal? MaterialBudgetPercent { get; }
    decimal? LaborBudgetPercent { get; }
    /// <summary>DEV-ALL-151: mã hàng tạo trên form đơn. null = không tạo mã mới.</summary>
    IReadOnlyList<StagedProductDto>? StagedProducts { get; }
}

public sealed record CreateOrderDto(string OrderCode, int CustomerId, DateOnly ReceivedDate, DateOnly DueDate, string DeliveryAddress, string? Note,
    IReadOnlyList<OrderLineInput> Lines, IReadOnlyList<StagedProductDto>? StagedProducts = null,
    decimal? MaterialBudgetPercent = null, decimal? LaborBudgetPercent = null) : IOrderInput;

/// <summary>Gửi đủ mọi dòng muốn giữ (D27). Dòng cũ không có trong danh sách = xóa (chỉ khi NEW).</summary>
public sealed record UpdateOrderDto(string OrderCode, int CustomerId, DateOnly ReceivedDate, DateOnly DueDate, string DeliveryAddress, string? Note,
    IReadOnlyList<OrderLineInput> Lines, byte[] RowVer, IReadOnlyList<StagedProductDto>? StagedProducts = null,
    decimal? MaterialBudgetPercent = null, decimal? LaborBudgetPercent = null) : IOrderInput;

public sealed record CancelOrderDto(string? Reason, byte[] RowVer);
public sealed record StopOrderDto(string Reason, byte[] RowVer);
public sealed record StartOrderProductionDto(byte[] RowVer);

public sealed record OrderQuery : PageQuery
{
    public string? Status { get; init; }      // PascalCase
    public int? CustomerId { get; init; }
    public DateOnly? DueFrom { get; init; }
    public DateOnly? DueTo { get; init; }
}

public sealed record OrderListItemDto(int OrderId, string OrderCode, string CustomerName, DateOnly ReceivedDate, DateOnly DueDate,
    string Status, string MaterialStatus, bool IsDelayRisk, int TotalQty, decimal TotalAmount, string ProductCodes);

/// <summary>DeliveredQty: số đã giao của dòng đơn = tổng số xuất của các phiếu xuất đã DELIVERED (vw_OrderLineProgress).</summary>
public sealed record OrderLineDto(int OrderLineId, int ProductId, string ProductCode, string Color,
    string SizeCode, int OrderedQty, decimal CmtUnitPrice, int DeliveredQty);

public sealed record OrderDetailDto
{
    public int OrderId { get; init; }
    public string OrderCode { get; init; } = string.Empty;
    public int CustomerId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public DateOnly ReceivedDate { get; init; }
    public DateOnly DueDate { get; init; }
    public string Status { get; init; } = string.Empty;
    public string MaterialStatus { get; init; } = string.Empty;
    public bool IsDelayRisk { get; init; }
    public string? StopReason { get; init; }
    public string DeliveryAddress { get; init; } = string.Empty;
    public string? Note { get; init; }
    public decimal? MaterialBudgetPercent { get; init; }
    public decimal? LaborBudgetPercent { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public byte[] RowVer { get; init; } = Array.Empty<byte>();
    /// <summary>DEV-ALL-150: đơn đã có bìa cắt của đơn / NVL của đơn chưa (màn đơn cảnh báo khi thiếu).</summary>
    public bool HasOrderMarkers { get; init; }
    public bool HasOrderMaterials { get; init; }
    public IReadOnlyList<OrderLineDto> Lines { get; init; } = Array.Empty<OrderLineDto>();
    /// <summary>DEV-ALL-220: trạng thái công đoạn và đơn giá của từng mã hàng trong đơn.</summary>
    public IReadOnlyList<OrderProductOperationDto> ProductOperations { get; init; } = Array.Empty<OrderProductOperationDto>();
    public IReadOnlyList<AuditLogDto> History { get; init; } = Array.Empty<AuditLogDto>();
}

// ---- Xem đơn không có dữ liệu mật (GBR-02: KHÔNG có đơn giá, thành tiền, lịch sử; không có RowVer vì chỉ đọc) ----
public sealed record OrderOverviewListItemDto(int OrderId, string OrderCode, string CustomerName, DateOnly ReceivedDate, DateOnly DueDate,
    string Status, string MaterialStatus, bool IsDelayRisk, int TotalQty, string ProductCodes);

public sealed record OrderOverviewDto(int OrderId, string OrderCode, string CustomerName, DateOnly ReceivedDate, DateOnly DueDate,
    string Status, string MaterialStatus, bool IsDelayRisk, string? StopReason, string DeliveryAddress, string? Note, DateTime CreatedAt,
    IReadOnlyList<OrderOverviewLineDto> Lines, IReadOnlyList<OrderProductOperationDto>? ProductOperations = null);

/// <summary>
/// DEV-ALL-220: State = None (mã hàng chưa có công đoạn đang dùng) | Unapproved (có công đoạn nhưng chưa đủ đơn giá đã duyệt hiệu lực)
/// | Approved (mọi công đoạn đang dùng đã có đơn giá được duyệt).
/// </summary>
public sealed record OrderProductOperationDto(int ProductId, string State);

/// <summary>Dòng đơn khi xem (không có đơn giá); DeliveredQty = tổng số xuất của phiếu đã giao.</summary>
public sealed record OrderOverviewLineDto(int OrderLineId, int ProductId, string ProductCode,
    string Color, string SizeCode, int OrderedQty, int DeliveredQty);

// ---- Tra cứu cho luồng khác (D26: KHÔNG có đơn giá) ----
public sealed record OrderLookupQuery : PageQuery
{
    public string? Status { get; init; }      // null = OrderStatuses.Running
    /// <summary>Chỉ đơn có dòng của mã hàng này (DEV-ALL-115: chọn đơn nhận bìa khi nhập Excel ở màn mã hàng).</summary>
    public int? ProductId { get; init; }
}

public sealed record OrderLookupDto(int OrderId, string OrderCode, string CustomerName, DateOnly DueDate, string Status, string MaterialStatus, DateTime CreatedAt);
public sealed record OrderLineLookupDto(int OrderLineId, int OrderId, int ProductId, string ProductCode,
    string Color, string SizeCode, int OrderedQty);
public sealed record ProductLookupDto(int ProductId, string ProductCode);
