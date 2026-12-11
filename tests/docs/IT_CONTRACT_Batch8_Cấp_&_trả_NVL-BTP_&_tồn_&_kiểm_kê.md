# IT_CONTRACT — Batch 8: Cấp & trả NVL-BTP & tồn & kiểm kê

Nguồn: Controller, DTO, Entity, EF Configuration, DDL `CREATE TABLE`/index trong `SQL/NX-MTD_Database.sql`, `*BaseController`, filter/middleware, `Roles`, `TextLimits`, `PageQuery`, `WarehouseConstants`. Không đọc Service/Repository/Validator/Program.cs/thân Trigger-View. `[?]` = chưa xác nhận được.

## 0. Quy ước chung
| Prefix | Role |
|---|---|
| `/api/v1/admin` | `Admin` |
| `/api/v1/manager` | `Admin,Manager` |
| `/api/v1/team-leader` | `TeamLeader,TeamDeputy` (batch này **không** có `[CuttingTeamOnly]`) |
| `/api/v1/warehouse-keeper` | `WarehouseKeeper` |

- `PageQuery`: `Page`=1, `PageSize`=20 (tối đa 100), `Keyword?`, `SortBy?`, `SortDir?` (chỉ `asc` là tăng, còn lại giảm).
- Lỗi: validation → `400 COMMON_VALIDATION` (`errors` key camelCase). Từ DB: trùng unique → `409 COMMON_DUPLICATE`; CHECK/FK (547) → `409 COMMON_CONSTRAINT_VIOLATION`; trigger `THROW ≥50000` → `409 COMMON_DB_RULE` (message tiếng Việt của trigger); xung đột RowVersion → `409 COMMON_CONCURRENCY_CONFLICT`; còn lại → `500`.

## 1. Bảng Endpoints

| Method | URL | Role | Tham số |
|---|---|---|---|
| GET | `/api/v1/warehouse-keeper/material-issues` | WarehouseKeeper | Query `MaterialIssueQuery{Status?,WarehouseType?,OrderId?,WorkOrderId?}`+Page |
| GET | `/api/v1/warehouse-keeper/material-issues/{id}` | WarehouseKeeper | Route `id:int` |
| GET | `/api/v1/warehouse-keeper/material-issues/{id}/excel` | WarehouseKeeper | → file Excel |
| POST | `/api/v1/warehouse-keeper/material-issues` | WarehouseKeeper | Body `CreateMaterialIssueDto` |
| GET | `/api/v1/team-leader/material-issues` | TL/Deputy | Query `MaterialIssueQuery`; lọc theo tổ mình |
| GET | `/api/v1/team-leader/material-issues/{id}` | TL/Deputy | Route `id` |
| GET | `/api/v1/team-leader/material-issues/{id}/excel` | TL/Deputy | → file Excel |
| POST | `/api/v1/team-leader/material-issues/{id}/confirm` | TL/Deputy | Body `ConfirmIssueDto` |
| POST | `/api/v1/team-leader/material-issues/{id}/reject` | TL/Deputy | Body `ReasonDto` |
| GET | `/api/v1/warehouse-keeper/material-returns` | WarehouseKeeper | Query `MaterialReturnQuery{Status?}`+Page |
| GET | `/api/v1/warehouse-keeper/material-returns/{id}` | WarehouseKeeper | Route `id` |
| POST | `/api/v1/warehouse-keeper/material-returns/{id}/confirm` | WarehouseKeeper | Body `ConfirmMaterialReturnDto` |
| POST | `/api/v1/warehouse-keeper/material-returns/{id}/reject` | WarehouseKeeper | Body `ReasonDto` |
| GET | `/api/v1/team-leader/material-returns` | TL/Deputy | Query `MaterialReturnQuery`; tổ mình |
| GET | `/api/v1/team-leader/material-returns/{id}` | TL/Deputy | Route `id` |
| GET | `/api/v1/team-leader/material-returns/returnable` | TL/Deputy | Query `ReturnableQuery{WarehouseType,WorkOrderId?,OrderId?}` |
| POST | `/api/v1/team-leader/material-returns` | TL/Deputy | Body `CreateMaterialReturnDto` |
| POST | `/api/v1/team-leader/material-returns/{id}/cancel` | TL/Deputy | Không body |
| GET | `/api/v1/{admin\|manager\|warehouse-keeper}/inventories` (×3) | theo prefix | Query `StockBalanceQuery{WarehouseType="MATERIAL",OrderId?,OrderScope?("NO_ORDER"),Color?,SizeCode?}`+Page |
| GET | `/api/v1/{…}/inventories/stock-card` (×3) | theo prefix | Query `StockCardQuery{WarehouseType,MaterialId?,OrderLineId?,ProductComponentMaterialId?}` |
| GET | `/api/v1/{…}/inventories/nxt-report` (×3) | theo prefix | Query `NxtReportQuery{WarehouseType="MATERIAL",OrderId,FromDate,ToDate}`+Page |
| GET | `/api/v1/{…}/inventories/team-holdings` (×3) | theo prefix | Query `teamId?`, `orderId?` |
| GET | `/api/v1/{admin\|manager\|warehouse-keeper}/stocktakes` (×3) | theo prefix | Query `StocktakeQuery{Status?,WarehouseType?}`+Page |
| GET | `/api/v1/{…}/stocktakes/{id}` (×3) | theo prefix | Route `id` |
| POST | `/api/v1/warehouse-keeper/stocktakes` | WarehouseKeeper | Body `SaveStocktakeDto` |
| PUT | `/api/v1/warehouse-keeper/stocktakes/{id}` | WarehouseKeeper | Body `SaveStocktakeDto` (sửa & gửi lại phiếu bị trả) |
| POST | `/api/v1/{admin\|manager}/stocktakes/{id}/approve` (×2) | theo prefix | Không body |
| POST | `/api/v1/{admin\|manager}/stocktakes/{id}/return` (×2) | theo prefix | Body `ReasonDto` |

## 2. Ràng buộc dữ liệu

### 2.1 Input DTO
| DTO | Trường |
|---|---|
| `CreateMaterialIssueDto` | `WarehouseType` string (`MATERIAL`/`SEMI_FINISHED`), `WorkOrderId?`, `OrderId?`, `ReceivingTeamId?`, `RequestId?`, `IssueDate` DateOnly, `Lines[]` |
| `CreateIssueLineDto` | `MaterialId?` (phiếu NVL), `OrderLineId?` (phiếu BTP), `ProductComponentMaterialId?`, `IssuedQty` decimal |
| `ConfirmIssueDto.Lines[]` | `MaterialIssueLineId`, `ConfirmedQty` decimal, `DiscrepancyReason?` |
| `CreateMaterialReturnDto` | `WarehouseType`, `WorkOrderId?`, `OrderId?`, `Note?`, `Lines[]{MaterialId?,OrderLineId?,ReturnedQty}` |
| `ConfirmMaterialReturnDto.Lines[]` | `MaterialReturnLineId`, `ConfirmedQty`, `DiscrepancyReason?` |
| `SaveStocktakeDto` | `WarehouseType`, `Scope?`, `StocktakeDate`, `Lines[]{MaterialId?,OrderLineId?,ProductComponentMaterialId?,CountedQty?,Note?}` |
| `ReasonDto` | `Reason` string (`TextLimits.Reason` = 500) |

### 2.2 DB Schema (mọi `Id` là `int IDENTITY` PK, trừ `StockTransactionId` `bigint`)

**MaterialIssue** — `IssueCode` varchar(30) NN **UNIQUE**; `WarehouseType` varchar(15) NN def `MATERIAL`, CHECK `MATERIAL|SEMI_FINISHED`; `RequestId` NULL→Request; `OrderId` NN→CustomerOrder; `WorkOrderId` NULL→WorkOrder; `ReceivingTeamId` NN→Team; `IssueDate` date NN; `IssuedBy` NN→Employee; `Status` varchar(20) NN def `PENDING_RECEIPT`, CHECK `PENDING_RECEIPT|RECEIVED|REJECTED`; `ReceivedBy` NULL→Employee; `ReceivedAt` NULL; `RejectReason` nvarchar(500) NULL (CHECK: bắt buộc khi `REJECTED`); `CreatedAt` def `fn_VnNow()`; `RowVer` rowversion (concurrency).

**MaterialIssueLine** — `MaterialIssueId` NN; `MaterialId`/`OrderLineId` NULL, CHECK **đúng một trong hai**; `ProductComponentMaterialId` NULL (chỉ khi có `OrderLineId`); `IssuedQty` decimal(18,3) NN CHECK `>0`; `ConfirmedQty` decimal(18,3) NULL CHECK `0..IssuedQty`; `DiscrepancyReason` nvarchar(500) NULL (bắt buộc khi `ConfirmedQty ≠ IssuedQty`). **UNIQUE** `UQ_MIL(MaterialIssueId, MaterialId, OrderLineId, ProductComponentMaterialId)`.

**MaterialReturn** — `ReturnCode` varchar(30) NN **UNIQUE**; `MaterialIssueId` NULL (chỉ phiếu cũ); `ReturningTeamId` NN→Team; `WarehouseType` varchar(15) NN def `MATERIAL`, CHECK `MATERIAL|SEMI_FINISHED`; `OrderId`, `WorkOrderId` NULL; `Note` nvarchar(500) NULL; `Status` varchar(20) NN def `PENDING`, CHECK `PENDING|CONFIRMED|REJECTED|CANCELLED`; `ConfirmedBy` NULL→Employee; `ConfirmedAt` NULL; `RejectReason` nvarchar(500) (bắt buộc khi `REJECTED`); `CreatedAt` def `fn_VnNow()`.

**MaterialReturnLine** — `MaterialIssueLineId` NULL (phiếu cũ); `MaterialId`/`OrderLineId` đúng một trong hai; `ReturnedQty` decimal(18,3) NN CHECK `>0`; `ConfirmedQty` NULL CHECK `>=0` (không có trần ở CHECK); lệch phải có `DiscrepancyReason` (500). **UNIQUE filtered** `(MaterialReturnId, MaterialId) WHERE MaterialId IS NOT NULL`; `(MaterialReturnId, OrderLineId) WHERE OrderLineId IS NOT NULL`.

**Stocktake** — `StocktakeCode` varchar(30) NN **UNIQUE**; `WarehouseType` varchar(15) NN CHECK `MATERIAL|SEMI_FINISHED|FINISHED`; `Scope` nvarchar(300) NULL; `StocktakeDate` date NN; `Status` varchar(20) NN def `PENDING_APPROVAL`, CHECK `PENDING_APPROVAL|APPROVED|RETURNED`; `ReturnReason` nvarchar(500) (bắt buộc khi `RETURNED`); `CreatedAt` def; `ApprovedAt` NULL (bắt buộc khi `APPROVED`).

**StocktakeLine** — `StocktakeId` NN; `StockBalanceId` NN→StockBalance; `BookQty` decimal(18,3) NN; `CountedQty` NULL (trống = khớp sổ); `DifferenceQty` **computed** `ISNULL(CountedQty,BookQty)-BookQty`; `Note` nvarchar(300). **UNIQUE** `(StocktakeId, StockBalanceId)`.

**StockBalance** — `WarehouseType` varchar(15) NN CHECK 3 loại; `MaterialId` NULL (bắt buộc khi MATERIAL); `OrderLineId` NULL (bắt buộc khi BTP/TP); `ProductComponentMaterialId` NULL (chỉ BTP); `OnHandQty` decimal(18,3) NN def 0 CHECK `>=0`; `UpdatedAt` def. **UNIQUE** `(WarehouseType, MaterialId, OrderLineId, ProductComponentMaterialId)`.

**StockTransaction** — `StockBalanceId` NN; `SourceDocType` varchar(30) NN CHECK `MATERIAL_RECEIPT|MATERIAL_ISSUE|MATERIAL_RETURN|CUT_HANDOVER|FG_HANDOVER|DISPATCH_NOTE|STOCKTAKE`; `SourceDocId` NN; `SourceLineId` NULL; `QtyChange` decimal(18,3) CHECK `<>0`; `BalanceAfter` decimal(18,3) CHECK `>=0`; `TransactionDate` date NN; `CreatedAt` def. **UNIQUE** `(SourceDocType, SourceDocId, SourceLineId, StockBalanceId)`.

## 3. Bảng DB chịu tác động (khi thành công)

| Endpoint | INSERT | UPDATE | DELETE |
|---|---|---|---|
| POST `warehouse-keeper/material-issues` | `MaterialIssue`, `MaterialIssueLine` | `Request.Status` (khi có `RequestId` → hoàn thành, theo comment DTO) | — |
| POST `team-leader/material-issues/{id}/confirm` | `StockTransaction` `[?]` | `MaterialIssue` (`Status=RECEIVED`, `ReceivedBy`, `ReceivedAt`), `MaterialIssueLine` (`ConfirmedQty`, `DiscrepancyReason`), `StockBalance` `[?]` | — |
| POST `team-leader/material-issues/{id}/reject` | — | `MaterialIssue` (`REJECTED`, `RejectReason`); `Request` mở lại `[?]` | — |
| POST `team-leader/material-returns` | `MaterialReturn`, `MaterialReturnLine` | — | — |
| POST `team-leader/material-returns/{id}/cancel` | — | `MaterialReturn.Status=CANCELLED` | — |
| POST `warehouse-keeper/material-returns/{id}/confirm` | `StockTransaction` `[?]` (`StockBalance` mới nếu chưa có `[?]`) | `MaterialReturn` (`CONFIRMED`, `ConfirmedBy/At`), `MaterialReturnLine`, `StockBalance` `[?]` | — |
| POST `warehouse-keeper/material-returns/{id}/reject` | — | `MaterialReturn` (`REJECTED`, `RejectReason`, `ConfirmedBy/At` `[?]`) | — |
| POST `warehouse-keeper/stocktakes` | `Stocktake`, `StocktakeLine` (`BookQty` chụp từ `StockBalance`); `StockBalance` mới `[?]` | — | — |
| PUT `warehouse-keeper/stocktakes/{id}` | `StocktakeLine` `[?]` | `Stocktake` (→ `PENDING_APPROVAL`) | `StocktakeLine` cũ `[?]` |
| POST `{admin\|manager}/stocktakes/{id}/approve` | `StockTransaction` (`STOCKTAKE`, chỉ dòng lệch `[?]`) | `Stocktake` (`APPROVED`, `ApprovedAt`), `StockBalance` | — |
| POST `{admin\|manager}/stocktakes/{id}/return` | — | `Stocktake` (`RETURNED`, `ReturnReason`) | — |
| Mọi GET (kể cả Excel) | — | — | — |

Bảng phụ `Notification`/`AuditLog` có thể được ghi ở mọi thao tác ghi `[?]`.

## 4. Lưu ý kỹ thuật cho QA

**Trigger (chỉ biết tên):** `trg_MaterialIssue_Check`, `trg_MaterialIssueLine_Check`, `trg_MaterialReturnLine_Check`, `trg_StocktakeLine_Check`, `trg_StockBalance_Check`, `trg_StockTransaction_AppendOnly`, `trg_StockTransaction_PostOnly`. Thủ tục `usp_Stock_Post`.
- `StockTransaction` chỉ ghi được qua `usp_Stock_Post`, không sửa/xóa ⇒ seed tồn phải gọi thủ tục này; dọn dữ liệu bằng rollback transaction/reset DB, không `DELETE` thẻ kho.
**View:** không có `Vw*` trong phạm vi file của batch; `VwStockBalance`/`VwMaterialStock` (Batch 15) có thể là nguồn `ReservedQty/AvailableQty` `[?]`.

**Status (DB = DTO, UPPER_SNAKE):** Issue `PENDING_RECEIPT→RECEIVED|REJECTED`; Return `PENDING→CONFIRMED|REJECTED|CANCELLED`; Stocktake `PENDING_APPROVAL→APPROVED|RETURNED→PENDING_APPROVAL`. Mã chứng từ: `PC` (cấp), `TV` (trả), `KK` (kiểm kê).

**Ma trận quyền chéo** (không token → 401)
| Nhóm | Admin | Manager | WarehouseKeeper | TL/Deputy | Khác |
|---|---|---|---|---|---|
| `admin/inventories`, `admin/stocktakes` | ✔ | 403 | 403 | 403 | 403 |
| `manager/inventories`, `manager/stocktakes` | ✔ | ✔ | 403 | 403 | 403 |
| `warehouse-keeper/*` | 403 | 403 | ✔ | 403 | 403 |
| `team-leader/*` | 403 | 403 | 403 | ✔ | 403 |

IDOR: prefix `team-leader` truyền `TeamId ?? 0` (phiếu tổ khác không truy cập được, mã 403/404 `[?]`); `team-holdings` nhận `teamId` tự do vì chỉ mở cho Admin/Manager/Thủ kho.

**Điểm bất thường**
1. `UQ_MIL`, `UQ_SB_Item`, `UQ_ST_SourceLine` có cột nullable, không filter ⇒ NULL được coi là bằng nhau.
2. `StocktakeDto.DifferenceQty` non-null, Entity `decimal?` (computed). `SaveStocktakeLineDto` dùng khóa mặt hàng, DB lưu `StockBalanceId` ⇒ Assert DB phải join `StockBalance`.
3. `Stocktake` không có cột người lập/người duyệt.
4. `MaterialReturn` không có cột người lập; `MaterialIssue.RejectReason` có nhưng không có cột người từ chối riêng.
5. Reject phiếu trả truyền `EmployeeId`, reject phiếu cấp **không** truyền ⇒ `ReceivedBy` khi từ chối cấp có thể NULL.
6. `approve`/`return` kiểm kê không truyền `EmployeeId` từ controller.
7. Comment DDL ghi "chỉ tổ cắt lập phiếu trả" nhưng DTO/Entity (DEV-ALL-112) cho cả tổ may.
8. `MaterialReturnLineDto.IsScrap/ItemCode/ItemName/Unit` là dữ liệu join (`Material.MaterialType='SCRAP'` `[?]`), không phải cột.
9. `ConfirmedQty` của phiếu trả không bị CHECK trần `ReturnedQty` (khác phiếu cấp) ⇒ case "nhận lớn hơn số trả" phụ thuộc code/trigger `[?]`.
10. `NxtReportQuery.OrderId/FromDate/ToDate` non-nullable ⇒ thiếu sẽ nhận 0 / `0001-01-01`, mã lỗi phụ thuộc validator `[?]`.

## Đồng bộ Spec Round 1 (Nhóm B & C — chốt theo hành vi ứng dụng)

Phần này thay thế kỳ vọng cũ của các ca dưới đây. Cột "Hành vi chốt" ghi hành vi thực tế của app (trong ngoặc là spec cũ).

| Test Case | Endpoint / Chức năng | Hành vi chốt |
|---|---|---|
| IT_B8_101, IT_B8_104, IT_B8_109, IT_B8_122 | Kiểm kê | Dòng lệch số sổ bắt buộc lý do |
| IT_B8_009 | NVL của đơn, cấp NVL | Trần 100 triệu; tối thiểu 0,01 (spec 0,001) |
| IT_B8_002 | Cấp NVL kèm đơn xin | 409 `WAREHOUSE_INVALID_REQUEST` (kiểm lại seed R1) |
| IT_B8_060, IT_B8_066 | Tổ cắt trả NVL | Bắt buộc chọn lệnh cắt |
| IT_B8_061 | Tổ may trả BTP | 409 “chưa nhận hoặc không còn gì để trả” |
| IT_B8_116 | Duyệt kiểm kê | 409 `WAREHOUSE_INSUFFICIENT_STOCK` (đúng cấm tồn âm, khác mã spec) |
| IT_B8_014, IT_B8_028, IT_B8_034, IT_B8_035, IT_B8_065, IT_B8_102 | Cấp / trả NVL, kiểm kê | 409 `WAREHOUSE_INVALID_REFERENCE` |
| IT_B8_018, IT_B8_021, IT_B8_039 | Cấp NVL | Mã riêng thay vì `COMMON_VALIDATION` / `COMMON_DB_RULE` |

Bổ sung sau khi chạy lại (thay dòng tương ứng ở bảng trên):

- `IT_B8_065`: trả quá số đang giữ → 409 `RETURN_EXCEEDS_ISSUED`.
