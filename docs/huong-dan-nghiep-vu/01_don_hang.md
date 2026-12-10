# 01 · Đơn hàng & mã hàng

> Cập nhật: 2026-11-19

## Nghiệp vụ là gì?

Mở đơn khách, gắn mã hàng (định mức, bìa + khổ), khai NVL đơn và lịch giao **N ngày**. Nhiều bước hỗ trợ **nhập Excel** (xem trước / sửa sheet rồi lưu).

---

## Ai dùng? (quyền mới)

| Vai trò | Việc |
|---|---|
| Admin | Khách, mã hàng (Excel đủ phần), tạo/sửa đơn, NVL đơn |
| Quản đốc | Xem đơn; **nhập Excel định mức + bìa** từ tab Bìa cắt (không form sửa tay định mức) |
| Kế toán | Mã hàng: **chỉ xem** định mức (không Lưu / không thêm NVL) |

---

## Chi tiết màn hình

### Khách hàng · `/admin/customers` · Admin

- SĐT / email **không trùng** bất kỳ khách hoặc NCC nào (kể cả đã ngừng).

### Mã hàng · `/admin/products` (Admin) · `/accounting/products` (KT xem)

| Điểm | Chi tiết |
|---|---|
| Form thêm/sửa | Chọn file Excel cho Thành phần, Định mức, Nhóm bìa, Bìa cắt (, NVL đơn nếu từ đơn) |
| Nhiều sheet | Popup kiểm tra: mỗi sheet một tab, sửa dòng lỗi, **Xác nhận** rồi Lưu |
| NVL chưa có trong danh mục | Cảnh báo; hỏi có **thêm vào danh mục** khi lưu không |
| File mẫu | Nút **Tải file mẫu** — server dựng từ dữ liệu đang mở hoặc dòng ví dụ |
| Thêm mới | Bắt buộc có dữ liệu Excel đủ mục quy định trước khi Lưu |
| Khổ bìa | Bắt buộc, ≤ 3,5 m; cảnh báo nếu > khổ vải |
| Xóa dòng định mức | Chưa dùng chứng từ → xóa; đã dùng → **ẩn** (`Status`), không chọn cho chứng từ mới |
| Tạo nhiều mã từ Excel ở danh sách | **Đã bỏ** (sheet Mã hàng trong file chung form vẫn điền mã/tên/mô tả) |

### Đơn hàng · `/admin/orders` · `/manager/orders`

- Nhập dòng màu×size từ Excel (xem trước → áp vào form → Lưu như tay).
- Ô **Màu** chỉ gợi ý màu đã có của **đúng mã hàng** đang chọn.
- Tab **NVL của đơn**: nhập Excel (Mã NVL, Số cần, Khách cấp, Ghi chú); cột Khách đã giao / Đã mua về / Còn thiếu.
- Lịch khách giao: **N lần = N ngày**.

---

## Checklist

- [ ] Khách không trùng SĐT/email  
- [ ] Mã hàng / định mức / bìa hợp lệ (Excel hoặc tay đúng quyền)  
- [ ] Đơn + màu×size + NVL + lịch giao  
