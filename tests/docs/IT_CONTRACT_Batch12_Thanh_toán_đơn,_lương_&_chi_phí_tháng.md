# IT_CONTRACT — Batch 12: Thanh toán đơn, lương & chi phí tháng

Nguồn: Controller, DTO, Entity, EF Configuration, DDL `CREATE TABLE`/index, `*BaseController`, `ExcelUploadGuard`, filter/middleware, `Roles`, `TextLimits`, `PageQuery`, `PayrollCodes`, `MonthlyCostCodes`. Không đọc Service/Repository/Validator/Program.cs/thân Trigger-View. `[?]` = chưa xác nhận.

## 0. Quy ước chung
- Prefix: `accountant`=`Accountant` (**Admin → 403**); `admin`=`Admin`; `common/my-*`=`[Authorize]`.
- Upload Excel (`ExcelUploadGuard`): thiếu / rỗng / không phải `.xlsx` / >10MB → `400` `ErrorCodes.ImportFileInvalid`.
- Lỗi DB: unique → `409 COMMON_DUPLICATE`; CHECK/FK → `409 COMMON_CONSTRAINT_VIOLATION`; trigger → `409 COMMON_DB_RULE`; RowVersion → `409 COMMON_CONCURRENCY_CONFLICT`. Tháng khóa → 409 (MSG21).

## 1. Bảng Endpoints
| Method | URL (`/api/v1/…`) | Role | Tham số |
|---|---|---|---|
| GET | `accountant/order-payments` | Accountant | `OrderPaymentQuery{State?}`+Page |
| GET | `accountant/order-payments/{id}` | Accountant | `id` = **OrderId** |
| PUT | `accountant/order-payments/{id}/final-amount` | Accountant | Body `SetFinalAmountDto` |
| POST | `accountant/order-payments/{id}/payments` | Accountant | Body `AddOrderPaymentDto` |
| PUT | `accountant/order-payments/{id}/payments/{paymentId}` | Accountant | Body `UpdateOrderPaymentDto` |
| GET | `accountant/payrolls` | Accountant | Query `periodMonth` |
| GET | `accountant/payrolls/export` | Accountant | `periodMonth` → xlsx |
| POST | `accountant/payrolls/import/preview` | Accountant | multipart `file` |
| POST | `accountant/payrolls/import` | Accountant | multipart `file`, query `periodMonth` |
| GET | `accountant/payrolls/{id}/file` | Accountant | xlsx đã nhập |
| POST | `accountant/payrolls/{id}/submit` | Accountant | — |
| POST | `accountant/payrolls/{id}/withdraw` | Accountant | — |
| GET | `admin/payrolls` | Admin | `PayrollQuery{Status?,Page=1,PageSize=20}` |
| GET | `admin/payrolls/{id}` | Admin | — |
| GET | `admin/payrolls/{id}/file` | Admin | xlsx |
| POST | `admin/payrolls/{id}/approve` | Admin | — |
| POST | `admin/payrolls/{id}/reject` | Admin | Body `{Reason}` |
| POST | `admin/payrolls/{id}/reopen` | Admin | Body `{Reason}` |
| GET | `common/my-payslips` | đã đăng nhập | — |
| GET | `common/my-payslips/{periodMonth}` | đã đăng nhập | route chuỗi `YYYY-MM` |
| GET | `common/my-estimated-pay` | đã đăng nhập | `From?`, `To?` (mặc định đầu tháng → hôm nay) |
| GET | `common/my-estimated-pay/days/{date}` | đã đăng nhập | route `DateOnly` |
| GET | `accountant/monthly-costs` | Accountant | `periodMonth` |
| GET | `accountant/monthly-costs/template` | Accountant | xlsx |
| POST | `accountant/monthly-costs/import/preview` | Accountant | `file`, `periodMonth` |
| POST | `accountant/monthly-costs/import` | Accountant | `file`, `periodMonth` |
| POST | `accountant/monthly-costs/import/rows/preview` | Accountant | Body `MonthlyCostRowsDto` |
| POST | `accountant/monthly-costs/import/rows` | Accountant | Body `MonthlyCostRowsDto` |

## 2. Ràng buộc dữ liệu

### 2.1 Input DTO
| DTO | Trường |
|---|---|
| `SetFinalAmountDto` | `Amount` decimal (âm/0 hợp lệ), `Reason?` (bắt buộc khi sửa), `RowVer` |
| `AddOrderPaymentDto` | `PaymentDate`, `Amount`, `PaymentMethod`, `PaymentNote?`, `RowVer` |
| `UpdateOrderPaymentDto` | như trên + `Reason` (bắt buộc) |
| `RejectPayrollDto` / `ReopenPayrollDto` | `Reason` |
| `MonthlyCostRowsDto` | `PeriodMonth`, `Rows[]{RowNumber,CostCategoryCode?,CostType?,ProductCode?,Amount?,Quantity?,Note?,ParseError?}` |

`RowVer` của thanh toán đơn là RowVer của **CustomerOrder** (`OrderPaymentDto.RowVer`; `OrderPayment` không có RowVer).

### 2.2 DB Schema
**CustomerOrder** (cột liên quan) — `FinalAmount` decimal(18,2) NULL (âm được); `FinalAmountReason` nvarchar(500) NULL, CHECK **bắt buộc khi `FinalAmount` có giá trị, kể cả lần nhập đầu**; `FinalAmountSetAt` datetime2(0) NULL; `Status` CHECK `NEW|IN_PRODUCTION|IN_DELIVERY|PARTIALLY_DELIVERED|DELIVERED|COMPLETED|CANCELLED|STOPPED`; `RowVer`.

**OrderPayment** — `OrderId` NN FK; `PaymentDate` date NN; `Amount` decimal(18,2) CHECK `<>0`; `PaymentMethod` varchar(20) CHECK `BANK_TRANSFER|CASH`; `PaymentNote`, `EditReason` nvarchar(500); `CreatedAt` def `fn_VnNow()`; `UpdatedAt` NULL; CHECK `UpdatedAt` và `EditReason` cùng NULL hoặc cùng có.

**AccountingPeriod** — `PeriodMonth` char(7) **UNIQUE**, dạng `YYYY-MM`; `StartDate`, `EndDate` NN (`End>=Start`); `Status` def `OPEN` CHECK `OPEN|LOCKED` (`LOCKED` cần `LockedAt`).

**Payroll** — `PeriodId` NN FK **UNIQUE** (một bảng/tháng); `Status` def `DRAFT` CHECK `DRAFT|PENDING_APPROVAL|APPROVED|REJECTED` (`REJECTED` cần `RejectReason` 500; `APPROVED` cần `ApprovedAt`); `SubmittedAt` NULL; `RowVer`.

**Payslip** — `PayrollId`, `EmployeeId` NN; `WorkDays` decimal(5,2) NULL; `TotalAdditions/TotalDeductions/Insurance` decimal(18,2) def 0; `NetPay` decimal(18,2) NN. **UNIQUE** `(PayrollId,EmployeeId)`.

**PayslipItem** — `PayslipId` NN; `ItemGroup` varchar(15) CHECK `ADDITION|DEDUCTION|INSURANCE|INFO`; `ItemName` nvarchar(100) NN; `Amount` decimal(18,2) NN; `SortOrder` smallint def 0.

**MonthlyCost** — `PeriodId` NN; `CostCategoryCode` varchar(30) CHECK `MEALS|FUEL|UTILITIES|PREMISES|MACHINE_REPAIR|MACHINE_SUPPLIES|STATIONERY|MATERIALS_BOUGHT|SCRAP|OTHER`; `CostType` CHECK `FIXED|VARIABLE` (`VARIABLE` cần `ProductId`); `Amount` decimal(18,2) `>=0`; `Quantity` int NULL; `Note` nvarchar(300); `ImportedAt` def. **UNIQUE** `(PeriodId,CostCategoryCode,ProductId)` không filter.

**Attachment** (file import) — `OwnerType` `PAYROLL`/`ACCOUNTING_PERIOD`, `Purpose='IMPORT_FILE'`, `FileUrl` nvarchar(500) NN (S3), `IsCurrent` def 1.

## 3. Bảng DB chịu tác động
| Endpoint | INSERT | UPDATE | DELETE |
|---|---|---|---|
| PUT `…/final-amount` | `AuditLog` | `CustomerOrder` (`FinalAmount`, `FinalAmountReason`, `FinalAmountSetAt` lần đầu); `Status` `[?]` | — |
| POST `…/payments` | `OrderPayment`, `AuditLog` | `CustomerOrder` (đổi `RowVer`; `Status` `[?]`) | — |
| PUT `…/payments/{paymentId}` | `AuditLog` | `OrderPayment` (`UpdatedAt`, `EditReason`…), `CustomerOrder` `[?]` | — |
| POST `payrolls/import` | `AccountingPeriod` (nếu chưa có) `[?]`, `Payroll` (`DRAFT`), `Payslip`, `PayslipItem`, `Attachment` | `Payroll` (nhập lại); `Attachment` cũ | `Payslip`, `PayslipItem` cũ `[?]` |
| POST `submit` / `withdraw` | `AuditLog` `[?]` | `Payroll.Status` (+`SubmittedAt`) | — |
| POST `approve` | `AuditLog`; `Notification` `[?]` | `Payroll` (`APPROVED`, `ApprovedAt`), `AccountingPeriod` (`LOCKED`, `LockedAt`); `OutputRecord`/`DefectRecord`/`CuttingLay` → `LOCKED` `[?]` | — |
| POST `reject` | `AuditLog` | `Payroll` (`REJECTED`, `RejectReason`) | — |
| POST `reopen` | `AuditLog` (`UNLOCK` + Reason) | `Payroll` (`DRAFT`), `AccountingPeriod` (`OPEN`) | — |
| POST `monthly-costs/import`, `import/rows` | `AccountingPeriod` `[?]`, `MonthlyCost`; `Attachment` (bản file) `[?]` | — | `MonthlyCost` cũ của tháng (thay toàn bộ) |
| preview / template / export / mọi GET | — | — | — |

## 4. Lưu ý kỹ thuật cho QA
1. **Trigger (chỉ tên):** `trg_MonthlyCost_PeriodLock`; khóa tháng còn chặn `trg_OutputRecord_PeriodLock`, `trg_DefectRecord_PeriodLock`, `trg_QcBatch_PeriodLock`, `trg_AttendanceAdjustment_PeriodLock` (hàm `fn_IsPeriodLocked`). Test `approve` nên dùng tháng riêng để không khóa dữ liệu batch khác.
2. **View:** `vw_PayrollExportData` (export), `vw_WorkerDailyEstimatedPay` (lương tạm tính), `vw_DailyMealTotal` (đối soát MEALS — cảnh báo mềm, không chặn import).
3. **Hoa/thường:** DB UPPER_SNAKE (`DRAFT`, `PENDING_APPROVAL`, `BANK_TRANSFER`); `PayrollQuery.Status` theo comment là PascalCase (`PendingApproval`), DTO trả dạng nào `[?]`; `OrderPaymentQuery.State` = `NotSet|Unpaid|Partial|Settled` (tính toán, không lưu DB); `PaymentMethod` input dạng nào (`BankTransfer` vs `BANK_TRANSFER`) `[?]`; `RowStatus` preview = `Valid|Error|Duplicate`.
4. **Ma trận quyền** (không token → 401)

| Nhóm | Admin | Accountant | Role khác |
|---|---|---|---|
| `accountant/order-payments`, `payrolls`, `monthly-costs` | 403 | ✔ | 403 |
| `admin/payrolls` | ✔ | 403 | 403 |
| `common/my-payslips`, `my-estimated-pay` | ✔ (của mình) | ✔ | ✔ |

IDOR: `my-*` chỉ dùng `EmployeeId` từ token; phiếu lương chỉ hiện khi `APPROVED`. `payments/{paymentId}` thuộc đơn khác `{id}` phải bị chặn.

5. **Bất thường / điểm lệch**
   - `SetFinalAmountDto.Reason?` comment chỉ bắt buộc khi sửa, nhưng `CK_CustomerOrder_Final` bắt `FinalAmountReason` ngay khi có `FinalAmount` ⇒ nhập lần đầu không lý do có thể `409` hoặc service tự điền `[?]`.
   - `PayrollSummaryDto.ReopenReason`, `ImportedAt`, `HasImportedFile`, `TotalAmount` không phải cột `Payroll` (AuditLog / Attachment / Σ `NetPay`).
   - `PayrollDetailDto.Payslips[].Items[].Section/Unit/TextValue` suy từ `PayslipLayout`, không lưu cột.
   - File import lưu S3 (`Attachment.FileUrl`) ⇒ test host cần storage giả/cục bộ.
   - Excel bảng lương định danh nhân viên bằng **mã chấm công** (`AttendanceCode`), không phải `EmployeeCode` ⇒ seed nhân viên có `AttendanceCode`.
   - `UQ_MC`: `ProductId` NULL coi là bằng nhau ⇒ mỗi tháng một dòng FIXED / khoản mục.
   - `MonthlyCostRowsDto.PeriodMonth` nằm trong body, còn `import` dùng query.
   - `OrderAmount` = Σ số lượng × đơn giá CMT; không được lộ đơn giá (GBR-02).
   - Không có endpoint xóa `OrderPayment`; cửa sổ sửa 24 giờ tính từ `CreatedAt` (final-amount: từ `FinalAmountSetAt`) ⇒ seed lùi thời gian để test quá hạn.
   - `PayrollQuery` không kế thừa `PageQuery` (không có `Keyword/SortBy`, giới hạn `PageSize` `[?]`).

## Đồng bộ Spec Round 1 (Nhóm B & C — chốt theo hành vi ứng dụng)

Phần này thay thế kỳ vọng cũ của các ca dưới đây. Cột "Hành vi chốt" ghi hành vi thực tế của app (trong ngoặc là spec cũ).

| Test Case | Endpoint / Chức năng | Hành vi chốt |
|---|---|---|
| IT_B12_054, IT_B12_055, IT_B12_056, IT_B12_108, IT_B12_127 | Import bảng lương, chi phí tháng | 200 “Chỉ các dòng hợp lệ được nhập” (spec 400 + rollback). **Nếu không chủ ý thì chuyển A5** |
| IT_B12_107, IT_B12_109, IT_B12_110, IT_B12_112, IT_B12_113, IT_B12_114, IT_B12_115, IT_B12_125, IT_B12_126 | Import chi phí tháng | 409 `MONTHLY_COST_EXCEL_EMPTY` (spec 400) |
| IT_B12_052, IT_B12_075 | Import lương; khóa kỳ | `PAYROLL_EXCEL_INVALID`, `ATTENDANCE_PERIOD_LOCKED` |
