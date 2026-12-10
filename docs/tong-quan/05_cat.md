# 5. Cắt

← [Mục lục tổng quan](../TONG_QUAN_HE_THONG.md)

**Menu nhóm:** Cắt (+ Kho trả hàng)  
**FE:** `cutting`, `material-return` · **BE:** WarehouseModule (WorkOrder, CuttingLay, CutHandover)  
**Cập nhật:** 2026-11-17

---

## Chức năng

| Chức năng | Mô tả | Vai trò |
|---|---|---|
| Lệnh cắt | Theo đơn/mã; ước vải theo khổ; cột còn lên lệnh được | Quản đốc / Admin; TT cắt xem |
| Xin / cấp vải | Đơn Xin NVL → phiếu cấp → tổ nhận | TT cắt → Thủ kho |
| Bàn cắt | SL sau cắt màu×size; mét từng vải | TT / TP cắt |
| Bàn giao BTP | Vào kho SEMI_FINISHED | TT cắt → Thủ kho |
| Trả hàng về kho | NVL theo lệnh cắt + phế phẩm | TT cắt / Thủ kho |
| Cắt bù | Từ phiếu lỗi Scrap → đơn Cắt bù → lệnh mới | TT may → Quản đốc |

---

## Ước vải / ghép bìa (DEV-ALL-104, 105)

- Chỉ dùng bìa có khổ ≤ khổ vải; không còn bìa vừa → “Chưa tính được”.
- k = ⌊khổ vải ÷ khổ bìa⌋ ≥ 2 → trải **k bìa song song** / lớp (không trừ biên).
- Lập lệnh vượt “còn lên lệnh được”: **cảnh báo**, vẫn lưu (DEV-ALL-108).

---

## Quy tắc bàn cắt

- Cắt cả bộ: đủ mọi vải của màu áo (`CuttingLayFabric`).
- Cắt bù / lẻ: theo chi tiết tương ứng.
- Nhập thẳng SL sau cắt + mét đã dùng (không nhập số lớp / chiều dài bàn kiểu cũ).

---

## Liên kết

- [Đơn hàng / bìa](02_don_hang_ma_hang.md) · [Kho](04_kho.md) · [May](06_may_qc.md) · Handbook: [04_cat.md](../huong-dan-nghiep-vu/04_cat.md)
