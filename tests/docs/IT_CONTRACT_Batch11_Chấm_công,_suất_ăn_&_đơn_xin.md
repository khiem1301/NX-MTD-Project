# IT_CONTRACT — Batch 11: Chấm công, suất ăn & đơn xin

Nguồn: Controller, DTO, Entity, EF Configuration, DDL `CREATE TABLE`/index, `*BaseController`, filter/middleware, `Roles`, `TextLimits`, `PageQuery`, `AttendanceCodes`, `RequestConstants`, `RequestTypePolicies`. Không đọc Service/Repository/Validator/Program.cs/thân Trigger-View-Procedure. `[?]` = chưa xác nhận.

## 0. Quy ước chung
- `accountant/attendance` **không dùng base**: role `Accountant,Admin,Manager`.
- `agent/attendance-sync`: `[AllowAnonymous]` + header **`X-Agent-Key`** = config `Attendance:AgentApiKey`; thiếu/sai/chưa cấu hình → `401 AUTH_UNAUTHORIZED` (mã chuỗi theo `ErrorCodes.AuthUnauthorized` `[?]`). Test host phải đặt khóa này.
- Lỗi DB: unique → `409 COMMON_DUPLICATE`; CHECK/FK → `409 COMMON_CONSTRAINT_VIOLATION`; trigger → `409 COMMON_DB_RULE`; RowVersion → `409 COMMON_CONCURRENCY_CONFLICT`.

## 1. Bảng Endpoints
| Method | URL (`/api/v1/…`) | Role | Tham số |
|---|---|---|---|
| GET | `accountant/attendance/sync-health` | Acc/Admin/Mgr | — |
| GET | `accountant/attendance/sync-sessions` | **Admin** `[?]` (xem 4.5) | `take`, `status?` |
| GET | `accountant/attendance/rj-employees` | Acc/Admin/Mgr | `onlyUnmapped` |
| POST | `accountant/attendance/rj-employees/sync` | Acc/Admin/Mgr | — |
| GET | `accountant/attendance/timesheets` | Acc/Admin/Mgr | `TimesheetQuery` |
| GET | `accountant/attendance/timesheets/summary` | Acc/Admin/Mgr | `TimesheetQuery` |
| POST | `accountant/attendance/adjustments` | Acc/Admin/Mgr | Body `CreateAttendanceAdjustmentDto` |
| GET | `accountant/attendance/adjustments` | Acc/Admin/Mgr | `AdjustmentQuery` |
| POST | `accountant/attendance/import/preview` | **Admin** `[?]` | multipart `file` |
| POST | `accountant/attendance/import` | **Admin** `[?]` | multipart `file` |
| GET | `team-leader/attendance/timesheets` | TL/Dep | `TimesheetQuery`; tổ mình |
| GET | `team-leader/attendance/timesheets/summary` | TL/Dep | như trên |
| GET | `common/my-attendance/timesheets` | đã đăng nhập | `TimesheetQuery`; của mình |
| GET | `common/my-attendance/timesheets/summary` | đã đăng nhập | như trên |
| GET | `agent/attendance-sync/cursor` | X-Agent-Key | — |
| POST | `agent/attendance-sync/punches` | X-Agent-Key | Body `IngestPunchesDto` |
| POST | `agent/attendance-sync/employees` | X-Agent-Key | Body `SyncRjEmployeesDto` |
| POST | `agent/attendance-sync/heartbeat` | X-Agent-Key | — |
| GET | `common/rj-employees` | Admin,Manager,Accountant | `onlyUnmapped` |
| GET | `accountant/meals/summary` | Accountant | `date?` (mặc định hôm nay) |
| POST | `accountant/meals/guest-count` | Accountant | Body `SetGuestMealDto` |
| POST | `accountant/meals/price` | Accountant | Body `SetMealPriceDto` |
| GET | `team-leader/meals/suggestion` | TL/Dep | `date?` |
| GET | `team-leader/meals/members` | TL/Dep | `date?` |
| POST | `team-leader/meals/confirmation` | TL/Dep | Body `ConfirmTeamMealDto` |
| PATCH | `team-leader/meals/members` | TL/Dep | Body `SetTeamMemberMealDto` |
| GET | `common/my-meals/today` | đã đăng nhập | `date?` |
| PATCH | `common/my-meals/today` | đã đăng nhập | Body `SetMyMealDto` |
| GET | `admin/meal-settings` | Admin | — |
| PUT | `admin/meal-settings` | Admin | Body `MealSettingsDto` |
| GET | `common/requests/types` | đã đăng nhập | — |
| GET | `common/requests` | đã đăng nhập | `RequestQuery{RequestType?,Status?}`+Page (đơn của tôi) |
| GET | `common/requests/{id}` | đã đăng nhập | — |
| POST | `common/requests` | đã đăng nhập (policy theo loại, §4.4) | Body `CreateRequestDto` |
| PUT | `common/requests/{id}` | đã đăng nhập | Body `UpdateRequestDto` |
| POST | `common/requests/{id}/cancel` | đã đăng nhập | Body `CancelRequestDto` |
| GET | `common/request-inbox` | Handlers + TL/Dep | `RequestQuery` |
| POST | `common/request-inbox/{id}/approve` | như trên | Body `ApproveRequestDto` |
| POST | `common/request-inbox/{id}/reject` | như trên | Body `RejectRequestDto` |
| POST | `common/request-inbox/{id}/complete` | như trên | Body `CompleteRequestDto` |
| POST | `common/request-inbox/{id}/not-complete` | như trên | Body `NotCompleteRequestDto` |

`Handlers` = Admin, Manager, Accountant, WarehouseKeeper, Electrician.

## 2. Ràng buộc dữ liệu

### 2.1 Input DTO
| DTO | Trường |
|---|---|
| `TimesheetQuery` | `FromDate`, `ToDate` (bắt buộc), `TeamId?`, `EmployeeId?`, `OnlyMissingPunch?`, `Keyword?`, `Page`=1, `PageSize`=20, `SortBy?`, `SortDir?` (không kế thừa `PageQuery`) |
| `AdjustmentQuery` | `FromDate`, `ToDate`, `EmployeeId?`, `Keyword?`, phân trang |
| `CreateAttendanceAdjustmentDto` | `EmployeeId`, `WorkDate`, `AdjustmentType`, `Reason`, `RequestId?`, `CheckIn?`, `CheckOut?` |
| `IngestPunchesDto` | `Punches[]{SourceRecordId?,AttendanceCode int,PunchTime}`, `FileName?` |
| `SyncRjEmployeesDto` | `Employees[]{AttendanceCode,FullName,RjEmployeeCode?}` (replace-all) |
| `SetGuestMealDto` / `SetMealPriceDto` | `MealDate`, `GuestCount`, `GuestNote?` / `MealDate`, `MealPrice` |
| `ConfirmTeamMealDto` | `MealDate`, `MealCount?` (comment: lấy từ số `WillEat`) |
| `SetTeamMemberMealDto` / `SetMyMealDto` | `MealDate`, `EmployeeId`, `WillEat` / `MealDate?`, `WillEat` |
| `MealSettingsDto` | `ReminderTime`, `CutoffTime` chuỗi `HH:mm` |
| `CreateRequestDto` | `RequestType` (**PascalCase**), `Title?`, `Content?`, `TargetDate?`, `OrderId?`, `WorkOrderId?`, `KpiTargetId?`, `MaterialIssueId?`, `DefectRecordId?`, `Lines[]?`, `HandlerRole?` (PascalCase, chỉ đơn Khác) |
| `RequestLineInput` | `MaterialId?`, `OrderLineId?`, `ProductComponentMaterialId?`, `ItemDescription?`, `Quantity` |
| `Update/Approve/Reject/Complete/NotComplete/Cancel` | đều kèm `RowVer`; `Reject.Reason`, `NotComplete.Reason` bắt buộc; `Approve.Note?`, `Complete.ResultNote?`, `Cancel.Reason?` |

### 2.2 DB Schema
**AttendanceSyncSession** — `Source` varchar(15) CHECK `RJ_SYNC|EXCEL_IMPORT`; `StartedAt` def; `FinishedAt`, `LastSourceRecordId` NULL; `RecordsReceived/Inserted` int def 0; `Status` def `RUNNING` CHECK `RUNNING|SUCCEEDED|FAILED`; `ErrorMessage` nvarchar(1000); `FileName` nvarchar(300).

**AttendanceLog** — PK bigint; `AttendanceCode` int NN; `PunchTime` datetime2(0) NN; `WorkDate` computed; `SourceRecordId` NULL; `EmployeeId` NULL FK (NULL = chưa map); `SyncSessionId` NN FK. **UNIQUE** `(AttendanceCode,PunchTime)`; **UNIQUE filtered** `SourceRecordId WHERE NOT NULL`.

**RjEmployeeSnapshot** — PK `AttendanceCode`; `FullName` nvarchar(200) NN; `RjEmployeeCode` nvarchar(50); `SyncedAt` def.

**AttendanceAdjustment** — `EmployeeId`, `WorkDate` NN; `AdjustmentType` varchar(20) CHECK `FORGOT_PUNCH|FINGERPRINT_FAIL|OFFSITE_WORK|APPROVED_REQUEST` (loại cuối cần `RequestId`); `Reason` nvarchar(500) NN; `CheckIn/CheckOut` time(0) NULL; `RecordedAt` def. **UNIQUE** `(EmployeeId,WorkDate)`.

**DailyTimesheet** — `EmployeeId`, `WorkDate` NN; `CheckIn/Out` NULL; `WorkedHours` decimal(5,2) def 0; `WorkdayValue` decimal(4,2) def 0 CHECK `0..1.5`; `OvertimeHours` decimal(5,2) CHECK `>=0`; `IsMissingPunch`, `HasExtraPunch` def 0; `IsSunday`, `Source`(`FINGERPRINT|ADJUSTMENT`) computed; `AttendanceAdjustmentId` NULL FK; `Note` nvarchar(300); `UpdatedAt` def. **UNIQUE** `(EmployeeId,WorkDate)`.

**DailyMeal** — `MealDate` **UNIQUE**; `Status` def `OPEN` CHECK `OPEN|AUTO_CLOSED|CLOSED|KITCHEN_NOTIFIED`; `OfficeCount`, `GuestCount` int def 0 CHECK `>=0`; `GuestNote` nvarchar(300); `MealPrice` decimal(18,2) NULL `>=0`; `AttendanceIncomplete` def 0; `AutoClosedAt/ClosedAt/KitchenNotifiedAt` NULL.

**TeamMealConfirmation** — `DailyMealId`, `TeamId` NN; `MealCount` `>=0`; `AttendanceCount` def 0; `Source` CHECK `CONFIRMED|ATTENDANCE` (`CONFIRMED` cần `ConfirmedAt`); `RemindedAt` NULL. **UNIQUE** `(DailyMealId,TeamId)`.

**MealRegistration** — `DailyMealId`, `EmployeeId` NN; `TeamId` NULL; `WillEat` def 1; `UpdatedByEmployeeId`, `UpdatedAt` NULL. **UNIQUE** `(DailyMealId,EmployeeId)`.

**SystemSetting** — PK `SettingKey` varchar(50); `SettingValue` nvarchar(200) NN; `Description` nvarchar(500); `UpdatedAt` def. Key liên quan: `MEAL_REMINDER_TIME`, `MEAL_CUTOFF_TIME`, `ATTENDANCE_SYNC_MINUTES`, `ATTENDANCE_ALERT_MINUTES`, `RJ_EMPLOYEE_SYNC_REQUESTED`, `REQUEST_MAX_PHOTOS`.

**Request** — `RequestCode` varchar(30) **UNIQUE**; `RequestTypeCode` varchar(30) CHECK 13 loại; `Status` varchar(20) NN CHECK `PENDING_APPROVAL|PENDING_PROCESSING|APPROVED|REJECTED|COMPLETED|CANCELLED|NOT_COMPLETED` (`REJECTED` cần `DecisionNote`, `NOT_COMPLETED` cần `ResultNote`); `OrderId`, `WorkOrderId`, `KpiTargetId`, `MaterialIssueId`, `MaterialReceiptId`, `DefectRecordId`, `CreatedBy`, `CreatedByTeamId` NULL; `TargetDate/To` date; `ExpectedDeliveryCount` smallint `>=1`; `Title` nvarchar(200); `Content` nvarchar(2000); `DecisionNote`, `ResultNote` nvarchar(1000); `HandlerRoleCode` varchar(30)/`HandlerTeamId`: chỉ `OTHER` (`TEAM_LEADER` + tổ, hoặc `ADMIN|MANAGER|ACCOUNTANT|WAREHOUSE_KEEPER` không tổ); `ShortageResolution` CHECK `REPLENISH|NO_REPLENISH`; `CreatedAt` def; `RowVer`. **UNIQUE filtered** `DefectRecordId WHERE NOT NULL`; `MaterialReceiptId WHERE NOT NULL AND type='SHORT_DELIVERY'`.

**RequestLine** — `RequestId` NN; `MaterialId`/`OrderLineId` không cùng lúc; ít nhất một trong `MaterialId, OrderLineId, ProductComponentMaterialId, ItemDescription`(nvarchar(300)); `Quantity` decimal(18,3) `>0`; `ReplenishQty`, `MaterialReceiptLineId`, `PurchaseOrderLineId`, `OrderMaterialId` NULL (2 cột cuối loại trừ nhau).

## 3. Bảng DB chịu tác động
| Endpoint | INSERT | UPDATE | DELETE |
|---|---|---|---|
| POST `agent/…/punches` | `AttendanceSyncSession`, `AttendanceLog`, `DailyTimesheet` | `AttendanceSyncSession`, `DailyTimesheet` | — |
| POST `agent/…/employees` | `RjEmployeeSnapshot` | `SystemSetting` (cờ yêu cầu) `[?]` | `RjEmployeeSnapshot` cũ |
| POST `agent/…/heartbeat` | `AttendanceSyncSession` `[?]` | `[?]` | — |
| POST `rj-employees/sync` | `SystemSetting` `[?]` | `SystemSetting` `RJ_EMPLOYEE_SYNC_REQUESTED` | — |
| POST `adjustments` | `AttendanceAdjustment`, `DailyTimesheet` | `DailyTimesheet`; `Request` `[?]` | — |
| POST `import` | như `punches` (`EXCEL_IMPORT`) | như trên | — |
| POST `import/preview` | — | — | — |
| POST `accountant/meals/guest-count` | `DailyMeal` `[?]` | `DailyMeal.GuestCount/GuestNote` | — |
| POST `accountant/meals/price` | — | `DailyMeal.MealPrice` | — |
| POST `team-leader/meals/confirmation` | `TeamMealConfirmation`, `DailyMeal`/`MealRegistration` `[?]` | `TeamMealConfirmation` | — |
| PATCH meals members / my-meals | `MealRegistration` `[?]` | `MealRegistration.WillEat/UpdatedBy/At`, `TeamMealConfirmation.MealCount` `[?]` | — |
| PUT `admin/meal-settings` | `SystemSetting` `[?]` | `SystemSetting` 2 key | — |
| POST `common/requests` | `Request`, `RequestLine`, `AuditLog`, `Notification` `[?]` | — | — |
| PUT `common/requests/{id}` | `RequestLine` `[?]`, `AuditLog` | `Request` | `RequestLine` cũ `[?]` |
| cancel / approve / reject / complete / not-complete | `AuditLog`, `Notification` `[?]` | `Request` (`Status`, `DecidedAt/DecisionNote` hoặc `CompletedAt/ResultNote`) | — |
| GET meals summary/suggestion/members/today | `DailyMeal`, `MealRegistration` có thể được sinh khi đọc `[?]` | — | — |

## 4. Lưu ý kỹ thuật cho QA
1. **Trigger (chỉ tên):** `trg_AttendanceLog_Guard`, `trg_AttendanceAdjustment_PeriodLock`, `trg_DailyMeal_GuestCutoff`, `trg_TeamMeal_Cutoff`, `trg_MealRegistration_Cutoff`, `trg_RequestLine_Check`. **Thủ tục:** `usp_Attendance_IngestBatch`, `usp_Attendance_RebuildTimesheet`, `usp_Attendance_ApplyAdjustment`, `usp_Attendance_MapCode`. **View:** `vw_DailyMealTotal` (`TeamTotal`, `TotalMeals`, `TotalAmount`).
2. Giờ chốt suất ăn bị chặn ở DB ⇒ seed ngày tương lai hoặc đặt `Status`/`MEAL_CUTOFF_TIME` phù hợp, tránh test phụ thuộc giờ chạy. Tên JOB-02/03 (08:15, 08:30) chạy nền có thể can thiệp dữ liệu test host `[?]`.
3. **Hoa/thường:** DB UPPER_SNAKE; `RequestType`, `Status` query/input và `HandlerRole` là **PascalCase** (`SpareParts`, `PendingApproval`); `AdjustmentType` — chuỗi `AdjustmentType.All` dạng UPPER. `RequestDetailDto` trả PascalCase `[?]`.
4. **Policy tạo / xử lý đơn** (`RequestTypePolicies`)

| Loại | Người tạo (loại tổ) | Xử lý | Cần duyệt |
|---|---|---|---|
| SpareParts, NewMachine | Electrician | Admin | ✔ |
| MachineSupplies | Electrician | Accountant | ✔ |
| AttendanceCorrection | TL/Dep (CUTTING, SEWING) | Accountant | ✔ |
| MaterialSupplement | TL/Dep, WarehouseKeeper | Manager | ✔ |
| DefectiveMaterial | TL/Dep (CUTTING) | Manager | ✔ |
| ReplacementCutting | TL/Dep (SEWING) | Manager | ✔ |
| MaterialRequisition | TL/Dep (CUTTING, SEWING) | WarehouseKeeper | ✔ |
| SemiFinishedRequisition | TL/Dep (SEWING) | WarehouseKeeper | ✔ |
| MachineRepair | TL/Dep (CUTTING, SEWING) | Electrician | ✘ |
| ShortDelivery, MaterialPurchase | không ai (hệ thống) | Manager | ✘ |
| Other | mọi role | chọn: Admin, Manager, Accountant, WarehouseKeeper, TeamLeader | ✔ |

Admin có xử lý thay Manager hay không `[?]`.

5. **Phân quyền chéo / bất thường:**
   - `[Authorize(Roles=Admin)]` ở action cộng dồn (AND) với attribute class `Accountant,Admin,Manager` ⇒ chỉ Admin qua; Accountant/Manager → 403.
   - `team-leader/attendance`, `team-leader/meals`: tài khoản không tổ → **403 `AuthForbidden`** "Tài khoản chưa được gán tổ."
   - `team-leader` timesheet dùng `TimesheetScope.ForTeam` ⇒ test IDOR bằng `TeamId`/`EmployeeId` tổ khác trong query; tương tự `common/my-attendance`.
   - `common/requests/{id}` chỉ `[Authorize]` ⇒ phải test người ngoài đọc đơn người khác (403/404 `[?]`).
   - `accountant/meals` chỉ Accountant (Admin → 403), khác `accountant/attendance`.
   - `common/request-inbox`: Worker, QaQc → 403.
6. `MapAttendanceCodeDto`, `UnmappedCodeDto` có DTO nhưng **không controller nào trong batch** expose map mã.
7. `CreateRequestDto` không có `MaterialReceiptId`; `UpdateRequestDto` không đổi được loại/liên kết.
8. `ConfirmTeamMealDto.MealCount` tùy chọn, comment nói lấy từ `WillEat` ⇒ giá trị gửi lên có bị bỏ qua không `[?]`.
9. `IFormFile file` không nullable: thiếu file → 400 của `[ApiController]`.

## Đồng bộ Spec Round 1 (Nhóm B & C — chốt theo hành vi ứng dụng)

Phần này thay thế kỳ vọng cũ của các ca dưới đây. Cột "Hành vi chốt" ghi hành vi thực tế của app (trong ngoặc là spec cũ).

| Test Case | Endpoint / Chức năng | Hành vi chốt |
|---|---|---|
| IT_B11_080, IT_B11_081 | Nhập giá suất ăn | 409 `MEAL_NOT_CLOSED_YET` |
| IT_B11_121 | Tạo đơn xin | `requestType` dạng HOA được nhận |
| IT_B11_083 | Giá suất ăn 1e17 | 409 `MEAL_NOT_CLOSED_YET` (chưa tới bước kiểm tràn số) |
| IT_B11_094 | Đóng phân công; sửa quá hạn; suất ăn tổ khác | 404 / 403 / 400 thay vì 409 / 403 |
| IT_B11_079, IT_B11_092, IT_B11_095, IT_B11_100, IT_B11_126 | Chấm bù, suất ăn, đơn xin | Mã riêng; 126 trả `COMMON_CONSTRAINT_VIOLATION` |

- `IT_B11_038`: không đổi spec — app trả `COMMON_DUPLICATE` sau khi sửa DF_IT_043, giữ assert gốc.
