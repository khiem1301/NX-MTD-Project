# 03 · Kho

> Cập nhật: 2026-11-19

## Nghiệp vụ là gì?

Ba kho NVL / BTP / TP. Nhận → nhập → cấp (đơn xin hoàn thành khi tổ **nhận**) → trả hàng/phế phẩm. Danh mục NVL chọn thẳng **Loại** (không còn nhóm Category).

---

## Chi tiết màn hình

### Danh mục NVL · `/warehouse/materials`

| Điểm | Chi tiết |
|---|---|
| Loại | **FABRIC / TRIM / SCRAP** — người dùng chọn trực tiếp |
| Đã bỏ | Ô / cột **Nhóm (Category)** |
| Vải | Khổ (m) ≤ 3,5 |
| SCRAP | Chỉ trả về kho; không xin / cấp / NVL đơn |

### NVL chờ nhận · Phiếu nhập · Thiếu NVL · Phiếu cấp · Tồn · Kiểm kê

Giữ như trước (tab giao bù; cấp vượt chỉ cảnh báo; NXT là tab của Tồn kho). Xem chi tiết quy tắc cấp/nhận đơn xin ở [07 · Đơn từ](07_don_tu.md).

### Trả hàng về kho · `/warehouse/material-returns`

Tổ cắt: NVL theo lệnh cắt + phế phẩm.  
Tổ may: NVL (tổng nhận) + BTP theo đơn–màu–size + phế phẩm.

---

## Checklist

- [ ] Loại NVL đúng (FABRIC/TRIM/SCRAP)  
- [ ] Nhập / cấp / tổ đã nhận phiếu  
- [ ] Trả hàng / phế phẩm đã kho nhận  
