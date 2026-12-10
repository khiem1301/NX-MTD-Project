# 4. Kho NVL / BTP / TP

← [Mục lục tổng quan](../TONG_QUAN_HE_THONG.md)

**FE:** `warehouse`, `material-return`, `stocktake`, `fg-handover`, `dispatch`  
**BE:** WarehouseModule · **Cập nhật:** 2026-11-19

---

## Ba kho

MATERIAL (FABRIC/TRIM/**SCRAP**) · SEMI_FINISHED · FINISHED — qua `usp_Stock_Post`.

**NVL:** bỏ `Category`; `MaterialType` là cột chọn thẳng (DEV-ALL-134).

---

## Chức năng chính

| Chức năng | Vai trò / ghi chú |
|---|---|
| Danh mục NVL | Loại + khổ vải |
| NVL chờ nhận | Tab khách / NCC / giao bù |
| Phiếu nhập / thiếu NVL | Thủ kho / QD |
| Phiếu cấp | Hoàn thành đơn xin khi tổ nhận |
| Trả hàng về kho | Cắt theo lệnh; may NVL+BTP; phế phẩm |
| Xuất hàng | Cách giao + xe công ty tạo chuyến |
| Tồn / NXT / Kiểm kê | Tab NXT trong Tồn |

---

## Liên kết

- Handbook [03](../huong-dan-nghiep-vu/03_kho.md) · [06 giao hàng](../huong-dan-nghiep-vu/06_giao_hang.md)
