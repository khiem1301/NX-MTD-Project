# 11. Lương & tài chính

← [Mục lục tổng quan](../TONG_QUAN_HE_THONG.md)

**FE:** `payroll`, `order-payment`, `purchase` (payments), `monthly-cost`, `revenue`, `break-even`, `cost-summary`, `accounting-reports`, `vehicle-log`  
**Cập nhật:** 2026-11-19

---

## Chức năng

| Chức năng | Mô tả | Vai trò |
|---|---|---|
| Bảng lương | Import Excel → Admin duyệt | Kế toán; Admin duyệt |
| Phiếu lương / ước lương | Xem phiếu đã duyệt; ước theo SL | Mọi người / CN |
| **Thanh toán đơn hàng** | Chốt `FinalAmount` (âm được) + nhiều lần `OrderPayment` | Kế toán |
| Thanh toán đơn mua | Nhiều lần; ActualAmount; Thanh toán nốt | Kế toán |
| Chi phí tháng / Doanh thu | Import / theo TP | Kế toán; Admin |
| Hòa vốn / Tổng hợp chi phí | Dữ liệu mật | **Chỉ Admin** |
| Báo cáo kế toán / Sổ xe | Xuất BC; chuyến (kể cả từ xuất kho) | Kế toán |

---

## Liên kết

- [May](06_may_qc.md) · [Mua](03_mua_hang.md) · [Giao hàng](07_giao_hang.md) · Handbook [10](../huong-dan-nghiep-vu/10_luong_tai_chinh.md)
