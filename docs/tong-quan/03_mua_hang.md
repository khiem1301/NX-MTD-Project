# 3. Mua hàng

← [Mục lục tổng quan](../TONG_QUAN_HE_THONG.md)

**FE:** `purchase` · **BE:** PurchaseModule  
**Cập nhật:** 2026-11-19

---

## Chức năng

| Chức năng | Mô tả | Vai trò |
|---|---|---|
| Nhà cung cấp | Unique SĐT/email (chéo khách) | Admin |
| Đơn mua | N ngày giao; nhận / thiếu / chốt không bù | Admin / QD |
| Thanh toán | Nhiều lần (`PurchasePayment`); ActualAmount khi CLOSED_SHORT; Thanh toán nốt | Kế toán |

---

## Thanh toán (tóm tắt)

- Tổng lần trả ≤ tổng đơn (hoặc `ActualAmount` nếu chốt không bù).  
- Chốt không bù: KT nhập tổng giá trị thực tế; trả ≥ thực tế → PAID.  
- Sửa lần trả trong 24 giờ kèm lý do.

---

## Liên kết

- [Đơn hàng](02_don_hang_ma_hang.md) · [Kho](04_kho.md) · Handbook [02](../huong-dan-nghiep-vu/02_mua_hang.md)
