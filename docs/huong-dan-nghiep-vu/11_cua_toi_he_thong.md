# 11 · Của tôi & hệ thống

> Cập nhật: 2026-11-19

## Phần A — Màn cá nhân

| Menu | Path | Role |
|---|---|---|
| Hồ sơ của tôi | `/profile` | all |
| Thông báo | `/notifications` | all |
| Ngày công / Suất ăn / Phiếu lương / SL ước tính | `/my/...` | theo role |
| Sản lượng công đoạn được giao | `/my-piece-movements` | CN may — xác nhận **hàng loạt** |
| Phiếu lỗi của tôi | `/my-defects` | CN may — chỉ xem |
| Đơn từ của tôi | `/requests` | hầu hết |

### Hồ sơ của tôi (DEV-ALL-114)

- Mọi vai trò **tự sửa** ngày sinh và số điện thoại (`PUT common/profile`).
- **Đổi mật khẩu** gộp trong cùng hộp thoại Sửa (không còn card/menu đổi MK riêng).
- Các trường khác vẫn do Admin / Quản đốc sửa ở màn Nhân viên.

### Thông báo

Có **modal** khi mở một số thông báo quan trọng (giao việc, kết thúc đơn…).

---

## Phần B — Hệ thống

| Menu | Path | Role |
|---|---|---|
| Nhật ký thay đổi | `/admin/audit-logs` | Admin |
| Giờ chốt suất ăn | `/admin/meal-settings` | Admin |

| Tham số / job | Ý nghĩa |
|---|---|
| `TEAM_ORDER_PROGRESS_GATE_PCT` | Cổng tiến độ tổ–đơn |
| Job tự xác nhận giao việc | PENDING > 60 phút → SYSTEM |
| Agent RJ | Sync chấm công trên PC xưởng |

---

## Checklist

- [ ] User tự cập nhật được NS / SĐT / MK  
- [ ] CN xác nhận giao việc (lẻ hoặc hàng loạt)  
- [ ] Audit cho thao tác nhạy cảm  
