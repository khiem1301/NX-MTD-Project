 grouping |undefined|undefined|undefined|undefined|undefined|undefined|undefined

Source of truth for every `.drawio` iteration. Notation: Crow's Foot.

- **Schema source:** `erd_workspace/db_schema.csv` (85 tables). `SystemSetting` is added from `docs/NX-MTD_Database.dbml` (86th table, no FK, absent from the CSV).
- **Role / meaning source:** DBML column notes, `docs/NX-MTD_Business_Rules.md`, `docs/tong-quan/`.
- **Totals:** 86 tables − 2 merged (`Account`, `Role`) − 2 junctions = **82 entities**, 9 modules, 179 one-to-many lines (27 to `User`) + 2 many-to-many lines.
- **Roles:** ADMIN, MANAGER, ACCOUNTANT, WAREHOUSE_KEEPER, TEAM_LEADER, TEAM_DEPUTY, QAQC, ELECTRICIAN, WORKER.

## 0. Drawing conventions

1. One module = one `.drawio` file in `erd_workspace/output/`, named `module_<N>.drawio`.
2. Names and attributes are Title Case with spaces. Data types, `*Id` columns and audit columns (`CreatedAt`, `UpdatedAt`) are not drawn; business keys such as `GradeCode` and `SettingKey` are. **Core entity:** full box with the attributes listed in section 4, each prefixed `+ `. **Stub entity:** collapsed box showing only `+ ...`.
3. FK columns are not written as attributes; the relationship line carries them. `RowVer` is omitted (technical).
4. A relationship is drawn **once**, in the module that owns the child (FK holder).
5. Parent end: `1` (exactly one) if the FK is NOT NULL, `0..1` if nullable. Child end: zero-or-many, except `Payroll` → `AccountingPeriod` and `Request` → `DefectRecord`, which are `0..1` (unique FK).
6. Every line to `User` carries the label from section 3. Every other line carries a lowercase English verb-ing label, read from parent to child (recorded in section 5 as each module is generated).
7. The 8 to 14 entity limit counts core entities only; stubs are extra.

## 1. Junction tables (become direct N:N lines)

| Table | Line | Drawn in | Basis |
|---|---|---|---|
| `OperationComponent` | `Operation` N:N `ProductComponent` | Module 3 | Pure. Third column `ProductId` only supports the two composite FKs |
| `OrderLineTeam` | `OrderLine` N:N `Team` (sewing team), label `sewing` | Module 8 | 2 FKs + surrogate key + `AssignedAt` timestamp, treated as technical. **Confirm** |

Checked and kept as entities:

| Table | Why not a junction |
|---|---|
| `ProductMarkerComponent` | Only one real FK (`ProductComponent`); `MarkerNo` is part of its key and has no parent table |
| `ProductMarkerFabric` | Three parents (`Product`, `ProductColor`, `Material`) plus `MarkerNo` |
| `AnnouncementTarget` | Targets either a `Team` or a role |
| `TeamMealConfirmation`, `KpiTargetLine`, `WorkOrderLine`, other `*Line` tables | Carry quantities or business state |

## 2. Modules

| # | Module | Core | Stubs |
|---|---|---|---|
| 1 | Identity, Organization, Grading & System | 10 | 0 |
| 2 | Attendance & Meals | 8 | 3 |
| 3 | Product Engineering | 9 | 1 |
| 4 | Sales Order & Delivery | 9 | 5 |
| 5 | Purchasing, Receiving & Requests | 8 | 11 |
| 6 | Warehouse & Inventory | 9 | 7 |
| 7 | Cutting & Markers | 11 | 10 |
| 8 | Sewing, KPI & Quality Control | 10 | 7 |
| 9 | Finance & Payroll | 8 | 4 |

### Module 1: Identity, Organization, Grading & System

- **Core (10):** `User`, `Team`, `GradeLevelCode`, `GradeLevel`, `GradeEvaluation`, `Announcement`, `AnnouncementTarget`, `Notification`, `AuditLog`, `SystemSetting`
- **Stubs (0):** none

### Module 2: Attendance & Meals

- **Core (8):** `AttendanceSyncSession`, `AttendanceLog`, `RjEmployeeSnapshot`, `AttendanceAdjustment`, `DailyTimesheet`, `DailyMeal`, `TeamMealConfirmation`, `MealRegistration`
- **Stubs (3):** `Team` (M1), `User` (M1), `Request` (M5)

### Module 3: Product Engineering

- **Core (9):** `Product`, `ProductColor`, `ProductVariant`, `ProductImage`, `ProductComponent`, `ProductComponentMaterial`, `OperationGroup`, `Operation`, `PieceRate`
- **Stubs (1):** `Material` (M6)

### Module 4: Sales Order & Delivery

- **Core (9):** `Customer`, `CustomerOrder`, `OrderLine`, `OrderMaterial`, `DeliveryScheduleDate`, `DispatchNote`, `DispatchNoteLine`, `Vehicle`, `VehicleTrip`
- **Stubs (5):** `User` (M1), `ProductVariant` (M3), `PurchaseOrder` (M5), `Request` (M5), `Material` (M6)

### Module 5: Purchasing, Receiving & Requests

- **Core (8):** `Supplier`, `PurchaseOrder`, `PurchaseOrderLine`, `MaterialReceipt`, `MaterialReceiptLine`, `Request`, `RequestLine`, `Attachment`
- **Stubs (11):** `Team` (M1), `User` (M1), `ProductComponentMaterial` (M3), `CustomerOrder` (M4), `OrderLine` (M4), `OrderMaterial` (M4), `Material` (M6), `MaterialIssue` (M6), `WorkOrder` (M7), `DefectRecord` (M8), `KpiTarget` (M8)

### Module 6: Warehouse & Inventory

- **Core (9):** `Material`, `StockBalance`, `StockTransaction`, `Stocktake`, `StocktakeLine`, `MaterialIssue`, `MaterialIssueLine`, `MaterialReturn`, `MaterialReturnLine`
- **Stubs (7):** `Team` (M1), `User` (M1), `ProductComponentMaterial` (M3), `CustomerOrder` (M4), `OrderLine` (M4), `Request` (M5), `WorkOrder` (M7)

### Module 7: Cutting & Markers

- **Core (11):** `WorkOrder`, `WorkOrderLine`, `CuttingLay`, `CuttingLayLine`, `CuttingLayFabric`, `CutHandover`, `CutHandoverLine`, `ProductMarker`, `ProductMarkerRatio`, `ProductMarkerComponent`, `ProductMarkerFabric`
- **Stubs (10):** `Team` (M1), `User` (M1), `Product` (M3), `ProductColor` (M3), `ProductComponent` (M3), `ProductComponentMaterial` (M3), `CustomerOrder` (M4), `OrderLine` (M4), `Request` (M5), `Material` (M6)

### Module 8: Sewing, KPI & Quality Control

- **Core (10):** `KpiTarget`, `KpiTargetLine`, `KpiDailyTarget`, `OperationAssignment`, `WorkAllocation`, `OutputRecord`, `DefectRecord`, `QcBatch`, `FgHandover`, `FgHandoverLine`
- **Stubs (7):** `Team` (M1), `User` (M1), `Operation` (M3), `PieceRate` (M3), `Product` (M3), `CustomerOrder` (M4), `OrderLine` (M4)

### Module 9: Finance & Payroll

- **Core (8):** `AccountingPeriod`, `MonthlyCost`, `BreakEvenResult`, `Payroll`, `Payslip`, `PayslipItem`, `OrderPayment`, `PurchasePayment`
- **Stubs (4):** `User` (M1), `Product` (M3), `CustomerOrder` (M4), `PurchaseOrder` (M5)

## 3. Unified `User` and `Role` dictionary

### 3.1 Merge rules

- `Employee` + `Account` (1:1) = the single entity **`User`**.
- `Role` is not an entity. It is the attribute `+ Role` on `User`. `RoleName` is its value; `IsProduction` is derived from the role and not shown.
- `AnnouncementTarget.RoleId` becomes the attribute `+ TargetRole` (no line).
- `Account.Status` / `Account.CreatedAt` are renamed `AccountStatus` / `AccountCreatedAt`; `SecurityStamp` is omitted (technical).
- "Any Role" = not restricted to one of the 9 roles. "Admin has all Manager functions" (BR-ROLE-03): labels name the primary role only.

### 3.2 All FKs pointing to `User` (27)

| Child.Column | Module | Optionality | Label | Status | Note |
|---|---|---|---|---|---|
| `Announcement.SenderId` | 1 | 1 | `sending (Manager / Admin)` | OK |  |
| `AuditLog.ChangedBy` | 1 | 0..1 | `changing (Any Role)` | ⚠️ Ambiguous | Any actor; empty when the system acted |
| `GradeEvaluation.ProposedBy` | 1 | 1 | `proposing (Team Leader / Team Deputy)` | ⚠️ Ambiguous | Grade screen is also open to Admin and Manager |
| `GradeEvaluation.WorkerId` | 1 | 1 | `being evaluated (Worker)` | OK |  |
| `Notification.RecipientId` | 1 | 1 | `being notified (Any Role)` | OK |  |
| `AttendanceAdjustment.EmployeeId` | 2 | 1 | `being adjusted (Any Role)` | OK | Subject of the adjustment, not the person who made it |
| `AttendanceLog.EmployeeId` | 2 | 0..1 | `punching (Any Role)` | OK | Optional: attendance code may be unmapped |
| `DailyTimesheet.EmployeeId` | 2 | 1 | `working (Any Role)` | OK |  |
| `MealRegistration.EmployeeId` | 2 | 1 | `registering (Any Role)` | OK | Person the meal is for |
| `MealRegistration.UpdatedByEmployeeId` | 2 | 0..1 | `updating (Team Leader / Self)` | ⚠️ Ambiguous | Team leader or the employee can untick; deputy presumably too |
| `DispatchNote.DispatchedBy` | 4 | 0..1 | `dispatching (Warehouse Keeper)` | OK |  |
| `VehicleTrip.DriverEmployeeId` | 4 | 0..1 | `driving (Any Role)` | ⚠️ Ambiguous | There is no driver role; empty when an outside driver is named |
| `MaterialReceipt.ConfirmedBy` | 5 | 0..1 | `confirming (Manager)` | OK | BR-PUR-04: Warehouse Keeper drafts, Manager confirms |
| `Request.CreatedBy` | 5 | 0..1 | `submitting (Any Role)` | ⚠️ Ambiguous | Role depends on request type; empty for system-generated requests |
| `MaterialIssue.IssuedBy` | 6 | 1 | `issuing (Warehouse Keeper)` | OK |  |
| `MaterialIssue.ReceivedBy` | 6 | 0..1 | `receiving (Team Leader / Team Deputy)` | OK | Deputy has leader rights within own team |
| `MaterialReturn.ConfirmedBy` | 6 | 0..1 | `confirming (Warehouse Keeper)` | OK |  |
| `CutHandover.ConfirmedBy` | 7 | 0..1 | `confirming (Warehouse Keeper)` | OK | BR-CUT-06 |
| `DefectRecord.RecordedBy` | 8 | 1 | `recording (Team Leader / Team Deputy)` | ⚠️ Ambiguous | Manager and Admin also have defect functions (BR-ROLE-03) |
| `DefectRecord.ResponsibleWorkerId` | 8 | 1 | `causing (Worker)` | OK |  |
| `FgHandover.ConfirmedBy` | 8 | 0..1 | `confirming (Warehouse Keeper)` | OK |  |
| `FgHandover.InspectorId` | 8 | 1 | `handing over (QAQC)` | OK |  |
| `OperationAssignment.WorkerId` | 8 | 1 | `being assigned (Worker)` | OK |  |
| `OutputRecord.WorkerId` | 8 | 1 | `producing (Worker)` | OK | Not the person who typed the record in |
| `QcBatch.InspectorId` | 8 | 1 | `inspecting (QAQC)` | OK |  |
| `WorkAllocation.WorkerId` | 8 | 1 | `receiving (Worker)` | ⚠️ Ambiguous | Same column also covers retrieval (MovementType) |
| `Payslip.EmployeeId` | 9 | 1 | `being paid (Any Role)` | OK |  |

`Account.EmployeeId` (the 28th FK to `Employee`) disappears in the merge.

### 3.3 Actors with no FK (no line is drawn)

- Approval or decision timestamps with no "by" column: `PieceRate`, `Payroll`, `GradeEvaluation` (`ConsideredAt`), `Request` (`DecidedAt`), `Stocktake` (`ApprovedAt`), `PurchaseOrder`, payments.
- Creator not stored: for example `CustomerOrder`, `PurchaseOrder`, `WorkOrder`, `DispatchNote`, and the Warehouse Keeper who submits a `MaterialReceipt`.
- `Request.HandlerRoleCode` points to a role by code: kept as an attribute of `Request`.

## 4. Core entity attributes

### Module 1

- **User:** EmployeeId, EmployeeCode, FullName, Gender, DateOfBirth, Phone, AvatarUrl, Role, PayType, AttendanceCode, StartDate, ResignDate, Status, CreatedAt, UpdatedAt, Username, PasswordHash, IsTemporaryPassword, AccountStatus, LockedAt, LockReason, AccountCreatedAt
- **Team:** TeamId, TeamCode, TeamType, Status, CreatedAt
- **GradeLevelCode:** GradeCode, Status, CreatedAt
- **GradeLevel:** GradeLevelId, MonthlyAmount, EffectiveDate, CreatedAt
- **GradeEvaluation:** GradeEvaluationId, Reason, RecentDefectCount, EvaluationDate, Status, EffectiveDate, ConsideredAt, DecisionNote, CreatedAt
- **Announcement:** AnnouncementId, Content, Priority, TargetScope, SentAt
- **AnnouncementTarget:** AnnouncementTargetId, TargetRole
- **Notification:** NotificationId, SourceType, RefTable, RefId, Title, Message, LinkUrl, ReadAt, IsRead, PushStatus, CreatedAt
- **AuditLog:** AuditLogId, TableName, RecordId, Action, OldValues, NewValues, Reason, Summary, ChangedAt
- **SystemSetting:** SettingKey, SettingValue, Description, UpdatedAt

### Module 2

- **AttendanceSyncSession:** SyncSessionId, Source, StartedAt, FinishedAt, LastSourceRecordId, RecordsReceived, RecordsInserted, Status, ErrorMessage, FileName
- **AttendanceLog:** AttendanceLogId, AttendanceCode, PunchTime, WorkDate, SourceRecordId
- **RjEmployeeSnapshot:** AttendanceCode, FullName, RjEmployeeCode, SyncedAt
- **AttendanceAdjustment:** AttendanceAdjustmentId, WorkDate, AdjustmentType, Reason, CheckIn, CheckOut, RecordedAt
- **DailyTimesheet:** DailyTimesheetId, WorkDate, CheckIn, CheckOut, WorkedHours, WorkdayValue, OvertimeHours, IsMissingPunch, HasExtraPunch, IsSunday, Source, Note, UpdatedAt
- **DailyMeal:** DailyMealId, MealDate, Status, OfficeCount, GuestCount, GuestNote, MealPrice, AttendanceIncomplete, AutoClosedAt, ClosedAt, KitchenNotifiedAt
- **TeamMealConfirmation:** TeamMealConfirmationId, MealCount, AttendanceCount, Source, ConfirmedAt, RemindedAt
- **MealRegistration:** MealRegistrationId, WillEat, UpdatedAt

### Module 3

- **Product:** ProductId, ProductCode, SampleImageUrl, Description, Status, CreatedAt
- **ProductColor:** ProductColorId, Color, CreatedAt
- **ProductVariant:** ProductVariantId, SizeCode, Status
- **ProductImage:** ProductImageId, ImageKey, SortOrder, CreatedAt
- **ProductComponent:** ProductComponentId, ComponentName, ComponentType, PiecesPerGarment, Status
- **ProductComponentMaterial:** ProductComponentMaterialId, SpecNote, Status
- **OperationGroup:** OperationGroupId, GroupName
- **Operation:** OperationId, OperationCode, OperationName, StationSequence, SkillLevel, StandardTimeSec, TeamType, IsFinalStep, Status
- **PieceRate:** PieceRateId, Rate, EffectiveDate, Status, SubmittedAt, ApprovedAt, DecisionNote

### Module 4

- **Customer:** CustomerId, CustomerName, Phone, Email, DefaultAddress, Status, DiscontinueReason
- **CustomerOrder:** OrderId, OrderCode, ReceivedDate, DueDate, MaterialStatus, Status, DelayRiskSince, IsDelayRisk, StopReason, Note, CreatedAt, UpdatedAt, CustomerDeliveryCount, CustomerDeliveryDate, CustomerDeliveryDateTo, FinalAmount, FinalAmountReason, DeliveryAddress, FinalAmountSetAt, MaterialBudgetPercent, LaborBudgetPercent
- **OrderLine:** OrderLineId, OrderedQty, CmtUnitPrice
- **OrderMaterial:** OrderMaterialId, RequiredQty, CustomerQty, PurchaseQty, Source, Note
- **DeliveryScheduleDate:** DeliveryScheduleDateId, SeqNo, DeliveryDate
- **DispatchNote:** DispatchNoteId, DispatchCode, DeliveryDate, DeliveryAddress, Note, Status, CreatedAt, RejectReason, DispatchedAt, CustomerReceivedDate, DeliveryMethod
- **DispatchNoteLine:** DispatchNoteLineId, IssueQty
- **Vehicle:** VehicleId, PlateNumber, VehicleType, FuelNormPer100Km, Status
- **VehicleTrip:** VehicleTripId, TripDate, DriverName, Purpose, OdometerStart, OdometerEnd, FuelLiters, FuelCost, Status, KmGapWarning, FuelOverNormWarning, RecordedAt

### Module 5

- **Supplier:** SupplierId, SupplierName, Phone, Email, Address, MaterialTypes, Note, Status, DiscontinueReason, CreatedAt
- **PurchaseOrder:** PurchaseOrderId, PoCode, OrderDate, ExpectedDeliveryCount, GoodsStatus, PaymentStatus, RejectReason, PaymentReturnReason, PaymentDate, PaidAmount, PaymentMethod, PaymentNote, Note, CreatedAt, ExpectedDeliveryDate, ExpectedDeliveryDateTo, ActualAmount, ActualAmountSetAt
- **PurchaseOrderLine:** PurchaseOrderLineId, OrderedQty, NotReplenishedQty, UnitPrice, Amount
- **MaterialReceipt:** MaterialReceiptId, ReceiptCode, Source, ReceiptDate, Status, ReturnReason, Note, SubmittedAt, ConfirmedAt
- **MaterialReceiptLine:** MaterialReceiptLineId, AcceptedQty
- **Request:** RequestId, RequestCode, RequestTypeCode, Status, TargetDate, Title, Content, DecidedAt, DecisionNote, ResultNote, CompletedAt, ShortageResolution, CreatedAt, UpdatedAt, ExpectedDeliveryCount, TargetDateTo, HandlerRoleCode
- **RequestLine:** RequestLineId, ItemDescription, Quantity, ReplenishQty
- **Attachment:** AttachmentId, OwnerType, OwnerId, Purpose, FileUrl, FileName, ContentType, IsCurrent, RemovedAt, UploadedAt

### Module 6

- **Material:** MaterialId, MaterialName, Color, Unit, Status, CreatedAt, WidthM, MaterialType, MaterialCode
- **StockBalance:** StockBalanceId, WarehouseType, OnHandQty, UpdatedAt
- **StockTransaction:** StockTransactionId, SourceDocType, SourceDocId, SourceLineId, QtyChange, BalanceAfter, TransactionDate, CreatedAt
- **Stocktake:** StocktakeId, StocktakeCode, WarehouseType, Scope, StocktakeDate, Status, ReturnReason, CreatedAt, ApprovedAt
- **StocktakeLine:** StocktakeLineId, BookQty, CountedQty, DifferenceQty, Note
- **MaterialIssue:** MaterialIssueId, IssueCode, WarehouseType, IssueDate, Status, ReceivedAt, RejectReason, CreatedAt
- **MaterialIssueLine:** MaterialIssueLineId, IssuedQty, ConfirmedQty, DiscrepancyReason
- **MaterialReturn:** MaterialReturnId, ReturnCode, Note, Status, ConfirmedAt, RejectReason, CreatedAt, WarehouseType
- **MaterialReturnLine:** MaterialReturnLineId, ReturnedQty, ConfirmedQty, DiscrepancyReason

### Module 7

- **WorkOrder:** WorkOrderId, WorkOrderCode, DueDate, Status, Note, CreatedAt, CompletedAt, FabricTolerancePercent
- **WorkOrderLine:** WorkOrderLineId, PlannedQty
- **CuttingLay:** CuttingLayId, WorkDate, ShiftCode, LaySequence, Note, Status, CreatedAt
- **CuttingLayLine:** CuttingLayLineId, ActualQty
- **CuttingLayFabric:** CuttingLayFabricId, UsedM
- **CutHandover:** CutHandoverId, HandoverCode, HandedAt, Status, ConfirmedAt, RejectReason
- **CutHandoverLine:** CutHandoverLineId, HandedQty, ConfirmedQty, DiscrepancyReason
- **ProductMarker:** ProductMarkerId, MarkerNo, MarkerCode, LengthM, Status, WidthM
- **ProductMarkerRatio:** SizeCode, PiecesPerPly
- **ProductMarkerComponent:** MarkerNo
- **ProductMarkerFabric:** ProductMarkerFabricId, MarkerNo

### Module 8

- **KpiTarget:** KpiTargetId, StartDate, EndDate, TargetFinishedQty, WorkingDays, Status, Result, CreatedAt
- **KpiTargetLine:** KpiTargetLineId, TargetQty
- **KpiDailyTarget:** KpiDailyTargetId, WorkDate, TargetQty
- **OperationAssignment:** OperationAssignmentId, ValidFrom, ValidTo, AssignedAt
- **WorkAllocation:** WorkAllocationId, MovementType, Quantity, ConfirmedQty, DiscrepancyReason, RetrievalReason, ConfirmMode, OnBehalfReason, Status, RejectReason, CreatedAt, ConfirmedAt, WorkDate, RetrievalNote
- **OutputRecord:** OutputRecordId, WorkDate, ShiftCode, Quantity, IsOutsideAssignment, NoAttendanceWarning, EditDeadline, Status, EnteredAt, UpdatedAt
- **DefectRecord:** DefectRecordId, DefectCode, WorkDate, ShiftCode, DefectType, Quantity, DefectReasonCode, ReasonNote, WorkerNotifiedAt, WorkerObjection, ObjectedAt, EditDeadline, Status, RecordedAt, UpdatedAt
- **QcBatch:** QcBatchId, WorkDate, ShiftCode, BatchTime, FinishedQty, EditDeadline, CreatedAt, UpdatedAt
- **FgHandover:** FgHandoverId, HandoverCode, HandedAt, Status, ConfirmedAt, RejectReason
- **FgHandoverLine:** FgHandoverLineId, HandedQty, ConfirmedQty, DiscrepancyReason

### Module 9

- **AccountingPeriod:** PeriodId, PeriodMonth, StartDate, EndDate, Status, LockedAt
- **MonthlyCost:** MonthlyCostId, CostCategoryCode, CostType, Amount, Quantity, Note, ImportedAt
- **BreakEvenResult:** BreakEvenResultId, AllocationBasis, FinishedQty, CmtUnitPrice, Revenue, VariableCost, AllocatedFixedCost, BreakEvenQty, PercentReached, SurplusValue, IsAtRisk, CalculatedAt
- **Payroll:** PayrollId, Status, SubmittedAt, ApprovedAt, RejectReason
- **Payslip:** PayslipId, WorkDays, TotalAdditions, TotalDeductions, Insurance, NetPay
- **PayslipItem:** PayslipItemId, ItemGroup, ItemName, Amount, SortOrder
- **OrderPayment:** OrderPaymentId, PaymentDate, Amount, PaymentMethod, PaymentNote, CreatedAt, UpdatedAt, EditReason
- **PurchasePayment:** PurchasePaymentId, PaymentDate, Amount, PaymentMethod, PaymentNote, CreatedAt, UpdatedAt, EditReason

## 5. Relationships by module

Format: `Child.Column` → `Parent` (parent cardinality). `User` lines show the section 3 label.

### Module 1

| Child.Column | Parent | Card. | Label |
|---|---|---|---|
| `User.TeamId` | `Team` | 0..1 | grouping |
| `User.CurrentGradeCode` | `GradeLevelCode` | 0..1 | grading |
| `GradeLevel.GradeCode` | `GradeLevelCode` | 1 | pricing |
| `GradeEvaluation.WorkerId` | `User` | 1 | being evaluated (Worker) |
| `GradeEvaluation.ProposedBy` | `User` | 1 | proposing (Team Leader / Team Deputy) |
| `GradeEvaluation.TeamId` | `Team` | 0..1 | hosting |
| `GradeEvaluation.CurrentGradeCode` | `GradeLevelCode` | 0..1 | describing current grade |
| `GradeEvaluation.ProposedGradeCode` | `GradeLevelCode` | 1 | describing proposed grade |
| `Announcement.SenderId` | `User` | 1 | sending (Manager / Admin) |
| `AnnouncementTarget.AnnouncementId` | `Announcement` | 1 | addressing |
| `AnnouncementTarget.TeamId` | `Team` | 0..1 | receiving |
| `Notification.RecipientId` | `User` | 1 | being notified (Any Role) |
| `AuditLog.ChangedBy` | `User` | 0..1 | changing (Any Role) |

### Module 2

| Child.Column | Parent | Card. | Label |
|---|---|---|---|
| `AttendanceLog.EmployeeId` | `User` | 0..1 | punching (Any Role) |
| `AttendanceLog.SyncSessionId` | `AttendanceSyncSession` | 1 | importing |
| `AttendanceAdjustment.EmployeeId` | `User` | 1 | being adjusted (Any Role) |
| `AttendanceAdjustment.RequestId` | `Request` | 0..1 | justifying |
| `DailyTimesheet.EmployeeId` | `User` | 1 | working (Any Role) |
| `DailyTimesheet.AttendanceAdjustmentId` | `AttendanceAdjustment` | 0..1 | correcting |
| `TeamMealConfirmation.DailyMealId` | `DailyMeal` | 1 | collecting |
| `TeamMealConfirmation.TeamId` | `Team` | 1 | confirming |
| `MealRegistration.DailyMealId` | `DailyMeal` | 1 | containing |
| `MealRegistration.EmployeeId` | `User` | 1 | registering (Any Role) |
| `MealRegistration.TeamId` | `Team` | 0..1 | grouping |
| `MealRegistration.UpdatedByEmployeeId` | `User` | 0..1 | updating (Team Leader / Self) |

### Module 3

| Child.Column | Parent | Card. | Label |
|---|---|---|---|
| `ProductColor.ProductId` | `Product` | 1 | offering |
| `ProductVariant.ProductId` | `Product` | 1 | providing |
| `ProductVariant.ProductColorId` | `ProductColor` | 1 | sizing |
| `ProductImage.ProductId` | `Product` | 1 | showing |
| `ProductComponent.ProductId` | `Product` | 1 | comprising |
| `ProductComponentMaterial.ProductComponentId` | `ProductComponent` | 1 | using |
| `ProductComponentMaterial.MaterialId` | `Material` | 1 | supplying |
| `ProductComponentMaterial.ProductColorId` | `ProductColor` | 1 | determining |
| `OperationGroup.ProductId` | `Product` | 1 | organizing |
| `Operation.ProductId` | `Product` | 1 | requiring |
| `Operation.OperationGroupId` | `OperationGroup` | 0..1 | grouping |
| `PieceRate.OperationId` | `Operation` | 1 | pricing |
| `OperationComponent` | `Operation` N:N `ProductComponent` | N:N | processing |

### Module 4

| Child.Column | Parent | Card. | Label |
|---|---|---|---|
| `CustomerOrder.CustomerId` | `Customer` | 1 | placing |
| `OrderLine.OrderId` | `CustomerOrder` | 1 | containing |
| `OrderLine.ProductVariantId` | `ProductVariant` | 1 | specifying |
| `OrderMaterial.OrderId` | `CustomerOrder` | 1 | requiring |
| `OrderMaterial.MaterialId` | `Material` | 1 | supplying |
| `DeliveryScheduleDate.PurchaseOrderId` | `PurchaseOrder` | 0..1 | scheduling |
| `DeliveryScheduleDate.OrderId` | `CustomerOrder` | 0..1 | planning |
| `DeliveryScheduleDate.RequestId` | `Request` | 0..1 | rescheduling |
| `DispatchNote.OrderId` | `CustomerOrder` | 1 | shipping |
| `DispatchNote.DispatchedBy` | `User` | 0..1 | dispatching (Warehouse Keeper) |
| `DispatchNoteLine.DispatchNoteId` | `DispatchNote` | 1 | listing |
| `DispatchNoteLine.OrderLineId` | `OrderLine` | 1 | allocating |
| `VehicleTrip.VehicleId` | `Vehicle` | 1 | making |
| `VehicleTrip.DriverEmployeeId` | `User` | 0..1 | driving (Any Role) |
| `VehicleTrip.DispatchNoteId` | `DispatchNote` | 0..1 | initiating |

### Module 5

| Child.Column | Parent | Card. | Label |
|---|---|---|---|
| `PurchaseOrder.OrderId` | `CustomerOrder` | 0..1 | triggering |
| `PurchaseOrder.SupplierId` | `Supplier` | 0..1 | supplying |
| `PurchaseOrder.SourceRequestId` | `Request` | 0..1 | originating |
| `PurchaseOrderLine.PurchaseOrderId` | `PurchaseOrder` | 1 | containing |
| `PurchaseOrderLine.OrderMaterialId` | `OrderMaterial` | 0..1 | sourcing |
| `PurchaseOrderLine.MaterialId` | `Material` | 0..1 | specifying |
| `MaterialReceipt.ShortageRequestId` | `Request` | 0..1 | replenishing shortage |
| `MaterialReceipt.OrderId` | `CustomerOrder` | 0..1 | receiving |
| `MaterialReceipt.PurchaseOrderId` | `PurchaseOrder` | 0..1 | delivering |
| `MaterialReceipt.ConfirmedBy` | `User` | 0..1 | confirming (Manager) |
| `MaterialReceiptLine.MaterialReceiptId` | `MaterialReceipt` | 1 | listing |
| `MaterialReceiptLine.OrderMaterialId` | `OrderMaterial` | 0..1 | fulfilling |
| `MaterialReceiptLine.PurchaseOrderLineId` | `PurchaseOrderLine` | 0..1 | settling |
| `MaterialReceiptLine.OriginalReceiptLineId` | `MaterialReceiptLine` | 0..1 | replenishing |
| `MaterialReceiptLine.MaterialId` | `Material` | 0..1 | identifying |
| `Request.OrderId` | `CustomerOrder` | 0..1 | prompting |
| `Request.WorkOrderId` | `WorkOrder` | 0..1 | raising |
| `Request.KpiTargetId` | `KpiTarget` | 0..1 | motivating |
| `Request.MaterialIssueId` | `MaterialIssue` | 0..1 | concerning |
| `Request.MaterialReceiptId` | `MaterialReceipt` | 0..1 | reporting shortage |
| `Request.DefectRecordId` | `DefectRecord` | 0..1 | causing |
| `Request.CreatedBy` | `User` | 0..1 | submitting (Any Role) |
| `Request.CreatedByTeamId` | `Team` | 0..1 | creating |
| `Request.HandlerTeamId` | `Team` | 0..1 | handling |
| `RequestLine.RequestId` | `Request` | 1 | itemizing |
| `RequestLine.MaterialId` | `Material` | 0..1 | describing |
| `RequestLine.OrderLineId` | `OrderLine` | 0..1 | targeting |
| `RequestLine.ProductComponentMaterialId` | `ProductComponentMaterial` | 0..1 | detailing |
| `RequestLine.MaterialReceiptLineId` | `MaterialReceiptLine` | 0..1 | evidencing |
| `RequestLine.PurchaseOrderLineId` | `PurchaseOrderLine` | 0..1 | referencing |
| `RequestLine.OrderMaterialId` | `OrderMaterial` | 0..1 | adjusting |

### Module 6

| Child.Column | Parent | Card. | Label |
|---|---|---|---|
| `StockBalance.MaterialId` | `Material` | 0..1 | stocking |
| `StockBalance.OrderLineId` | `OrderLine` | 0..1 | reserving |
| `StockBalance.ProductComponentMaterialId` | `ProductComponentMaterial` | 0..1 | classifying |
| `StockTransaction.StockBalanceId` | `StockBalance` | 1 | recording |
| `StocktakeLine.StocktakeId` | `Stocktake` | 1 | containing |
| `StocktakeLine.StockBalanceId` | `StockBalance` | 1 | undergoing |
| `MaterialIssue.RequestId` | `Request` | 0..1 | triggering |
| `MaterialIssue.OrderId` | `CustomerOrder` | 1 | consuming |
| `MaterialIssue.WorkOrderId` | `WorkOrder` | 0..1 | drawing |
| `MaterialIssue.ReceivingTeamId` | `Team` | 1 | collecting |
| `MaterialIssue.IssuedBy` | `User` | 1 | issuing (Warehouse Keeper) |
| `MaterialIssue.ReceivedBy` | `User` | 0..1 | receiving (Team Leader / Team Deputy) |
| `MaterialIssueLine.MaterialIssueId` | `MaterialIssue` | 1 | listing |
| `MaterialIssueLine.MaterialId` | `Material` | 0..1 | supplying |
| `MaterialIssueLine.OrderLineId` | `OrderLine` | 0..1 | requiring |
| `MaterialIssueLine.ProductComponentMaterialId` | `ProductComponentMaterial` | 0..1 | specifying |
| `MaterialReturn.MaterialIssueId` | `MaterialIssue` | 0..1 | originating |
| `MaterialReturn.ConfirmedBy` | `User` | 0..1 | confirming (Warehouse Keeper) |
| `MaterialReturn.ReturningTeamId` | `Team` | 1 | returning |
| `MaterialReturn.OrderId` | `CustomerOrder` | 0..1 | reclaiming |
| `MaterialReturn.WorkOrderId` | `WorkOrder` | 0..1 | releasing |
| `MaterialReturnLine.MaterialReturnId` | `MaterialReturn` | 1 | itemizing |
| `MaterialReturnLine.MaterialIssueLineId` | `MaterialIssueLine` | 0..1 | tracing |
| `MaterialReturnLine.MaterialId` | `Material` | 0..1 | identifying |
| `MaterialReturnLine.OrderLineId` | `OrderLine` | 0..1 | allocating |

### Module 7

| Child.Column | Parent | Card. | Label |
|---|---|---|---|
| `WorkOrder.OrderId` | `CustomerOrder` | 1 | ordering |
| `WorkOrder.ProductId` | `Product` | 1 | undergoing |
| `WorkOrder.CuttingTeamId` | `Team` | 1 | executing |
| `WorkOrder.SourceRequestId` | `Request` | 0..1 | originating |
| `WorkOrderLine.WorkOrderId` | `WorkOrder` | 1 | planning |
| `WorkOrderLine.OrderLineId` | `OrderLine` | 1 | scheduling |
| `WorkOrderLine.ProductComponentMaterialId` | `ProductComponentMaterial` | 0..1 | specifying |
| `CuttingLay.WorkOrderId` | `WorkOrder` | 1 | producing |
| `CuttingLay.CuttingTeamId` | `Team` | 1 | performing |
| `CuttingLayLine.CuttingLayId` | `CuttingLay` | 1 | yielding |
| `CuttingLayLine.OrderLineId` | `OrderLine` | 1 | receiving |
| `CuttingLayLine.ProductComponentMaterialId` | `ProductComponentMaterial` | 0..1 | identifying |
| `CuttingLayFabric.CuttingLayId` | `CuttingLay` | 1 | consuming |
| `CuttingLayFabric.MaterialId` | `Material` | 1 | supplying |
| `CutHandover.WorkOrderId` | `WorkOrder` | 1 | transferring |
| `CutHandover.ConfirmedBy` | `User` | 0..1 | confirming (Warehouse Keeper) |
| `CutHandoverLine.CutHandoverId` | `CutHandover` | 1 | listing |
| `CutHandoverLine.OrderLineId` | `OrderLine` | 1 | tracking |
| `CutHandoverLine.ProductComponentMaterialId` | `ProductComponentMaterial` | 0..1 | describing |
| `ProductMarker.OrderId` | `CustomerOrder` | 1 | using |
| `ProductMarker.ProductId` | `Product` | 1 | having |
| `ProductMarkerRatio.ProductMarkerId` | `ProductMarker` | 1 | proportioning |
| `ProductMarkerComponent.ProductComponentId` | `ProductComponent` | 1 | occupying |
| `ProductMarkerFabric.ProductId` | `Product` | 1 | configuring |
| `ProductMarkerFabric.MaterialId` | `Material` | 1 | covering |
| `ProductMarkerFabric.ProductColorId` | `ProductColor` | 1 | determining |

### Module 8

| Child.Column | Parent | Card. | Label |
|---|---|---|---|
| `KpiTarget.OrderId` | `CustomerOrder` | 1 | targeting |
| `KpiTarget.ProductId` | `Product` | 1 | measuring |
| `KpiTarget.SewingTeamId` | `Team` | 1 | pursuing |
| `KpiTargetLine.KpiTargetId` | `KpiTarget` | 1 | breaking down |
| `KpiTargetLine.OrderLineId` | `OrderLine` | 1 | quantifying |
| `KpiDailyTarget.KpiTargetId` | `KpiTarget` | 1 | scheduling |
| `OperationAssignment.SewingTeamId` | `Team` | 1 | organizing |
| `OperationAssignment.OrderId` | `CustomerOrder` | 1 | staffing |
| `OperationAssignment.OperationId` | `Operation` | 1 | requiring |
| `OperationAssignment.WorkerId` | `User` | 1 | being assigned (Worker) |
| `WorkAllocation.SewingTeamId` | `Team` | 1 | distributing |
| `WorkAllocation.WorkerId` | `User` | 1 | receiving (Worker) |
| `WorkAllocation.OrderLineId` | `OrderLine` | 1 | supplying |
| `WorkAllocation.OperationId` | `Operation` | 1 | defining |
| `OutputRecord.SewingTeamId` | `Team` | 1 | reporting |
| `OutputRecord.WorkerId` | `User` | 1 | producing (Worker) |
| `OutputRecord.OperationId` | `Operation` | 1 | yielding |
| `OutputRecord.OrderLineId` | `OrderLine` | 1 | accumulating |
| `OutputRecord.PieceRateId` | `PieceRate` | 1 | pricing |
| `DefectRecord.SewingTeamId` | `Team` | 1 | incurring |
| `DefectRecord.OrderLineId` | `OrderLine` | 1 | suffering |
| `DefectRecord.OperationId` | `Operation` | 0..1 | exhibiting |
| `DefectRecord.ResponsibleWorkerId` | `User` | 1 | causing (Worker) |
| `DefectRecord.PieceRateId` | `PieceRate` | 0..1 | penalizing |
| `DefectRecord.RecordedBy` | `User` | 1 | recording (Team Leader / Team Deputy) |
| `QcBatch.SewingTeamId` | `Team` | 1 | submitting |
| `QcBatch.OrderLineId` | `OrderLine` | 1 | undergoing |
| `QcBatch.InspectorId` | `User` | 1 | inspecting (QAQC) |
| `QcBatch.DefectRecordId` | `DefectRecord` | 0..1 | referencing |
| `FgHandover.OrderId` | `CustomerOrder` | 1 | completing |
| `FgHandover.ProductId` | `Product` | 1 | delivering |
| `FgHandover.InspectorId` | `User` | 1 | handing over (QAQC) |
| `FgHandover.ConfirmedBy` | `User` | 0..1 | confirming (Warehouse Keeper) |
| `FgHandoverLine.FgHandoverId` | `FgHandover` | 1 | listing |
| `FgHandoverLine.OrderLineId` | `OrderLine` | 1 | fulfilling |
| `OrderLineTeam` | `OrderLine` N:N `Team` | N:N | sewing |

### Module 9

| Child.Column | Parent | Card. | Label |
|---|---|---|---|
| `MonthlyCost.PeriodId` | `AccountingPeriod` | 1 | accumulating |
| `MonthlyCost.ProductId` | `Product` | 0..1 | incurring |
| `BreakEvenResult.PeriodId` | `AccountingPeriod` | 1 | evaluating |
| `BreakEvenResult.ProductId` | `Product` | 1 | undergoing |
| `Payroll.PeriodId` | `AccountingPeriod` | 1 | closing |
| `Payslip.PayrollId` | `Payroll` | 1 | containing |
| `Payslip.EmployeeId` | `User` | 1 | being paid (Any Role) |
| `PayslipItem.PayslipId` | `Payslip` | 1 | itemizing |
| `OrderPayment.OrderId` | `CustomerOrder` | 1 | collecting |
| `PurchasePayment.PurchaseOrderId` | `PurchaseOrder` | 1 | settling |

## 6. Soft references (no FK, not drawn)

| Columns | Logically refers to |
|---|---|
| `Attachment.OwnerType` + `OwnerId` | Request, PurchaseOrder, MaterialReceipt, MaterialReturn, DefectRecord, DispatchNote, VehicleTrip, Payroll, AccountingPeriod, attendance import |
| `StockTransaction.SourceDocType` + `SourceDocId` + `SourceLineId` | MaterialReceipt, MaterialIssue, MaterialReturn, CutHandover, FgHandover, DispatchNote, Stocktake |
| `Notification.RefTable` + `RefId` | Any record |
| `AuditLog.TableName` + `RecordId` | Any record |
| `ProductMarkerComponent` / `ProductMarkerFabric` (`ProductId`, `MarkerNo`) | `ProductMarker` |
| `User.AttendanceCode`, `AttendanceLog.AttendanceCode` | `RjEmployeeSnapshot.AttendanceCode` |

`Attachment`, `RjEmployeeSnapshot` and `SystemSetting` therefore appear with no lines.

## 7. Open points

1. `OrderLineTeam` as N:N (section 1).
2. The 7 ambiguous `User` labels (section 3.2).
3. Composite-FK duplicates in the CSV are collapsed to one line each (for example `Operation.ProductId` also appears against `OperationGroup`).
4. `QcBatch.DefectRecordId`, `CustomerOrder.MaterialBudgetPercent` and `LaborBudgetPercent` are in the CSV but not in the DBML (DBML is older).
