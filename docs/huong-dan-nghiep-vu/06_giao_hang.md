# 06 · Giao hàng

> Cập nhật: 2026-11-19

## Nghiệp vụ là gì?

Lập phiếu xuất → Thủ kho **xuất kho** (chọn cách giao; xe công ty thì tạo luôn chuyến) → Kế toán xác nhận khách nhận / sổ xe / ảnh biên bản.

---

## Chi tiết màn hình

### Phiếu xuất hàng · `/warehouse/dispatch-notes`

| Bước xuất kho | Chi tiết |
|---|---|
| Cách giao | **Khách tự lấy** hoặc **Xe công ty giao** (bắt buộc khi đã xuất) |
| Xe công ty | Chọn xe đang rảnh, tài xế, km lúc đi → hệ thống tạo chuyến `STARTED` gắn phiếu |
| Ảnh | Bắt buộc ảnh phiếu xuất đã ký trước khi xuất |
| Giới hạn ảnh | **5 ảnh / từng nhóm** (Purpose): Thủ kho chỉ tải phiếu đã ký; Kế toán chỉ tải biên bản giao |

### Sổ xe và nhiên liệu · `/accounting/vehicle-log` · Kế toán

- Chuyến có thể sinh từ lúc Thủ kho xuất (xe công ty).
- Kết thúc chuyến: **km cuối phải > km đầu** (báo lỗi dưới ô, không tự kẹp số).

---

## Checklist

- [ ] Đủ TP + phiếu xuất đúng đơn  
- [ ] Đã chọn cách giao / xe nếu cần  
- [ ] Ảnh đúng nhóm + khách nhận / sổ xe  
