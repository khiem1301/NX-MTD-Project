# 00 · Danh mục toàn bộ màn hình (menu)

> Cập nhật: 2026-11-19 · Nguồn: `fe/src/app/menu.ts` + `features/*/menu.ts` + `constants/routes.ts`

| Menu (label) | Path | Role | Ghi chú |
|---|---|---|---|
| Trang chủ | `/` | all | |
| Thông báo | `/notifications` | all | Có modal |
| Bậc thợ | `/hr/grades` | Admin, QD, TT, TP | |
| Nhật ký thay đổi | `/admin/audit-logs` | Admin | |
| Công đoạn và đơn giá | `/operations` | Admin, Kế toán | Admin chủ yếu xem + duyệt đơn giá; KT nhập Excel nhóm công đoạn |
| Duyệt đơn giá công đoạn | `/admin/piece-rates` | Admin | |
| Chia đơn cho tổ may | `/order-line-teams` | Admin, QD | |
| Phân công công đoạn | `/operation-assignments` | TT/TP may | |
| Sản lượng cuối ca | `/output-records` | TT/TP may | |
| Phiếu lỗi / điều chỉnh | `/defect-records` | TT/TP may | |
| Hàng hoàn thiện (QC) | `/qc-batches` | QA/QC | |
| Sửa sản lượng sau hạn | `/manager/output-records` | Admin, QD | |
| Phiếu lỗi … của các tổ | `/manager/defect-records` | Admin, QD | |
| Sửa số hàng đạt QC | `/manager/qc-batches` | Admin, QD | |
| Phiếu lỗi … của tôi | `/my-defects` | CN may | Chỉ xem |
| Nhân viên | `/admin/employees` | Admin | |
| Nhân viên | `/manager/employees` | QD | |
| Tổ | `/teams` | Admin, QD | |
| Đơn hàng | `/admin/orders` | Admin | Excel dòng hàng; màu theo mã |
| Đơn hàng | `/manager/orders` | QD | Xem; Excel định mức/bìa từ tab Bìa |
| Mã hàng | `/admin/products` | Admin | Form Excel nhiều sheet |
| Mã hàng | `/accounting/products` | Kế toán | **Chỉ xem** định mức |
| Khách hàng | `/admin/customers` | Admin | SĐT/email không trùng |
| Đơn từ của tôi | `/requests` | hầu hết | |
| Đơn cần xử lý | `/requests/inbox` | Admin, QD, KT, Thủ kho, TT, TP | |
| Danh mục NVL | `/warehouse/materials` | Thủ kho, Admin, QD | Loại FABRIC/TRIM/SCRAP (không còn Nhóm) |
| NVL chờ nhận | `/warehouse/incoming-materials` | Thủ kho | Tab giao bù |
| Phiếu nhập NVL | `/warehouse/material-receipts` | Thủ kho, Admin, QD | |
| Thiếu NVL khi nhập | `/warehouse/short-deliveries` | Admin, QD | |
| Phiếu cấp NVL / BTP | `/warehouse/material-issues` | Thủ kho, TT, TP | |
| BTP tổ đang giữ | `/warehouse/piece-holdings` | TT/TP may | |
| Tồn kho | `/warehouse/inventories` | Thủ kho, QD, Admin | Tab NXT |
| Lệnh cắt | `/cutting/work-orders` | Admin, QD, Thủ kho, TT/TP cắt | |
| Bàn cắt | `/cutting/lays` | TT/TP cắt | |
| Bàn giao BTP | `/cutting/handovers` | TT/TP cắt, Thủ kho | |
| Bàn giao thành phẩm | `/warehouse/fg-handovers` | QA/QC, Thủ kho | |
| Phiếu xuất hàng | `/warehouse/dispatch-notes` | Admin, QD, Thủ kho, KT | Xuất: chọn cách giao / xe |
| Kiểm kê kho | `/warehouse/stocktakes` | Thủ kho, QD, Admin | |
| Sổ xe và nhiên liệu | `/accounting/vehicle-log` | Kế toán | Kết thúc chuyến: km cuối > km đầu |
| Trả hàng về kho | `/warehouse/material-returns` | TT/TP, Thủ kho | |
| Giao sản lượng theo ngày | `/warehouse/piece-movements` | TT/TP may | |
| Sản lượng công đoạn được giao | `/my-piece-movements` | CN may | Xác nhận **hàng loạt** |
| Chấm công | `/attendance` | Admin, QD, KT | |
| Chấm công tổ | `/team/attendance` | TT, TP | |
| Ngày công của tôi | `/my/attendance` | hầu hết trừ Admin | |
| Hồ sơ của tôi | `/profile` | all | Tự sửa NS/SĐT + đổi MK |
| Suất ăn của tổ | `/team/meals` | TT, TP | |
| Suất ăn của tôi | `/my/meals` | QD, KT, Thủ kho, QA, Cơ điện, CN | |
| Suất ăn hôm nay | `/meals/summary` | Kế toán | |
| Giờ chốt suất ăn | `/admin/meal-settings` | Admin | |
| Bảng lương | `/payrolls` | Kế toán | |
| Duyệt bảng lương | `/payrolls/approval` | Admin | |
| Phiếu lương của tôi | `/my/payslips` | all | |
| Sản lượng ước tính | `/my/estimated-pay` | Công nhân | |
| **Thanh toán đơn hàng** | `/accounting/order-payments` | Kế toán | Chốt giá trị + nhiều lần trả |
| Nhà cung cấp | `/suppliers` | Admin | SĐT/email không trùng |
| Đơn mua NVL | `/purchase-orders` | Admin, QD | |
| Thanh toán đơn mua | `/purchase-payments` | Kế toán | Nhiều lần; Thanh toán nốt |
| Chi phí tháng | `/monthly-costs` | Kế toán | |
| Chỉ tiêu KPI tổ may | `/kpi/targets` | Admin, QD | |
| Doanh thu | `/revenue` | Kế toán | |
| Doanh thu | `/admin/revenue` | Admin | |
| Hòa vốn & giá trị thặng dư | `/admin/break-even` | Admin | |
| Tổng hợp chi phí | `/admin/cost-summary` | Admin | |
| Báo cáo kế toán | `/accountant/accounting-reports` | Kế toán | |

### Không có menu riêng

| Chức năng | Cách vào |
|---|---|
| NVL của đơn + lịch N ngày | Chi tiết đơn hàng (+ nhập Excel) |
| Bìa / định mức Excel | Form mã hàng hoặc tab Bìa cắt của đơn (QD) |
| File mẫu Excel | Nút **Tải file mẫu** trên từng hộp thoại nhập |

Khi thêm menu → bổ sung một dòng vào bảng này.
