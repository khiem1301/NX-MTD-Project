# 02 · Mua hàng

> Cập nhật: 2026-11-19

## Nghiệp vụ là gì?

Đặt mua NVL → nhận hàng kho → Kế toán ghi **thanh toán nhiều lần**. Đơn **Chốt không bù** cần nhập **Tổng giá trị thực tế**; có thể **Thanh toán nốt** phần còn lại.

---

## Chi tiết màn hình

### Nhà cung cấp · `/suppliers` · Admin

SĐT / email không trùng với khách hoặc NCC khác.

### Đơn mua NVL · `/purchase-orders` · Admin, Quản đốc

- N lần giao = N ngày.
- Theo dõi nhận / thiếu / chốt không bù.

### Thanh toán đơn mua · `/purchase-payments` · Kế toán

| Quy tắc | Chi tiết |
|---|---|
| Nhiều lần | Mỗi lần một dòng `PurchasePayment`; sửa trong **24 giờ** kèm lý do; không xóa |
| Trần | Tổng các lần ≤ mốc phải trả (tổng đơn, hoặc **ActualAmount** nếu Chốt không bù) |
| Chốt không bù | Bắt buộc nhập **Tổng giá trị thực tế** (> 0, ≤ tổng đơn; gợi ý theo số đã nhận × đơn giá). Trả ≥ thực tế → Đã thanh toán; ít hơn → Thanh toán một phần |
| Thanh toán nốt | Nút trên đơn `PARTIALLY_PAID`: mặc định = còn phải trả, không vượt |
| Validate lúc Lưu | Số lần trả không vượt mốc |

---

## Checklist

- [ ] NCC hợp lệ (không trùng liên hệ)  
- [ ] Đơn mua + lịch N ngày  
- [ ] Thanh toán / thanh toán nốt / ActualAmount khi chốt thiếu  
