# 12. Hệ thống dùng chung & module kỹ thuật

← [Mục lục tổng quan](../TONG_QUAN_HE_THONG.md)

---

## Chức năng dùng chung

| Chức năng | Mô tả |
|---|---|
| Đăng nhập / JWT | Username + mật khẩu; refresh token |
| Thông báo in-app | Theo vai trò / sự kiện nghiệp vụ |
| Đính kèm ảnh | Chứng từ nhập/xuất/thanh toán/xuất hàng (không link công khai) |
| Nhật ký AuditLog | Thay đổi quan trọng cùng transaction (GBR-15) |
| Tra cứu dùng chung | Lookup đơn, NVL, tổ, RJ employees… |
| Job nền | Cảnh báo trễ đơn, dọn thông báo/ảnh, auto-confirm lỗi, meal, sync monitor… |

---

## Nhóm menu sidebar

Thứ tự (`fe/src/app/menuGroups.tsx`):

1. Quản lí đơn hàng  
2. Mua hàng  
3. Kho  
4. Cắt  
5. Thiết lập sản xuất  
6. Tổ may  
7. Quản đốc sửa  
8. Nhân sự  
9. Chấm công & suất ăn  
10. Tài chính  
11. Đơn từ  
12. Của tôi  
13. Hệ thống (audit; thông báo / hồ sơ thường ở header)

Lọc theo **vai trò** và **loại tổ** (Cắt / May).

---

## Frontend features (`fe/src/features/`)

`auth`, `dashboard`, `orders`, `purchase`, `warehouse`, `material-return`, `cutting`, `dispatch`, `fg-handover`, `stocktake`, `production`, `piece-movement`, `kpi`, `requests`, `users`, `teams`, `grade`, `attendance`, `meal`, `payroll`, `monthly-cost`, `revenue`, `break-even`, `cost-summary`, `accounting-reports`, `vehicle-log`, `notification`, `audit-log`, `profile`

---

## Backend modules (`be/API/Modules/`)

Shared, Request, Order, Hr, Warehouse, Purchase, Production, Attendance, Payroll, MonthlyCost, CostSummary, Finance, AccountingReport, Kpi

Controllers theo thư mục vai trò: `Admin`, `Manager`, `Accountant`, `WarehouseKeeper`, `TeamLeader`, `QaQc`, `Worker`, `Electrician`, `Common`, `Agent`.

---

## Database

- Gốc: `SQL/NX-MTD_Database.sql`  
- Patch: `SQL/patches/yyyy-mm-dd_*.sql`  
- Mô tả bảng: `docs/NX-MTD_Database_Mo_ta.md`  
- Lệch tài liệu: `docs/CODE_DEVIATIONS.md`

---

## Tài liệu khác

| File | Nội dung |
|---|---|
| `docs/DEMO_SCRIPT.md` | Demo end-to-end + tài khoản mẫu |
| `docs/HUONG_DAN_LUONG_KH06-10.md` | Hướng dẫn KH06–10 (một phần cũ hơn code) |
| `docs/HUONG_DAN_TINH_MET_VAI_THEO_BIA.md` | Ước mét vải theo bìa |
| `docs/SO_SANH_SWIMLANE.md` | Swimlane tài liệu ↔ màn hình |
| `agent/README.md` | Agent Ronald Jack |
