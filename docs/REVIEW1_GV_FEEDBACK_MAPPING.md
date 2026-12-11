# Mapping nhận xét GV Review 1 ↔ Tài liệu ↔ Hệ thống hiện tại

> Mục đích: đối chiếu 4 nhận xét Review 1 với Report 3/4 (`NX-MTD_Report/`), business rules, và code/FE hiện tại.  
> Ngày đối chiếu: 28/11/2026 · Nhánh tham chiếu: `main`

---

## Tổng quan

| # | Nhận xét GV (Review 1) | Mức đáp ứng | Ghi chú ngắn |
|---|---|---|---|
| 1 | Làm rõ Input/Output theo chức năng | **Một phần** | UC/FR + DTO + IT/ST contract có; thiếu bảng I/O gom một chỗ trong Report |
| 2 | Bàn giao vải→cắt: thời gian, số lượng, nhiều người | **Phần lớn** | Chứng từ đủ giờ/SL + 2 chiều người ở phiếu cấp; BTP thiếu `HandedBy` |
| 3 | Validate kết quả làm việc vs kế hoạch | **Phần lớn** | Trần giao việc chặn cứng; KPI/tiến độ qua QC (cố ý tách); lệch cuối đơn còn ⚠️ |
| 4 | Thiếu thợ, luân chuyển thợ, chậm tiến độ | **Một phần** | Chuyển tổ + cờ trễ có; không có module thiếu thợ / tái kế hoạch |

---

## 1. Input / Output theo chức năng

**Nhận xét GV:** Cần xác định rõ dữ liệu đầu vào và đầu ra cho các chức năng của hệ thống.

### Mapping tài liệu

| Nguồn | Nội dung liên quan |
|---|---|
| `NX-MTD_Report/Report-3_Software Requirement Specification.docx` | Use Case Specs (UC), Functional Requirements, swimlanes kho–cắt–may |
| `NX-MTD_Report/Report-4_Software Design Specification.docx` | Kiến trúc 3 tầng, entity, FluentValidation DTO, API theo role |
| `docs/NX-MTD_Business_Rules.md` | Luật nghiệp vụ theo domain (BR-*) |
| `docs/NX-MTD_Database_Mo_ta.md` | Schema + pipeline dữ liệu |
| `tests/docs/IT_CONTRACT_Batch*.md` | Hợp đồng API: endpoint, DTO, cột DB |
| `tests/docs/ST_CONTRACT_Module*.md` | Hợp đồng UI/API theo module ST |

### Mapping hệ thống (I/O thực tế)

| Chức năng (ví dụ) | Input chính | Output / lưu trữ | BE / FE |
|---|---|---|---|
| Đăng nhập | Username, Password | JWT + UserInfo | `AuthController` / Login |
| Tạo đơn hàng | OrderCode, Customer, DueDate, Lines… | `CustomerOrder` + `OrderLine` | Admin CustomerOrders |
| Phiếu cấp NVL/BTP | Issue lines, team nhận, ngày | `MaterialIssue` (+ stock khi nhận) | Warehouse material-issues |
| Bàn giao BTP | WorkOrder, lines HandedQty | `CutHandover` / Line | Cutting handovers |
| Giao việc may | Worker, OrderLine, Operation, Qty | `WorkAllocation` | Piece-movement / TL |
| Nhập sản lượng | WorkDate, Qty, PieceRate | `OutputRecord` | Production output |
| Đợt QC | Qty đạt theo batch | `QcBatch` | QA/QC |
| KPI tổ may | Target tổng / ngày | `KpiTarget`, `KpiDailyTarget` | KPI |
| Cảnh báo trễ đơn | JOB delay check | `DelayRiskSince` / `IsDelayRisk` + Notification | Order progress / Home |

### Kết luận điểm 1

| Đã có | Còn thiếu / đề xuất |
|---|---|
| UC Spec + FR trong Report-3; thiết kế DTO/entity trong Report-4 | Bảng I/O chuẩn trong Report-3/4: **Chức năng → Input → Output → Entity → Màn hình** |
| Contract IT/ST đủ cho kiểm thử | Đồng bộ handbook `huong-dan-nghiep-vu` với contract (một số mục còn mỏng) |

**Giới hạn cố ý:** Hệ thống không có một “I/O sheet” riêng trong code; nguồn sự thật runtime là DTO + validation + DB constraint.

---

## 2. Quy trình bàn giao vải → cắt (thời gian, số lượng, nhiều người)

**Nhận xét GV:** Làm rõ thời gian và số lượng khi nhận/bàn giao để truy xuất nguồn gốc, đặc biệt khi nhiều người cùng thao tác.

### Luồng nghiệp vụ (ánh xạ)

```
Kho cấp vải (MaterialIssue MATERIAL)
    → Tổ cắt nhận (ReceivedBy / ReceivedAt / ConfirmedQty)
    → Bàn cắt ghi mét & SL (CuttingLay / CuttingLayFabric / CuttingLayLine)
    → Tổ cắt bàn giao BTP (CutHandover HandedAt / HandedQty)
    → Thủ kho xác nhận BTP (ConfirmedBy / ConfirmedQty)
```

### Mapping chứng từ ↔ trường truy xuất

| Bước | Entity | Thời gian | Số lượng | Người | BR / UC (SRS) |
|---|---|---|---|---|---|
| Cấp NVL cho tổ cắt | `MaterialIssue`, `MaterialIssueLine` | `IssueDate`; nhận: `ReceivedAt` | `IssuedQty` → `ConfirmedQty` (+ lý do lệch) | `IssuedBy` (Thủ kho), `ReceivedBy` (tổ) | BR-WH-04/05; SRS nhận/xuất NVL |
| Ghi bàn cắt | `CuttingLay`, `CuttingLayLine`, `CuttingLayFabric` | `WorkDate`, `ShiftCode` | `ActualQty`, `UsedM` | Theo **tổ/ca** (không gắn CN) | BR-CUT-04 |
| Bàn giao BTP vào kho | `CutHandover`, `CutHandoverLine` | `HandedAt`; xác nhận `ConfirmedAt` | `HandedQty` → `ConfirmedQty` | Kho: `ConfirmedBy`; **thiếu `HandedBy`** | BR-CUT-06; SRS confirm cut-piece handover |
| Sổ kho | `StockTransaction` qua `usp_Stock_Post` | `TransactionDate` | `QtyChange`, `BalanceAfter` | Gián tiếp qua chứng từ nguồn | GBR-07 |

### Mapping màn hình / API

| Vai trò | Màn / API gợi ý |
|---|---|
| Thủ kho | Phiếu cấp NVL (`/warehouse/...` material issues); xác nhận bàn giao BTP |
| Tổ cắt / Quản đốc | Lệnh cắt, bàn cắt, bàn giao BTP (`cutting` module) |
| Truy vết | Ghép `MaterialIssue` + `CuttingLay*` + `CutHandover` + `StockTransaction` (chưa có màn “fabric trace” đơn lẻ) |

### Kết luận điểm 2

| Đã có | Còn thiếu / đề xuất |
|---|---|
| Đủ **thời gian + số lượng** ở từng chứng từ | Thêm `HandedBy` (và nếu cần `HandedByTeamId`) trên `CutHandover` |
| Phiếu cấp có đủ 2 chiều người (xuất / nhận) | Làm rõ trong Report-3/4: “bàn giao vải” = **phiếu cấp NVL**, không phải entity riêng |
| Audit / thẻ kho gắn chứng từ | (Tuỳ chọn) màn truy xuất chuỗi vải→BTP theo WorkOrder |

---

## 3. Ghi nhận / validate kết quả làm việc vs kế hoạch

**Nhận xét GV:** Cải thiện validate kết quả NV (vd. SL may) so với kế hoạch để theo dõi tiến độ và chất lượng thực tế.

### Hai luồng sản lượng (thiết kế cố ý — BR-SEW-07)

| Luồng | Mục đích | Entity | Validate vs “kế hoạch” |
|---|---|---|---|
| Sản lượng công đoạn | Tính lương sản phẩm | `OutputRecord` + `WorkAllocation` | Trần = số lần đã giao/xác nhận (`vw_WorkerOutputCap`); vượt → chặn (50052) |
| Hàng ra chuyền / QC | Tiến độ, KPI, bàn giao TP, doanh thu | `QcBatch`, `FgHandover` | ≤ hàng trên chuyền; KPI ngày so QC (`vw_KpiDailyResult`) |

### Mapping validate

| Kiểm tra | Cơ chế | BR / view | Trạng thái |
|---|---|---|---|
| SL may ≤ đã giao cho CN | Trigger + `OutputService` / `vw_WorkerOutputCap` | BR-SEW-06 | ✅ Code |
| Tiến độ công đoạn vs đã giao tổ | `vw_OperationAllocationProgress` | Board giao việc | ✅ Code |
| KPI ngày / tổng vs thực tế | `KpiDailyTarget` ↔ QC finished | BR-KPI-01/02 | ✅ Theo dõi (không chặn lúc nhập may) |
| Tiến độ đơn | `OrderProgressService`, `vw_OrderLineProgress` | Dashboard / order-progress | ✅ Code |
| Chất lượng (lỗi) | `DefectRecord` (REWORK/SCRAP/OUTPUT_ERR) | BR-DEF-01/02 | ✅ Code |
| Lệch tổ báo vs QC khi kết thúc đơn | Cảnh báo; phiếu lỗi nháp gán CN | BR-DEF-03 | ⚠️ DEV-ALL-107 — chưa tạo phiếu nháp |

### Mapping màn hình

| Việc | Module FE |
|---|---|
| Giao / thu hồi việc, xác nhận | `piece-movement` |
| Nhập sản lượng công đoạn | `production` (output) |
| KPI tổ may | `kpi` |
| QC / bàn giao TP | `fg-handover`, production QC |
| Tiến độ đơn / home | `dashboard`, order-progress |

### Kết luận điểm 3

| Đã có | Còn thiếu / đề xuất |
|---|---|
| Validate chặt **vs kế hoạch giao việc** | Ghi rõ trong Report: “kế hoạch” lúc nhập may = **giao việc**, không phải KPI ngày |
| Theo dõi tiến độ/chất lượng qua QC + KPI + defect | Hoàn thiện BR-DEF-03 (phiếu lỗi nháp khi lệch cuối đơn) nếu GV yêu cầu “validate chất lượng cuối đơn” |
| Tách lương vs tiến độ (tránh double-count) | (Không khuyến nghị) chặn `OutputRecord` theo `KpiDailyTarget` — trái BR-SEW-07 / BR-KPI-02 |

---

## 4. Quản lý nhân sự và tiến độ (thiếu thợ, luân chuyển, chậm dự án)

**Nhận xét GV:** Bổ sung phương án thiếu thợ, quy trình luân chuyển thợ, quản lý khi dự án chậm tiến độ.

### 4.1 Luân chuyển thợ

| Hạng mục | Mapping |
|---|---|
| Hành động | Đổi `Employee.TeamId` (Admin/Manager theo phạm vi) |
| Side-effect sản xuất | `DailyWorkAllocationService.SettleOnTeamLeaveAsync` — thu hồi phiếu giao pending, đóng assignment |
| Tài liệu | BR-ROLE-05/09; Report-3 HR / employee UC; `docs/tong-quan/09_nhan_su.md` |
| FE | Module nhân sự / teams |
| Trạng thái | ✅ Có quy trình chuyển tổ + settle |

**Chưa có:** lịch chuyển tổ hiệu lực tương lai (hiện gán `TeamId` ngay); module “luân chuyển ca/vị trí” ngoài đổi tổ.

### 4.2 Thiếu thợ

| Hạng mục | Mapping |
|---|---|
| Có trong hệ thống | Lý do thu hồi giao việc `WORKER_ABSENT`; chấm công thiếu punch / cảnh báo sync |
| Tài liệu | RetrievalReason trong DB mo tả; attendance |
| Trạng thái | ⚠️ **Không** có module: dự báo thiếu người, tái phân KPI/giao việc tự động, kế hoạch thay thế |

**Đề xuất trả lời GV:** Thiếu thợ xử lý **thủ công** (tổ trưởng thu hồi / giao lại; Quản đốc điều KPI); ngoài phạm vi tự động hóa (có thể ghi vào BR-GEN-04 / out-of-scope nếu chốt).

### 4.3 Chậm tiến độ dự án (đơn hàng)

| Hạng mục | Mapping |
|---|---|
| Cờ nguy cơ trễ | `CustomerOrder.DelayRiskSince`, `IsDelayRisk` (computed) |
| Job | `OrderMonitorJobs` / `OrderProgressService.RunDelayCheckAsync` (ngưỡng theo QC avg ngày) |
| Thông báo | Notification Admin/Manager |
| UI | Home / order-progress |
| KPI thiếu giữa kỳ | BR-KPI-04 — thông báo tăng ca, **không lưu** quyết định OT |
| Trạng thái | ✅ Theo dõi + cảnh báo; ⚠️ chưa có workflow “phương án khắc phục chậm” (đổi hạn, tái chia tổ, OT có lưu) |

### Kết luận điểm 4

| Đã có | Còn thiếu / đề xuất |
|---|---|
| Chuyển tổ + settle sản xuất | Phương án thiếu thợ có quy trình/UI riêng |
| Cờ trễ đơn + thông báo | Workflow xử lý chậm (replan, đổi DueDate có phê duyệt, OT persisted) |
| KPI theo dõi công suất tổ | Làm rõ trong Report: “quản lý chậm” = **cảnh báo vận hành**, quyết định ngoài hệ thống hoặc bổ sung UC mới |

---

## Phụ lục A — Ma trận nhanh UC / Entity / Màn hình

| Nhận xét # | UC / FR (Report-3, tên gần đúng) | Entity / View chính | Màn hình / module FE |
|---|---|---|---|
| 1 | Toàn bộ UC Spec + FR | DTO + tables trong Report-4 | Toàn app theo role |
| 2 | Receive/Issue materials; Confirm cut-piece handover; Cutting output | `MaterialIssue*`, `CuttingLay*`, `CutHandover*`, `StockTransaction` | warehouse, cutting |
| 3 | Record sewing output; QC; KPI | `WorkAllocation`, `OutputRecord`, `QcBatch`, `Kpi*`, `DefectRecord`, `vw_WorkerOutputCap`, `vw_KpiDailyResult` | piece-movement, production, kpi, fg-handover |
| 4 | Employee/team update; Order progress / delay | `Employee`, `Team`, `CustomerOrder` (delay), `Notification` | hr/teams, dashboard, order-progress |

---

## Phụ lục B — Đề xuất cập nhật tài liệu (không bắt buộc đổi code)

1. **Report-3:** thêm phụ lục *I/O Matrix* (copy từ bảng mục 1) + mục “Trả lời Review 1”.  
2. **Report-4:** ghi `CutHandover` thiếu `HandedBy` là limitation hoặc bổ sung thiết kế.  
3. **Business Rules:** giữ BR-SEW-07 / BR-KPI-02 làm câu trả lời chính thức cho điểm 3.  
4. **Out of scope (nếu GV đồng ý):** shortage planning, OT decision persistence, fabric-trace screen.

---

## Phụ lục C — Tham chiếu file

| File |
|---|
| `NX-MTD_Report/Report-1_Project Introduction.docx` |
| `NX-MTD_Report/Report-3_Software Requirement Specification.docx` |
| `NX-MTD_Report/Report-4_Software Design Specification.docx` |
| `docs/NX-MTD_Business_Rules.md` |
| `docs/NX-MTD_Database_Mo_ta.md` |
| `docs/CODE_DEVIATIONS.md` |
| `docs/tong-quan/` · `docs/huong-dan-nghiep-vu/` |
| `tests/docs/IT_CONTRACT_*.md` · `tests/docs/ST_CONTRACT_*.md` |
