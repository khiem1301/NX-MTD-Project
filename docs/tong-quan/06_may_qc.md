# 6. May & QC

← [Mục lục tổng quan](../TONG_QUAN_HE_THONG.md)

**FE:** `production`, `piece-movement`, `kpi`, `fg-handover`  
**BE:** ProductionModule · **Cập nhật:** 2026-11-19

---

## Chức năng

| Chức năng | Ghi chú |
|---|---|
| Công đoạn / duyệt đơn giá | Excel có nhóm/chi tiết/cuối; Admin duyệt đơn giá |
| Chia tổ / KPI | Cổng `TEAM_ORDER_PROGRESS_GATE_PCT`; kết thúc đơn lệch = cảnh báo |
| Giao SL theo ngày | CN xác nhận; **hàng loạt ≤ 100**; tự xác nhận 60 phút |
| Sản lượng / phiếu lỗi / QC / bàn giao TP | Như trước (lỗi 24h, CN chỉ xem) |
| Trả hàng | Tổ may trả NVL + BTP + phế phẩm |

---

## Liên kết

- Handbook [05](../huong-dan-nghiep-vu/05_may_qc.md)
