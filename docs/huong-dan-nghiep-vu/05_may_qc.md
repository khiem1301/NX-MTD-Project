# 05 · May & QC

> Cập nhật: 2026-11-19

## Nghiệp vụ là gì?

Chia tổ → KPI → đơn giá đã duyệt → xin BTP → phân công → giao việc ngày (**CN xác nhận**, có hàng loạt / tự 60 phút) → sản lượng → phiếu lỗi → QC → bàn giao TP.

---

## Chi tiết màn hình (điểm cập nhật)

### Công đoạn · `/operations` · Duyệt đơn giá · `/admin/piece-rates`

- Nhập Excel công đoạn: thêm cột tùy chọn **NHÓM CÔNG ĐOẠN**, **CHI TIẾT**, **CUỐI**.
- Admin chủ yếu **xem** + duyệt đơn giá; Kế toán vẫn vào màn công đoạn theo menu.

### Giao sản lượng theo ngày · `/warehouse/piece-movements`

Phần giao thêm chờ CN; TT xác nhận hộ có cảnh báo; tự xác nhận sau 60 phút.

### Sản lượng công đoạn được giao · `/my-piece-movements` · CN

| Điểm | Chi tiết |
|---|---|
| Xác nhận hàng loạt | Chọn nhiều phiếu chờ (≤ 100) → một popup |
| Số / lý do | Sửa số từng phiếu; lệch bắt buộc lý do; có **lý do chung** |
| Transaction | Một phiếu lỗi → **không lưu phiếu nào** |
| Từ chối | Vẫn từng phiếu |

### Phiếu lỗi · QC · Bàn giao TP · Trả hàng

Giữ quy tắc 24h / không khiếu nại / kết thúc đơn chỉ cảnh báo — xem bản trước + [03 · Kho](03_kho.md).

---

## Checklist

- [ ] Đơn giá duyệt + chia tổ  
- [ ] Giao việc đã xác nhận (lẻ / hàng loạt / hết 60 phút)  
- [ ] SL → QC → bàn giao TP  
