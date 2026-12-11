# 10 · Lương & tài chính

> Cập nhật: 2026-11-19

## Nghiệp vụ là gì?

Lương tính ngoài app (Excel) → nhập bảng lương → Admin duyệt.  
**Kế toán** còn: thanh toán **đơn mua**, màn mới **Thanh toán đơn hàng**, chi phí tháng, doanh thu, sổ xe, báo cáo; Admin xem hòa vốn / tổng hợp chi phí.

---

## Chi tiết màn hình — Lương

| Menu | Path | Role |
|---|---|---|
| Bảng lương | `/payrolls` | Kế toán |
| Duyệt bảng lương | `/payrolls/approval` | Admin |
| Phiếu lương của tôi | `/my/payslips` | all |
| Sản lượng ước tính | `/my/estimated-pay` | Công nhân |

Hệ thống **không tự tính lương** trong app — xuất dữ liệu → Excel → nhập lại → duyệt.

---

## Thanh toán đơn hàng (mới)

| | |
|---|---|
| **Menu** | Thanh toán đơn hàng |
| **Path** | `/accounting/order-payments` |
| **Role** | Kế toán |

| Thao tác | Chi tiết |
|---|---|
| Chốt giá trị | `FinalAmount` cả đơn — **cho phép âm** (đền hợp đồng); bắt buộc lý do |
| Nhiều lần trả | Dương = khách trả mình; âm = mình trả khách |
| Trần | Tổng lần trả nằm giữa 0 và giá trị chốt |
| Sửa | Trong 24 giờ kèm lý do; không xóa lần trả |
| Trạng thái hiện | Chưa chốt / Chưa thanh toán / Thanh toán một phần / Đã tất toán |
| Riêng tư | Không lộ đơn giá gia công cho Kế toán qua màn này |

Thanh toán **đơn mua**: [02 · Mua hàng](02_mua_hang.md).

---

## Chi phí · Doanh thu · Hòa vốn · Báo cáo

| Menu | Path | Role |
|---|---|---|
| Chi phí tháng | `/monthly-costs` | Kế toán |
| Doanh thu | `/revenue` · `/admin/revenue` | KT · Admin |
| Hòa vốn & giá trị thặng dư | `/admin/break-even` | Admin |
| Tổng hợp chi phí | `/admin/cost-summary` | Admin |
| Báo cáo kế toán | `/accountant/accounting-reports` | Kế toán |
| Sổ xe | `/accounting/vehicle-log` | Kế toán |

---

## Checklist

- [ ] Công + SL chốt trước lương  
- [ ] Bảng lương duyệt  
- [ ] Đơn hàng đã chốt giá trị / thanh toán (nếu cần)  
- [ ] Đơn mua đã thanh toán / ActualAmount khi chốt thiếu  
