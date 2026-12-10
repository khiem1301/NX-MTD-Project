# 1. Kiến trúc, vai trò & luồng sản xuất

← [Mục lục tổng quan](../TONG_QUAN_HE_THONG.md)

---

## Giới thiệu

NX-MTD hỗ trợ xưởng may gia công: đơn hàng, NVL/kho, cắt–may–QC, giao hàng, đơn từ, nhân sự–chấm công–suất ăn, lương–tài chính.

### Các thành phần

| Thành phần | Thư mục | Vai trò |
|---|---|---|
| Frontend | `fe/` | Web React, menu theo vai trò / loại tổ |
| Backend API | `be/` | ASP.NET Core (.NET 9), REST `/api/v1/...` |
| Agent RJ | `agent/` | Console trên máy Windows có Ronald Jack Pro |
| Database | `SQL/` | `NX-MTD_Database.sql` + `SQL/patches/*.sql` |
| Tài liệu | `docs/` | Hướng dẫn, demo, mô tả DB, lệch tài liệu |

### Cách các phần nối nhau

```
Trình duyệt  →  FE (React)  →  API BE  →  SQL Server (NXMTD)
                                            ↑
Máy xưởng (RJ Pro)  →  Agent  →  API /api/v1/agent/attendance-sync/*
```

- **Web + API** có thể deploy server.
- **Agent** phải chạy trên máy có `RJData.mdb` (thường máy xưởng); trỏ `ApiBaseUrl` về API thật.
- Chấm công mới chỉ sync khi máy xưởng + agent đang hoạt động.

---

## Vai trò người dùng

9 vai trò (`be/Domain/Constants/Roles.cs`):

| Vai trò | Mã | Phạm vi chính |
|---|---|---|
| Admin | ADMIN | Toàn hệ thống; nhiều màn giống Quản đốc |
| Quản đốc | MANAGER | Đơn hàng, mua, kho (duyệt), cắt, chia tổ, KPI, xuất hàng |
| Kế toán | ACCOUNTANT | Thanh toán đơn mua, chấm công, suất ăn tổng, lương, tài chính, xe |
| Thủ kho | WAREHOUSE_KEEPER | Nhận NVL, cấp/trả, BTP/TP, kiểm kê, tồn |
| Tổ trưởng | TEAM_LEADER | Theo loại tổ Cắt / May |
| Tổ phó | TEAM_DEPUTY | Cùng quyền tổ trưởng trong tổ mình |
| QA/QC | QAQC | Lô QC, bàn giao thành phẩm |
| Cơ điện | ELECTRICIAN | Đơn từ máy / linh kiện / vật tư |
| Công nhân | WORKER | Việc được giao, sản lượng cá nhân, phiếu lương, suất ăn của tôi |

Loại tổ: **Văn phòng (Office)**, **Cắt (Cutting)**, **May (Sewing)** — quyết định menu tổ trưởng/phó.

---

## Luồng sản xuất chính (swimlane)

```
Đơn hàng + định mức NVL
    → Nhập NVL (khách cấp / mua NCC)
    → Lệnh cắt + bàn cắt + bàn giao BTP
    → Chia tổ may + KPI + phân công công đoạn
    → Xin BTP / cấp BTP → sản xuất
    → Sản lượng cuối ca + phiếu lỗi / cắt bù
    → QC → bàn giao TP → kho thành phẩm
    → Phiếu xuất hàng → khách nhận
```

| Bước | Nghiệp vụ | Vai trò chính | Chi tiết |
|---|---|---|---|
| 1 | Tạo đơn, khai màu×size, định mức / bìa | Admin, Kế toán, Quản đốc | [Đơn hàng](02_don_hang_ma_hang.md) |
| 2 | Khai NVL của đơn | Admin / Quản đốc | [Đơn hàng](02_don_hang_ma_hang.md) |
| 3 | Đặt mua, thanh toán, nhận hàng, thiếu NVL | Quản đốc, Kế toán, Thủ kho | [Mua hàng](03_mua_hang.md), [Kho](04_kho.md) |
| 4 | Lệnh cắt, cấp vải, bàn cắt, BTP | Quản đốc / TT cắt, Thủ kho | [Cắt](05_cat.md) |
| 5 | Chia tổ, KPI, phân công, xin BTP | Quản đốc, TT may, Thủ kho | [May & QC](06_may_qc.md) |
| 6 | Giao việc ngày, sản lượng, hàng lỗi | TT may, CN, Quản đốc | [May & QC](06_may_qc.md) |
| 7 | QC, bàn giao TP | QA/QC, Thủ kho | [May & QC](06_may_qc.md), [Kho](04_kho.md) |
| 8 | Xuất hàng, khách nhận | Quản đốc, Thủ kho, Kế toán | [Giao hàng](07_giao_hang.md) |
| 9 | Tiến độ đơn (trang chủ) | Admin / Quản đốc | Dashboard |

---

## Deploy

1. **API + FE** trên server: CORS, JWT, connection string, `Attendance:AgentApiKey`.
2. **Agent** trên máy Windows có Ronald Jack: `Agent__ApiBaseUrl`, `Agent__DbPath`, chạy nền (Task Scheduler / Windows Service).
3. Máy xưởng tắt → web vẫn dùng dữ liệu cũ; **không nhận chấm công mới**.
4. DB mới: `NX-MTD_Database.sql`. DB cũ: patch trong `SQL/patches/` theo ngày.

Chi tiết agent: [`agent/README.md`](../../agent/README.md) · [Chấm công](10_cham_cong_suat_an.md)
