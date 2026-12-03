using System;
using System.Collections.Generic;

namespace NX_MTD.Domain.Entities;

/// <summary>
/// Đơn hàng gia công
/// </summary>
public partial class CustomerOrder
{
    public int OrderId { get; set; }

    public string OrderCode { get; set; } = null!;

    public int CustomerId { get; set; }

    public DateOnly ReceivedDate { get; set; }

    public DateOnly DueDate { get; set; }

    public string MaterialStatus { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateOnly? DelayRiskSince { get; set; }

    public bool? IsDelayRisk { get; set; }

    public string? StopReason { get; set; }

    /// <summary>Giá trị chốt cả đơn do Kế toán nhập (có thể âm = mình phải đền hợp đồng); null = chưa chốt (DEV-ALL-137).</summary>
    public decimal? FinalAmount { get; set; }

    /// <summary>DEV-ALL-185: lúc Kế toán nhập giá trị chốt (giá trị thực tế của đơn) lần đầu; sửa được trong 24 giờ kể từ lúc này.</summary>
    public DateTime? FinalAmountSetAt { get; set; }

    public string? FinalAmountReason { get; set; }

    /// <summary>Địa chỉ giao hàng của đơn (nhập lúc tạo đơn, mặc định theo địa chỉ khách; phiếu xuất lấy sẵn từ đây).</summary>
    public string DeliveryAddress { get; set; } = string.Empty;

    public string? Note { get; set; }

    /// <summary>DEV-ALL-224: % tiền gia công của đơn được chi mua NVL; null = không đặt ngưỡng.</summary>
    public decimal? MaterialBudgetPercent { get; set; }

    /// <summary>DEV-ALL-224: % đơn giá CMT được chi trả công, áp cho mọi mã hàng của đơn; null = không đặt.</summary>
    public decimal? LaborBudgetPercent { get; set; }

    /// <summary>Số lần khách dự kiến giao NVL của cả đơn (DEV-ALL-95); một phiếu khách cấp thường đã xác nhận là một lần.</summary>
    public short? CustomerDeliveryCount { get; set; }

    /// <summary>Ngày khách dự kiến giao NVL; giao từ 2 lần trở lên: ngày giao từ.</summary>
    public DateOnly? CustomerDeliveryDate { get; set; }

    /// <summary>Giao từ 2 lần trở lên: ngày giao đến.</summary>
    public DateOnly? CustomerDeliveryDateTo { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public byte[] RowVer { get; set; } = null!;

    public virtual Customer Customer { get; set; } = null!;

    public virtual ICollection<DispatchNote> DispatchNotes { get; set; } = new List<DispatchNote>();

    public virtual ICollection<FgHandover> FgHandovers { get; set; } = new List<FgHandover>();

    public virtual ICollection<KpiTarget> KpiTargets { get; set; } = new List<KpiTarget>();

    public virtual ICollection<MaterialIssue> MaterialIssues { get; set; } = new List<MaterialIssue>();

    public virtual ICollection<MaterialReceipt> MaterialReceipts { get; set; } = new List<MaterialReceipt>();

    public virtual ICollection<OperationAssignment> OperationAssignments { get; set; } = new List<OperationAssignment>();

    public virtual ICollection<OrderLine> OrderLines { get; set; } = new List<OrderLine>();

    public virtual ICollection<OrderPayment> OrderPayments { get; set; } = new List<OrderPayment>();

    public virtual ICollection<ProductMarker> ProductMarkers { get; set; } = new List<ProductMarker>();

    public virtual ICollection<OrderMaterial> OrderMaterials { get; set; } = new List<OrderMaterial>();

    public virtual ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();

    public virtual ICollection<Request> Requests { get; set; } = new List<Request>();

    public virtual ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();
}
