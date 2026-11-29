namespace NX_MTD.Domain.Constants;

/// <summary>Giá trị khớp CHECK constraint trong DB. Không tự đặt chuỗi khác.</summary>
public static class WarehouseTypes
{
    public const string Material = "MATERIAL";
    public const string SemiFinished = "SEMI_FINISHED";
    public const string Finished = "FINISHED";

    public static readonly IReadOnlyList<string> All = new[] { Material, SemiFinished, Finished };
}

public static class StockDocTypes
{
    public const string MaterialReceipt = "MATERIAL_RECEIPT";
    public const string MaterialIssue = "MATERIAL_ISSUE";
    public const string MaterialReturn = "MATERIAL_RETURN";
    public const string CutHandover = "CUT_HANDOVER";
    public const string FgHandover = "FG_HANDOVER";
    public const string DispatchNote = "DISPATCH_NOTE";
    public const string Stocktake = "STOCKTAKE";
}

/// <summary>ProductComponent.ComponentType (CK_PC_Type): chi tiết cắt từ vải hay phụ liệu cấp thẳng cho tổ may.</summary>
public static class ComponentTypes
{
    public const string Panel = "PANEL";
    public const string Trim = "TRIM";
}

public static class MaterialTypes
{
    public const string Fabric = "FABRIC";
    public const string Trim = "TRIM";

    /// <summary>NVL phế phẩm (vải vụn, kim gãy…): chỉ để tổ cắt / tổ may trả về kho, đơn vị tự chọn (DEV-ALL-112).</summary>
    public const string Scrap = "SCRAP";

    /// <summary>Phế phẩm tính theo đơn vị này thì được lẻ tối đa 3 chữ số sau dấu phẩy; đơn vị khác (cái…) là số nguyên.</summary>
    public const string ScrapDecimalUnit = "kg";

    /// <summary>Vải luôn tính theo mét, không chọn đơn vị khác (DEV-ALL-46).</summary>
    public const string FabricUnit = "m";


    /// <summary>Các loại hợp lệ (CHECK constraint CK_Material_Type của bảng Material).</summary>
    public static readonly IReadOnlyList<string> All = new[] { Fabric, Trim, Scrap };

    public static bool IsValid(string? materialType) => materialType is not null && All.Contains(materialType);
}

/// <summary>Giới hạn của Mã NVL (cột VARCHAR(30): chữ có dấu sẽ hỏng khi lưu).</summary>
public static class MaterialLimits
{
    public const int MaxCodeLength = 30;
    public const int MaxNameLength = 200;
}

public static class MaterialStatuses
{
    public const string Active = "ACTIVE";
    public const string Discontinued = "DISCONTINUED";
}

public static class TeamTypes
{
    public const string Office = "OFFICE";
    public const string Cutting = "CUTTING";
    public const string Sewing = "SEWING";
}

public static class OrderStatuses
{
    public const string New = "NEW";
    public const string InProduction = "IN_PRODUCTION";
    public const string InDelivery = "IN_DELIVERY";
    public const string PartiallyDelivered = "PARTIALLY_DELIVERED";
    public const string Cancelled = "CANCELLED";
    public const string Stopped = "STOPPED";
    public const string Delivered = "DELIVERED";
    public const string Completed = "COMPLETED";

    /// <summary>Đơn đã đóng thì không lập thêm phiếu kho / lệnh cắt.</summary>
    public static readonly IReadOnlyList<string> Closed = new[] { Cancelled, Stopped, Delivered, Completed };

    /// <summary>D27: đang sản xuất / giao thì chỉ sửa số lượng, đơn giá, thêm dòng.</summary>
    public static readonly IReadOnlySet<string> LimitedEdit = new HashSet<string> { InProduction, InDelivery, PartiallyDelivered };

    /// <summary>Được dừng (bắt buộc lý do).</summary>
    public static readonly IReadOnlySet<string> Stoppable = LimitedEdit;

    /// <summary>JOB-04 theo dõi nguy cơ trễ: đơn đã giao một phần vẫn còn hàng phải làm nên vẫn tính.</summary>
    public static readonly IReadOnlySet<string> DelayTracked = LimitedEdit;

    /// <summary>Mặc định của tra cứu cho luồng khác: đơn còn đang chạy.</summary>
    public static readonly IReadOnlySet<string> Running = new HashSet<string> { New, InProduction, InDelivery, PartiallyDelivered };
}

public static class ReceiptStatuses
{
    public const string Pending = "PENDING";
    public const string Confirmed = "CONFIRMED";
    public const string Returned = "RETURNED";
}

public static class ReceiptTypes
{
    public const string New = "NEW";
    public const string Supplementary = "SUPPLEMENTARY";
}

/// <summary>Request.ShortageResolution (CK_Request_Shortage): cách Quản đốc xử lý hàng thiếu / lỗi khi nhập.</summary>
/// <summary>Lọc tồn kho NVL: chỉ NVL không nằm trong "NVL của đơn" nào (mua dự trữ dùng chung).</summary>
public static class MaterialOrderScopes
{
    public const string NoOrder = "NO_ORDER";
}

public static class ShortageResolutions
{
    public const string Replenish = "REPLENISH";
    public const string NoReplenish = "NO_REPLENISH";
}

public static class MaterialSources
{
    public const string Customer = "CUSTOMER";
    public const string Supplier = "SUPPLIER";
}

public static class IssueStatuses
{
    public const string PendingReceipt = "PENDING_RECEIPT";
    public const string Received = "RECEIVED";
    public const string Rejected = "REJECTED";
}

/// <summary>Kết quả kiểm vải khi lập lệnh cắt theo kích thước chi tiết (chỉ cảnh báo, không chặn).</summary>
public static class FabricCheckStatuses
{
    public const string Enough = "Enough";
    public const string Short = "Short";
    public const string Unknown = "Unknown";
}

public static class WorkOrderStatuses
{
    public const string Open = "OPEN";
    public const string Cutting = "CUTTING";
    /// <summary>Tự động khi BTP đã vào kho (phiếu bàn giao được xác nhận) đủ số kế hoạch của mọi dòng; cắt thiếu thì Quản đốc đóng lệnh (DEV-ALL-52).</summary>
    public const string Completed = "COMPLETED";
    public const string Cancelled = "CANCELLED";

    public static readonly IReadOnlyList<string> All = new[] { Open, Cutting, Completed, Cancelled };

    /// <summary>
    /// Lệnh còn làm việc được: nhập bàn cắt, bàn giao BTP, xin và cấp vải. Lệnh Hoàn thành vẫn làm tiếp được (cắt thêm, bù phần thiếu); chỉ lệnh Hủy là khóa.
    /// </summary>
    public static bool AllowsWork(string status) => status is Open or Cutting or Completed;
}

public static class CuttingLayStatuses
{
    public const string Recorded = "RECORDED";
    public const string Locked = "LOCKED";
    public static readonly IReadOnlyList<string> All = new[] { Recorded, Locked };
}

public static class HandoverStatuses
{
    public const string Pending = "PENDING";
    public const string Confirmed = "CONFIRMED";
    public const string Rejected = "REJECTED";
    public const string Cancelled = "CANCELLED";
}

/// <summary>VehicleTrip.Status (CK_VT_Status).</summary>
public static class TripStatuses
{
    public const string Started = "STARTED";
    public const string Completed = "COMPLETED";
}

/// <summary>Stocktake.Status (CK_Stocktake_Status).</summary>
public static class StocktakeStatuses
{
    public const string PendingApproval = "PENDING_APPROVAL";
    public const string Approved = "APPROVED";
    public const string Returned = "RETURNED";

    public static readonly IReadOnlyList<string> All = new[] { PendingApproval, Approved, Returned };
}

/// <summary>WorkAllocation.MovementType (CK_WA_Type): tổ trưởng giao việc (kèm BTP) cho công nhân hoặc thu hồi lại.</summary>
public static class PieceMovementTypes
{
    public const string Handover = "HANDOVER";
    public const string Retrieval = "RETRIEVAL";
}

/// <summary>WorkAllocation.RetrievalReason (CK_WA_Retr).</summary>
public static class RetrievalReasons
{
    public const string OperationChanged = "OPERATION_CHANGED";
    public const string WorkerAbsent = "WORKER_ABSENT";
    public const string StyleFinished = "STYLE_FINISHED";
    /// <summary>Cuối ngày công nhân chưa làm hết phần được giao: tổ trưởng hoặc hệ thống thu hồi phần còn lại.</summary>
    public const string EndOfDay = "END_OF_DAY";
    /// <summary>Tổ trưởng hạ số giao của ngày xuống.</summary>
    public const string Adjusted = "ADJUSTED";

    public static readonly IReadOnlyList<string> All = new[] { OperationChanged, WorkerAbsent, StyleFinished };
}

/// <summary>WorkAllocation.ConfirmMode (CK_WA_Mode): công nhân tự xác nhận hoặc tổ trưởng xác nhận hộ.</summary>
public static class ConfirmModes
{
    public const string Worker = "WORKER";
    public const string OnBehalf = "ON_BEHALF";
    /// <summary>Tổ trưởng giao việc theo ngày: phiếu ghi xong là CONFIRMED, không chờ công nhân.</summary>
    public const string Leader = "LEADER";
    /// <summary>Hệ thống tự xác nhận phiếu giao quá hạn chờ công nhân (DEV-ALL-101); trước đây dùng cho tự thu hồi cuối ngày.</summary>
    public const string System = "SYSTEM";
}

/// <summary>DEV-ALL-101: phiếu giao việc chờ công nhân xác nhận quá số phút này (tính từ lúc ghi) thì hệ thống tự xác nhận đủ số.</summary>
public static class AllocationAutoConfirmWindow
{
    public const int Minutes = 60;
}

/// <summary>
/// DispatchNote.Status (CK_DN_Status). Giao hàng luôn thành công (GBR-24): không có giao thất bại, không có giao một phần,
/// khách nhận đúng số xuất (DEV-ALL-70).
/// </summary>
public static class DispatchStatuses
{
    public const string Pending = "PENDING";
    public const string Rejected = "REJECTED";
    public const string Cancelled = "CANCELLED";
    public const string InDelivery = "IN_DELIVERY";
    public const string Delivered = "DELIVERED";

    public static readonly IReadOnlySet<string> All = new HashSet<string> { Pending, Rejected, Cancelled, InDelivery, Delivered };

    /// <summary>Phiếu đã hoặc đang chiếm số hàng của đơn (tính vào tổng đã xuất).</summary>
    public static readonly IReadOnlySet<string> Issuing = new HashSet<string> { Pending, InDelivery, Delivered };
}

/// <summary>DispatchNote.DeliveryMethod (CK_DN_DeliveryMethod) — DEV-ALL-127.</summary>
public static class DeliveryMethods
{
    public const string CustomerPickup = "CUSTOMER_PICKUP";
    public const string CompanyVehicle = "COMPANY_VEHICLE";

    public static readonly IReadOnlySet<string> All = new HashSet<string> { CustomerPickup, CompanyVehicle };
}

public static class ShiftCodes
{
    public const string Morning = "MORNING";
    public const string Afternoon = "AFTERNOON";
    public const string Overtime = "OVERTIME";
    /// <summary>Mã lưới xem tổng cả ngày (không phải ca lưu DB).</summary>
    public const string AllDay = "ALL";

    public static readonly IReadOnlyList<string> All = new[] { Morning, Afternoon, Overtime };
}

// RequestTypes, RequestStatuses: RequestConstants.cs. SettingKeys: AttendanceCodes.cs (một nơi cho mọi luồng).

/// <summary>Tiền tố mã phiếu: TIỀN TỐ-yyyyMMdd-STT.</summary>
public static class DocumentPrefixes
{
    public const string MaterialReceipt = "PN";
    public const string MaterialIssue = "PC";
    public const string WorkOrder = "LC";
    public const string CutHandover = "BG";
    public const string FgHandover = "TP";
    public const string DispatchNote = "XH";
    public const string MaterialReturn = "TV";
    public const string Stocktake = "KK";
    public const string PurchaseOrder = "DM";
}

public static class PurchaseOrderStatuses
{
    public const string PendingFinalisation = "PENDING_FINALISATION";
    public const string Unpaid = "UNPAID";
}

/// <summary>DEV-ALL-102: khổ vải (Material.WidthM) và khổ bìa (ProductMarker.WidthM), mét: lớn hơn 0, tối đa 3,5 m, 2 số lẻ (DECIMAL(4,2)).</summary>
public static class WidthLimits
{
    public const decimal MaxM = 3.5m;
    public const int Decimals = 2;
}

/// <summary>Số lần giao dự kiến (NVL khách cấp, đơn mua, giao bù): từ 1 đến <see cref="MaxCount"/>.</summary>
public static class DeliveryLimits
{
    public const short MaxCount = 99;
}
