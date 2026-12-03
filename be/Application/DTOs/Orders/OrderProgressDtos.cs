namespace NX_MTD.Application.DTOs;

/// <summary>Một dòng tổng hợp tiến độ của một đơn hàng (cộng các dòng đơn trong vw_OrderLineProgress).</summary>
public sealed record OrderProgressDto(
    int OrderId, string OrderCode, string CustomerName, DateOnly DueDate, int DaysLeft, string Status, string MaterialStatus,
    bool IsDelayRisk, DateOnly? DelayRiskSince, int OrderedQty, int CutQty, int CutHandedToWarehouseQty, int IssuedToSewingQty,
    int FinishedQty, int FinishedReceivedQty, int DeliveredQty, int ReworkQty, int ScrapQty, decimal DefectRatePct,
    int PurchaseCount = 0, int PurchaseDoneCount = 0, decimal PurchasePct = 0);
// DEV-ALL-220 (chỉ điền ở tiến độ một đơn): PurchaseCount = số NVL của đơn cần mua; PurchaseDoneCount = số NVL đã mua về đủ;
// PurchasePct = trung bình (đã mua về ÷ cần mua, tối đa 100%) của các NVL đó, vì đơn vị mỗi NVL khác nhau nên không cộng số lượng.
