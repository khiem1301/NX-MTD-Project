# IT_CONTRACT — Batch 10: Thành phẩm, xuất giao khách & chuyến xe

Nguồn: Controller, DTO, Entity, EF Configuration, DDL `CREATE TABLE`/index, `*BaseController`, filter/middleware, `Roles`, `TextLimits`, `PageQuery`, `WarehouseConstants`, `VehicleCodes`. Không đọc Service/Repository/Validator/Program.cs/thân Trigger-View. `[?]` = chưa xác nhận.

## 0. Quy ước chung
- Prefix: `qa-qc`=`QaQc`; `warehouse-keeper`=`WarehouseKeeper`; `manager`=`Admin,Manager`; `accountant`=`Accountant`; `admin`=`Admin`.
- `PageQuery`: `Page`=1, `PageSize`=20 (≤100), `Keyword?`, `SortBy?`, `SortDir?`.
- Lỗi DB: unique → `409 COMMON_DUPLICATE`; CHECK/FK → `409 COMMON_CONSTRAINT_VIOLATION`; trigger → `409 COMMON_DB_RULE`; RowVersion → `409 COMMON_CONCURRENCY_CONFLICT`. Validation → `400 COMMON_VALIDATION`.

## 1. Bảng Endpoints
| Method | URL (`/api/v1/…`) | Role | Tham số |
|---|---|---|---|
| GET | `qa-qc/fg-handovers` | QaQc | `FgHandoverQuery{Status?,OrderId?}`; chỉ phiếu của mình |
| GET | `qa-qc/fg-handovers/{id}` | QaQc | chỉ phiếu của mình |
| GET | `qa-qc/fg-handovers/handoverable` | QaQc | Query `orderId` |
| GET | `qa-qc/fg-handovers/team-handoverable` | QaQc | — (tổ SEWING của user, không thì null) |
| POST | `qa-qc/fg-handovers/handover-all` | QaQc | không body |
| POST | `qa-qc/fg-handovers` | QaQc | Body `CreateFgHandoverDto` |
| POST | `qa-qc/fg-handovers/{id}/cancel` | QaQc | — |
| GET | `warehouse-keeper/fg-handovers` | WH | `FgHandoverQuery` |
| GET | `warehouse-keeper/fg-handovers/{id}` | WH | — |
| POST | `warehouse-keeper/fg-handovers/{id}/confirm` | WH | Body `ConfirmFgHandoverDto` |
| POST | `warehouse-keeper/fg-handovers/{id}/reject` | WH | Body `ReasonDto{Reason}` |
| GET | `warehouse-keeper/dispatch-notes` | WH | `DispatchNoteQuery{Status?,OrderId?}` |
| GET | `warehouse-keeper/dispatch-notes/{id}` | WH | — |
| GET | `warehouse-keeper/dispatch-notes/{id}/excel` | WH | file |
| POST | `warehouse-keeper/dispatch-notes/{id}/export` | WH | Body `ExportDispatchDto` |
| POST | `warehouse-keeper/dispatch-notes/{id}/reject` | WH | Body `RejectDispatchDto` |
| GET | `manager/dispatch-notes` | Admin/Mgr | `DispatchNoteQuery` |
| GET | `manager/dispatch-notes/{id}` | Admin/Mgr | — |
| GET | `manager/dispatch-notes/{id}/excel` | Admin/Mgr | file |
| GET | `manager/dispatch-notes/dispatchable` | Admin/Mgr | Query `orderId` |
| POST | `manager/dispatch-notes` | Admin/Mgr | Body `CreateDispatchNoteDto` |
| POST | `manager/dispatch-notes/{id}/cancel` | Admin/Mgr | Body `DispatchActionDto` |
| GET | `accountant/dispatch-notes` | Accountant | `DispatchNoteQuery` |
| GET | `accountant/dispatch-notes/{id}` | Accountant | — |
| GET | `accountant/dispatch-notes/{id}/excel` | Accountant | file |
| POST | `accountant/dispatch-notes/{id}/confirm-delivery` | Accountant | Body `ConfirmDeliveryDto` |
| GET | `accountant/vehicle-trips` | Accountant | `VehicleTripQuery{VehicleId?,Status?,FromDate?,ToDate?,WarningsOnly?}` |
| GET | `accountant/vehicle-trips/{id}` | Accountant | — |
| POST | `accountant/vehicle-trips` | Accountant | Body `StartVehicleTripDto` |
| POST | `accountant/vehicle-trips/{id}/complete` | Accountant | Body `CompleteVehicleTripDto` |
| GET | `admin/vehicles` | Admin | `VehicleLiveStatusQuery{Running?}` |
| GET | `warehouse-keeper/vehicles/available` | WH | — |

## 2. Ràng buộc dữ liệu

### 2.1 Input DTO
| DTO | Trường |
|---|---|
| `CreateFgHandoverDto` | `OrderId`, `ProductId`, `Lines[]` = `CreateHandoverLineDto{OrderLineId, HandedQty}` |
| `ConfirmFgHandoverDto.Lines[]` | `FgHandoverLineId`, `ConfirmedQty` int, `DiscrepancyReason?` |
| `CreateDispatchNoteDto` | `OrderId`, `DeliveryDate`, `DeliveryAddress` string, `Note?`, `Lines[]{OrderLineId,IssueQty}` |
| `ExportDispatchDto` | `RowVer`, `DeliveryMethod`, `VehicleId?`, `DriverName?`, `OdometerStart?` (3 trường sau bắt buộc khi xe công ty) |
| `RejectDispatchDto` / `DispatchActionDto` | `Reason`, `RowVer` / `RowVer` |
| `ConfirmDeliveryDto` | `CustomerReceivedDate`, `RowVer` |
| `StartVehicleTripDto` | `VehicleId`, `TripDate`, `DriverName?`, `DriverEmployeeId?`, `Purpose?`, `DispatchNoteId?`, `OdometerStart` |
| `CompleteVehicleTripDto` | `OdometerEnd`, `FuelLiters?`, `FuelCost?` |

### 2.2 DB Schema
**FgHandover** — `HandoverCode` varchar(30) **UNIQUE**; `OrderId`, `ProductId`, `InspectorId` NN FK; `HandedAt` def `fn_VnNow()`; `Status` varchar(20) def `PENDING` CHECK `PENDING|CONFIRMED|REJECTED|CANCELLED`; `ConfirmedBy` NULL FK Employee; `ConfirmedAt` NULL; `RejectReason` nvarchar(500) (bắt buộc khi `REJECTED`).

**FgHandoverLine** — `HandedQty` int CHECK `>0`; `ConfirmedQty` NULL CHECK `>=0`; lệch phải có `DiscrepancyReason` (500). **UNIQUE** `(FgHandoverId, OrderLineId)`.

**DispatchNote** — `DispatchCode` varchar(30) **UNIQUE**; `OrderId` NN; `DeliveryDate` date NN; `DeliveryAddress` nvarchar(500) **NN**; `Note` nvarchar(1000); `Status` varchar(25) def `PENDING` CHECK `PENDING|REJECTED|CANCELLED|IN_DELIVERY|DELIVERED`; `CreatedAt` def; `RejectReason` (500, bắt buộc khi `REJECTED`); `DispatchedBy`/`DispatchedAt` NULL (bắt buộc khi `IN_DELIVERY|DELIVERED`); `CustomerReceivedDate` NULL (bắt buộc khi `DELIVERED`); `DeliveryMethod` varchar(20) NULL CHECK `CUSTOMER_PICKUP|COMPANY_VEHICLE` (bắt buộc khi đã xuất); `RowVer`.

**DispatchNoteLine** — `IssueQty` int CHECK `>0`. **UNIQUE** `(DispatchNoteId, OrderLineId)`.

**Vehicle** — `PlateNumber` varchar(20) **UNIQUE**; `VehicleType` nvarchar(50) NN; `FuelNormPer100Km` decimal(6,2) CHECK `>0`; `Status` def `ACTIVE` CHECK `ACTIVE|DISCONTINUED`.

**VehicleTrip** — `VehicleId` NN; `TripDate` NN; `DriverName` nvarchar(100) / `DriverEmployeeId`: CHECK **đúng một trong hai**; `Purpose` nvarchar(300); `DispatchNoteId` NULL FK; `OdometerStart` int CHECK `>=0`; `OdometerEnd` NULL CHECK `> Start`; `FuelLiters` decimal(8,2) `>=0`; `FuelCost` decimal(18,2) `>=0`; `Status` varchar(10) def `STARTED` CHECK `STARTED|COMPLETED` (`COMPLETED` cần `OdometerEnd`); `KmGapWarning`, `FuelOverNormWarning` bit def 0; `RecordedAt` def. **UNIQUE** `(VehicleId,TripDate,OdometerStart)`; **UNIQUE filtered** `VehicleId WHERE Status='STARTED'`.

**StockBalance / StockTransaction** — xem Batch 8 (`WarehouseType='FINISHED'`, `SourceDocType` = `FG_HANDOVER` / `DISPATCH_NOTE`).

## 3. Bảng DB chịu tác động
| Endpoint | INSERT | UPDATE | DELETE |
|---|---|---|---|
| POST `qa-qc/fg-handovers`, `handover-all` | `FgHandover`, `FgHandoverLine` | — | — |
| POST `qa-qc/fg-handovers/{id}/cancel` | — | `FgHandover.Status=CANCELLED` | — |
| POST `warehouse-keeper/fg-handovers/{id}/confirm` | `StockTransaction`, `StockBalance` mới `[?]` | `FgHandover` (`CONFIRMED`, `ConfirmedBy/At`), `FgHandoverLine`, `StockBalance`; `CustomerOrder` `[?]` | — |
| POST `warehouse-keeper/fg-handovers/{id}/reject` | — | `FgHandover` (`REJECTED`, `RejectReason`, `ConfirmedBy/At` `[?]`) | — |
| POST `manager/dispatch-notes` | `DispatchNote`, `DispatchNoteLine` | — (giữ chỗ không lưu cột) | — |
| POST `manager/dispatch-notes/{id}/cancel` | — | `DispatchNote.Status=CANCELLED` | — |
| POST `warehouse-keeper/dispatch-notes/{id}/export` | `StockTransaction` (âm); `VehicleTrip` `STARTED` (xe công ty) | `DispatchNote` (`IN_DELIVERY`, `DispatchedBy/At`, `DeliveryMethod`), `StockBalance`, `CustomerOrder.Status` `[?]` | — |
| POST `warehouse-keeper/dispatch-notes/{id}/reject` | — | `DispatchNote` (`REJECTED`, `RejectReason`) | — |
| POST `accountant/…/confirm-delivery` | — | `DispatchNote` (`DELIVERED`, `CustomerReceivedDate`), `CustomerOrder.Status` `[?]` | — |
| POST `accountant/vehicle-trips` | `VehicleTrip` | — | — |
| POST `accountant/vehicle-trips/{id}/complete` | — | `VehicleTrip` (`COMPLETED`, `OdometerEnd`, nhiên liệu, cờ cảnh báo) | — |
| Mọi GET | — | — | — |

`AuditLog`/`Notification` có thể được ghi `[?]`.

## 4. Lưu ý kỹ thuật cho QA
1. **Trigger (chỉ tên):** `trg_FgHandoverLine_Check`, `trg_DispatchNoteLine_Check`, `trg_StockBalance_Check`, `trg_StockTransaction_AppendOnly/PostOnly`. **View:** `vw_StockBalance` (tồn + giữ chỗ, theo comment DDL).
2. **Status UPPER_SNAKE** cả DB và DTO. `CustomerOrder` liên quan: `IN_DELIVERY|PARTIALLY_DELIVERED|DELIVERED|COMPLETED`. Mã: `TP` (bàn giao), `XH` (xuất).
3. **Seed:** `QcBatch` (Batch 9) → `FgHandover` confirm → tồn `FINISHED` → `DispatchNote`. Tồn chỉ tạo qua `usp_Stock_Post`.
4. **Ma trận quyền** (không token → 401)

| Nhóm | Admin | Manager | WH | Accountant | QaQc |
|---|---|---|---|---|---|
| `qa-qc/fg-handovers` | 403 | 403 | 403 | 403 | ✔ |
| `warehouse-keeper/*` | 403 | 403 | ✔ | 403 | 403 |
| `manager/dispatch-notes` | ✔ | ✔ | 403 | 403 | 403 |
| `accountant/dispatch-notes`, `vehicle-trips` | 403 | 403 | 403 | ✔ | 403 |
| `admin/vehicles` | ✔ | 403 | 403 | 403 | 403 |

IDOR: `qa-qc/fg-handovers/{id}` và `cancel` truyền `EmployeeId`; `handoverable?orderId=` không lọc theo người/tổ ở controller.

5. **Bất thường:**
   - Comment `Manager/DispatchNotesController` nói "duyệt / trả lại phiếu Thủ kho đã lập" nhưng **không có** endpoint duyệt/trả, Thủ kho không có endpoint tạo.
   - Comment Kế toán/DDL nói xác nhận giao kèm ảnh biên bản; `ConfirmDeliveryDto` không có ảnh ⇒ upload qua `AttachmentsController` (Batch 6), bắt buộc hay không `[?]`.
   - `DispatchActionDto` comment "hủy hoặc xuất" nhưng `export` dùng `ExportDispatchDto`.
   - `ConfirmedQty` thành phẩm không bị CHECK trần `HandedQty`.
   - `VehicleTripDto.DriverName` non-null (ghép tên nhân viên), cột DB nullable ⇒ gửi cả hai hoặc không gửi `DriverEmployeeId`/`DriverName` phải bị chặn.
   - `VehicleLiveStatusDto.OpenTripCount > 1` được mô tả là dữ liệu bất thường nhưng `UQ_VT_OneOpen` không cho tạo.
   - `FgHandover` gắn (đơn, mã hàng), không có `SewingTeamId` ⇒ "đã bàn giao theo tổ" là tính toán `[?]`.
   - `DispatchNoteDto.VehiclePlate/DriverName` join từ `VehicleTrip`.

## Đồng bộ Spec Round 1 (Nhóm B & C — chốt theo hành vi ứng dụng)

Phần này thay thế kỳ vọng cũ của các ca dưới đây. Cột "Hành vi chốt" ghi hành vi thực tế của app (trong ngoặc là spec cũ).

| Test Case | Endpoint / Chức năng | Hành vi chốt |
|---|---|---|
| IT_B10_105 | Xác nhận khách đã nhận | Bắt buộc ảnh biên bản (409) |
| IT_B10_015, IT_B10_022 | Bàn giao thành phẩm | Gọi lại → 409; QA/QC chưa có tổ → 403 |
| IT_B10_007, IT_B10_008, IT_B10_031, IT_B10_036, IT_B10_063, IT_B10_101 | Thành phẩm, phiếu xuất | 409 `WAREHOUSE_INVALID_REFERENCE` |
| IT_B10_019 | handoverable thiếu orderId | 404 (spec 400 hoặc 200 rỗng) |
| IT_B10_140 | Phân trang, lọc sai tham số | 200 (rỗng) thay vì 400 |
| IT_B10_003, IT_B10_054, IT_B10_089, IT_B10_118 | Thành phẩm, xuất kho, chuyến xe | Mã riêng |
