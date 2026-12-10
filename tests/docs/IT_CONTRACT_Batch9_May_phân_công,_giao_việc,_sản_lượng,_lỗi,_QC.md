# IT_CONTRACT — Batch 9: May (phân công, giao việc, sản lượng, lỗi, QC)

Nguồn: Controller, DTO, Entity, EF Configuration, DDL `CREATE TABLE`/index, `*BaseController`, filter/middleware, `Roles`, `TextLimits`, `PageQuery`, `ProductionConstants`, `WarehouseConstants`. Không đọc Service/Repository/Validator/Program.cs/thân Trigger-View. `[?]` = chưa xác nhận.

## 0. Quy ước chung
- Prefix: `manager` = `Admin,Manager`; `team-leader` = `TeamLeader,TeamDeputy` (không có filter loại tổ); `worker` = `Worker`; `qa-qc` = `QaQc`; `common/my-defects` = `[Authorize]` (mọi role đăng nhập).
- `PageQuery`: `Page`=1, `PageSize`=20 (≤100), `Keyword?`, `SortBy?`, `SortDir?`.
- Lỗi: validation → `400 COMMON_VALIDATION`; DB unique → `409 COMMON_DUPLICATE`; CHECK/FK → `409 COMMON_CONSTRAINT_VIOLATION`; trigger THROW → `409 COMMON_DB_RULE`; RowVer cũ → `409 COMMON_CONCURRENCY_CONFLICT` (hoặc mã riêng của service `[?]`).

## 1. Bảng Endpoints

| Method | URL (`/api/v1/…`) | Role | Tham số |
|---|---|---|---|
| GET | `team-leader/operation-assignments` | TL/Dep | Query `orderId` |
| GET | `team-leader/operation-assignments/operations` | TL/Dep | Query `orderId` |
| POST | `team-leader/operation-assignments` | TL/Dep | Body `AssignOperationDto` |
| POST | `team-leader/operation-assignments/bulk` | TL/Dep | Body `AssignOperationsDto` |
| POST | `team-leader/operation-assignments/{id}/replace` | TL/Dep | Body `ReplaceAssignmentDto` |
| POST | `team-leader/operation-assignments/{id}/close` | TL/Dep | — |
| POST | `team-leader/operation-assignments/copy` | TL/Dep | Body `CopyAssignmentsDto` |
| GET | `team-leader/work-allocations` | TL/Dep | Query `WorkAllocationQuery{Status?,MovementType?,WorkerId?,OrderId?}` |
| GET | `team-leader/work-allocations/workers` | TL/Dep | Query `WorkAllocationQuery` |
| GET | `team-leader/work-allocations/board` | TL/Dep | Query `orderId?` |
| GET | `team-leader/work-allocations/daily` | TL/Dep | Query `workDate`, `orderId`, `orderLineId?` |
| PUT | `team-leader/work-allocations/daily` | TL/Dep | Body `SaveDailyAllocationDto` |
| POST | `team-leader/work-allocations` | TL/Dep | Body `CreateWorkAllocationDto` |
| POST | `team-leader/work-allocations/{id}/confirm-on-behalf` | TL/Dep | Body `ConfirmOnBehalfDto` |
| POST | `team-leader/work-allocations/workers/{workerId}/confirm-on-behalf` | TL/Dep | Body `ConfirmOnBehalfDto` |
| GET | `worker/work-allocations` | Worker | Query `WorkAllocationQuery`; chỉ của mình |
| POST | `worker/work-allocations/{id}/confirm` | Worker | — |
| POST | `worker/work-allocations/confirm-batch` | Worker | Body `ConfirmWorkAllocationBatchDto` |
| POST | `worker/work-allocations/{id}/reject` | Worker | Body `ReasonDto` |
| GET | `team-leader/piece-holdings` | TL/Dep | Query `orderId?` |
| GET | `team-leader/output-records/grid` | TL/Dep | Query `workDate`, `shiftCode?`, `orderLineId`, `allDay` |
| POST | `team-leader/output-records` | TL/Dep | Body `SaveOutputDto` (`SewingTeamId` bị ép null) |
| GET | `manager/output-records/grid` | Admin/Mgr | Query như trên + `sewingTeamId` |
| POST | `manager/output-records` | Admin/Mgr | Body `SaveOutputDto` |
| GET | `team-leader/defect-records` | TL/Dep | Query `DefectQuery{WorkDate?,From?,To?,SewingTeamId?,Status?,DefectType?}` |
| GET | `team-leader/defect-records/limit` | TL/Dep | Query `DefectLimitQuery{OrderLineId,DefectType,OperationId?,ResponsibleWorkerId?,WorkDate?,ExceptDefectId?}` |
| POST | `team-leader/defect-records` | TL/Dep | Body `CreateDefectDto` |
| PUT | `team-leader/defect-records/{id}` | TL/Dep | Body `UpdateDefectDto` |
| POST | `team-leader/defect-records/{id}/cancel` | TL/Dep | Body `CancelDefectDto` |
| GET | `manager/defect-records` | Admin/Mgr | Query `DefectQuery` |
| GET | `manager/defect-records/limit` | Admin/Mgr | Query `DefectLimitQuery` |
| PUT | `manager/defect-records/{id}` | Admin/Mgr | Body `UpdateDefectDto` |
| POST | `manager/defect-records/{id}/cancel` | Admin/Mgr | Body `CancelDefectDto` |
| GET | `common/my-defects` | đã đăng nhập | Query `DefectQuery` |
| GET | `qa-qc/qc-batches` | QaQc | Query `QcBatchQuery{WorkDate?,SewingTeamId?,OrderLineId?}` |
| GET | `qa-qc/qc-batches/on-line` | QaQc | Query `sewingTeamId?`, `orderLineId` |
| POST | `qa-qc/qc-batches` | QaQc | Body `CreateQcBatchDto` |
| PUT | `qa-qc/qc-batches/{id}` | QaQc | Body `UpdateQcBatchDto` |
| POST | `qa-qc/qc-batches/{id}/delete` | QaQc | Body `DeleteQcBatchDto` |
| GET | `manager/qc-batches` | Admin/Mgr | Query `QcBatchQuery` |
| PUT | `manager/qc-batches/{id}` | Admin/Mgr | Body `UpdateQcBatchDto` |
| POST | `manager/qc-batches/{id}/delete` | Admin/Mgr | Body `DeleteQcBatchDto` |

## 2. Ràng buộc dữ liệu

### 2.1 Input DTO
| DTO | Trường |
|---|---|
| `AssignOperationDto` / `AssignOperationsDto` | `OrderId`, `OperationId`, `WorkerId` / `OrderId`, `WorkerId`, `OperationIds[]` (hợp lệ hết mới lưu) |
| `ReplaceAssignmentDto` / `CopyAssignmentsDto` | `NewWorkerId` / `FromOrderId`, `ToOrderId` |
| `CreateWorkAllocationDto` | `MovementType` (`HANDOVER`/`RETRIEVAL`), `WorkerId`, `OrderLineId`, `OperationId`, `Quantity` int, `RetrievalReason?` (bắt buộc khi thu hồi) |
| `SaveDailyAllocationDto` | `WorkDate`, `Items[]{WorkerId,OrderLineId,OperationId,Quantity}` (Quantity = tổng của ngày; 0 = bỏ), `Reason?` (bắt buộc khi hạ số) |
| `ConfirmOnBehalfDto` / `ConfirmWorkAllocationBatchDto` / `ReasonDto` | `OnBehalfReason` / `WorkAllocationIds[]` (all-or-nothing) / `Reason` |
| `SaveOutputDto` | `WorkDate`, `ShiftCode`, `OrderLineId`, `SewingTeamId?`, `Reason?` (bắt buộc sau hạn), `Rows[]{OperationId,WorkerId,Quantity,RowVer?}` (0 = xóa), `TransferExcess`=false |
| `CreateDefectDto` | `WorkDate`, `ShiftCode?`, `OrderLineId`, `OperationId` int, `ResponsibleWorkerId`, `DefectType` (**PascalCase**), `Quantity`, `ReasonCode` (**PascalCase**), `ReasonNote?` |
| `UpdateDefectDto` | `ShiftCode?`, `OperationId`, `ResponsibleWorkerId`, `DefectType`, `Quantity`, `ReasonCode`, `ReasonNote?`, `Reason?` (bắt buộc với Quản đốc), `RowVer` |
| `CancelDefectDto` | `Reason?` (bắt buộc mọi vai trò), `RowVer` |
| `CreateQcBatchDto` | `WorkDate`, `ShiftCode`, `BatchTime` TimeOnly, `SewingTeamId?` (QA/QC: lấy theo tài khoản), `OrderLineId`, `FinishedQty` |
| `UpdateQcBatchDto` / `DeleteQcBatchDto` | `FinishedQty`, `Reason?`, `RowVer` / `Reason?`, `RowVer` |

`RowVer` truyền trong JSON dạng base64.

### 2.2 DB Schema
**OperationAssignment** — `SewingTeamId`, `OrderId`, `OperationId`, `WorkerId` NN (FK Team/CustomerOrder/Operation/Employee); `ValidFrom` date NN; `ValidTo` date NULL (CHECK `>= ValidFrom`); `AssignedAt` def `fn_VnNow()`. **UNIQUE filtered** `(SewingTeamId,OrderId,OperationId,WorkerId) WHERE ValidTo IS NULL`.

**WorkAllocation** — `WorkDate` date NN def hôm nay (VN); `MovementType` varchar(10) NN CHECK `HANDOVER|RETRIEVAL`; `SewingTeamId`, `WorkerId`, `OrderLineId`, `OperationId` NN FK; `Quantity` int CHECK `>0`; `ConfirmedQty` NULL (`>=0`; ≠ Quantity cần `DiscrepancyReason` 500); `RetrievalReason` varchar(20) (thu hồi: `OPERATION_CHANGED|WORKER_ABSENT|STYLE_FINISHED|END_OF_DAY|ADJUSTED`); `RetrievalNote`, `OnBehalfReason`, `RejectReason` nvarchar(500); `ConfirmMode` varchar(10) NN CHECK `WORKER|ON_BEHALF|LEADER|SYSTEM` (`ON_BEHALF` cần `OnBehalfReason`); `Status` varchar(10) def `PENDING` CHECK `PENDING|CONFIRMED|REJECTED` (`CONFIRMED` cần `ConfirmedQty`; `REJECTED` cần `RejectReason`); `CreatedAt` def; `ConfirmedAt` NULL. Không có unique.

**OutputRecord** — PK `bigint`; `WorkDate`; `ShiftCode` varchar(10) CHECK `MORNING|AFTERNOON|OVERTIME`; `SewingTeamId`, `WorkerId`, `OperationId`, `OrderLineId` NN FK; `Quantity` int CHECK `>0`; `PieceRateId` **NN** FK; `IsOutsideAssignment`, `NoAttendanceWarning` bit def 0; `EditDeadline` NN; `Status` def `SAVED` CHECK `SAVED|LOCKED`; `EnteredAt` def; `UpdatedAt` NULL; `RowVer`. **UNIQUE** `(WorkDate,ShiftCode,SewingTeamId,OrderLineId,OperationId,WorkerId)`.

**DefectRecord** — `DefectCode` varchar(30) **UNIQUE**; `WorkDate` NN; `ShiftCode` NULL (3 ca); `SewingTeamId`, `OrderLineId`, `ResponsibleWorkerId`, `RecordedBy` NN FK; `OperationId` NULL (CHECK: NULL **khi và chỉ khi** `QC_LOSS`); `DefectType` varchar(10) CHECK `REWORK|SCRAP|OUTPUT_ERR|QC_LOSS`; `Quantity` CHECK `>0`; `DefectReasonCode` varchar(20) CHECK `SKIPPED_STITCH|CROOKED_SEAM|WRONG_SIZE|TORN|STAINED|OTHER`; `ReasonNote` nvarchar(500) (bắt buộc khi `OTHER`); `PieceRateId` NULL (bắt buộc với `SCRAP`,`OUTPUT_ERR`); `WorkerNotifiedAt`, `WorkerObjection`(500), `ObjectedAt` NULL; `EditDeadline` NN; `Status` def `RECORDED` CHECK `RECORDED|CONFIRMED|CANCELLED|LOCKED`; `RecordedAt` def; `UpdatedAt`; `RowVer`.

**QcBatch** — `WorkDate`; `ShiftCode` (3 ca); `BatchTime` time(0) NN; `SewingTeamId`, `OrderLineId`, `InspectorId` NN FK; `FinishedQty` int CHECK `<>0` và (`>0` hoặc có `DefectRecordId`); `EditDeadline` NN; `CreatedAt` def; `UpdatedAt`; `RowVer`; `DefectRecordId` NULL FK. **UNIQUE** `(WorkDate,ShiftCode,BatchTime,SewingTeamId,OrderLineId)`; **UNIQUE filtered** `DefectRecordId WHERE NOT NULL`.

## 3. Bảng DB chịu tác động
| Endpoint | INSERT | UPDATE | DELETE |
|---|---|---|---|
| POST assignments, `bulk`, `copy` | `OperationAssignment` | — | — |
| POST `{id}/replace` | `OperationAssignment` mới | dòng cũ (`ValidTo`) | — |
| POST `{id}/close` | — | `OperationAssignment.ValidTo` | cùng ngày tạo: có thể xóa `[?]` |
| POST `team-leader/work-allocations` | `WorkAllocation` | — | — |
| PUT `…/daily` | `WorkAllocation` (giao thêm / phiếu thu hồi) | phiếu chờ `[?]` | phiếu chờ `[?]` |
| POST confirm / confirm-batch / confirm-on-behalf (×2) | — | `WorkAllocation` (`Status=CONFIRMED`, `ConfirmedQty`, `ConfirmedAt`, `ConfirmMode`, `OnBehalfReason`) | — |
| POST `worker/…/{id}/reject` | — | `WorkAllocation` (`REJECTED`, `RejectReason`) | — |
| POST output-records (TL, Manager) | `OutputRecord`; `WorkAllocation` khi `TransferExcess` `[?]`; `AuditLog` (Manager) | `OutputRecord` | `OutputRecord` (Quantity=0) |
| POST `team-leader/defect-records` | `DefectRecord`; `QcBatch` âm (khi `QcLoss`); `Notification` `[?]` | — | — |
| PUT defect-records (×2) | `AuditLog` | `DefectRecord`; `QcBatch` âm `[?]` | — |
| POST defect cancel (×2) | `AuditLog` | `DefectRecord.Status=CANCELLED` | `QcBatch` âm của `QC_LOSS` `[?]` |
| POST `qa-qc/qc-batches` | `QcBatch` | — | — |
| PUT qc-batches (×2) | `AuditLog` (Manager) | `QcBatch` | — |
| POST qc delete (×2) | `AuditLog` (Manager) | — | `QcBatch` (xóa cứng — entity không có cột Status) |
| Mọi GET | — | `[?]` (xem 4.6) | — |

## 4. Lưu ý kỹ thuật cho QA

1. **Trigger (chỉ tên):** `trg_OperationAssignment_Check`, `trg_WorkAllocation_Check` (comment DDL: THROW 50050 khi tổng giao vượt số bộ BTP tổ đã nhận), `trg_OutputRecord_Check`, `trg_OutputRecord_PeriodLock`, `trg_DefectRecord_Check`, `trg_DefectRecord_PeriodLock`, `trg_QcBatch_PeriodLock` ⇒ kỳ khóa chặn INSERT/UPDATE/DELETE (409 hoặc mã nghiệp vụ `[?]`).
2. **View:** `vw_OperationAllocationProgress` (bảng tiến độ board), `vw_WorkerOutputCap` (trần sản lượng = giao − thu hồi đã xác nhận), `vw_TeamActingLeader` (tổ phó thay tổ trưởng vắng; không có endpoint trực tiếp trong batch).
3. **Chuỗi seed tối thiểu:** tổ SEWING → `OrderLineTeam` → `MaterialIssue` BTP đã `RECEIVED` → `WorkAllocation` `CONFIRMED` → `OutputRecord` (cần `PieceRate` `APPROVED`). Thiếu bước nào trigger/service sẽ chặn.
4. **Hoa/thường:** DB UPPER_SNAKE; input defect nhận PascalCase `Rework|Scrap|OutputErr|QcLoss`, `SkippedStitch|…|Other`; `DefectQuery.Status` ghi `Recorded|Confirmed|Cancelled`; `DefectDto` trả dạng nào `[?]`. `WorkAllocation` và `ShiftCode` dùng thẳng UPPER (`ALL` chỉ cho xem, không có trong CHECK).
5. **Ma trận quyền** (không token → 401): `team-leader/*` chỉ TL/Dep (Admin/Manager 403); `manager/*` Admin+Manager; `worker/*` chỉ Worker (TL 403); `qa-qc/*` chỉ QaQc (Admin 403); `common/my-defects` mọi role.
6. Cách ly tổ: `WorkAllocations` truyền `TeamId` tường minh; `OperationAssignments`, `OutputRecords`, `DefectRecords` TL **không** truyền `teamId` ở controller (service tự lấy) ⇒ bắt buộc có case IDOR tổ khác. `manager/defect-records` và `team-leader` dùng chung `ListForTeamAsync`. Tự thu hồi/tự xác nhận (`SYSTEM`, cửa sổ 60 phút `AllocationAutoConfirmWindow`) có thể làm GET ghi DB `[?]`.
7. Cửa sổ thời gian: sửa lỗi 24 giờ (`DefectEditWindow`), sản lượng đến hết ngày làm việc kế tiếp, QC đến hết ca ⇒ seed `EditDeadline` quá khứ/tương lai trực tiếp.
8. **Bất thường:**
   - `CreateDefectDto.OperationId` là `int` non-null nhưng DB bắt `NULL` với `QC_LOSS` (DTO comment: "bỏ qua").
   - `DefectQuery` comment chỉ liệt kê `Rework|Scrap`, không có `OutputErr|QcLoss`, `Locked`.
   - `WorkerObjection/ObjectedAt` còn trong DB, không có endpoint phản đối (DEV-ALL-106) ⇒ `CONFIRMED` của defect không đạt được qua API batch này.
   - `ConfirmMode` NOT NULL không default.
   - `QaQc/on-line` nhận `sewingTeamId` từ client ⇒ kiểm tra QA/QC có xem/ghi được tổ khác không.
   - Rework không khóa `PieceRateId`; `DefectDto.ScrapUnitRate` là join.

## Đồng bộ Spec Round 1 (Nhóm B & C — chốt theo hành vi ứng dụng)

Phần này thay thế kỳ vọng cũ của các ca dưới đây. Cột "Hành vi chốt" ghi hành vi thực tế của app (trong ngoặc là spec cũ).

| Test Case | Endpoint / Chức năng | Hành vi chốt |
|---|---|---|
| IT_B9_114, IT_B9_115 | Ghi lỗi may | Mã lý do đang gửi bị coi là “Khác”, bắt buộc ghi chú |
| IT_B9_002, IT_B9_013 | Phân công | Gửi lại / thay bằng chính người cũ → 200 |
| IT_B9_021 | Chép phân công sang đơn tổ khác | 200 “Đã chép 0” (spec 400/403) |
| IT_B9_099 | Sửa sản lượng quá hạn | 403 kể cả khi có lý do |
| IT_B9_094 | Ghi sản lượng | `shiftCode` chữ thường được nhận |
| IT_B9_003, IT_B9_006, IT_B9_007, IT_B9_051, IT_B9_125 | Phân công, giao việc | 409 |
| IT_B9_017, IT_B9_098, IT_B9_155 | Đóng phân công; sửa quá hạn; suất ăn tổ khác | 404 / 403 / 400 thay vì 409 / 403 |
| IT_B9_004, IT_B9_034, IT_B9_055, IT_B9_087, IT_B9_126, IT_B9_148, IT_B9_153, IT_B9_161 | Giao việc, sản lượng, QC | Mã riêng thay vì `COMMON_DB_RULE` / `COMMON_DUPLICATE` |
