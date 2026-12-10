## BATCH 8 — Cap_Tra_NVL-BTP_Ton_Kiem_ke

**Seed dùng chung (SEED-B8)**. Dữ liệu này chỉ tạo qua API của các batch trước hoặc qua `usp_Stock_Post`, tuyệt đối không INSERT thẳng vào `StockTransaction`:
- Đơn `O1` (`IN_PRODUCTION`), dòng đơn `OL1`, định mức chi tiết `PCM1` của `OL1`.
- NVL: `M1` (FABRIC, V-0001), `M2` (TRIM, PL-0001), `M9` (SCRAP).
- Tổ: `TC` (CUTTING), `TS` (SEWING), `TS2` (SEWING, tổ khác).
- Tài khoản:
  - `tl_c`: TeamLeader của TC
  - `tl_s`: TeamLeader của TS
  - `tl_s2`: TeamLeader của TS2
  - `wk`: WarehouseKeeper
  - `mgr`: Manager
  - `adm`: Admin
  - `wkr`: Worker
- Tồn kho, ghi qua `usp_Stock_Post` với `MATERIAL_RECEIPT` hoặc `CUT_HANDOVER`:
  - `StockBalance(MATERIAL, M1)` OnHand = 500
  - `StockBalance(MATERIAL, M2)` OnHand = 1000
  - `StockBalance(SEMI_FINISHED, OL1, PCM1)` OnHand = 200
- Envelope thành công: `200 {success:true, data, message}`.
- Envelope lỗi: `{success:false, errorCode, message, errors?}`.

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| IT_B8_001 | SEED-B8; token `wk` | `POST /api/v1/warehouse-keeper/material-issues` `{warehouseType:"MATERIAL", orderId:O1, receivingTeamId:TC, issueDate:<hôm nay>, lines:[{materialId:M1, issuedQty:100},{materialId:M2, issuedQty:200}]}` | [API]: 200, `success=true`, `data` có id và `issueCode` bắt đầu bằng `PC`.<br>[DB]: 1 dòng `MaterialIssue` với `WarehouseType='MATERIAL'`, `Status='PENDING_RECEIPT'`, `IssuedBy`=EmployeeId của wk, `ReceivingTeamId=TC`, `RowVer`≠null; 2 dòng `MaterialIssueLine` có `ConfirmedQty IS NULL`; `StockBalance` M1 vẫn 500, M2 vẫn 1000; không có `StockTransaction` mới. | Normal |
| IT_B8_002 | SEED-B8; đơn xin `R1` loại MaterialRequisition của TC ở `PENDING_PROCESSING` | Như 001, thêm `requestId:R1` | [API]: 200.<br>[DB]: `MaterialIssue.RequestId=R1`; `Request` R1 chuyển `Status='COMPLETED'` (theo comment DTO `[?]`). | Normal |
| IT_B8_003 | SEED-B8; token `wk` | `{warehouseType:"SEMI_FINISHED", orderId:O1, receivingTeamId:TS, issueDate:<hôm nay>, lines:[{orderLineId:OL1, productComponentMaterialId:PCM1, issuedQty:50}]}` | [API]: 200, `issueCode` bắt đầu bằng `PC`.<br>[DB]: `MaterialIssue.WarehouseType='SEMI_FINISHED'`; dòng có `MaterialId IS NULL`, `OrderLineId=OL1`, `ProductComponentMaterialId=PCM1`. | Normal |
| IT_B8_004 | SEED-B8 | Như 001 nhưng một dòng có cả `materialId:M1` và `orderLineId:OL1` | [API]: 400 `COMMON_VALIDATION` hoặc 409 `COMMON_CONSTRAINT_VIOLATION`; không trả 500.<br>[DB]: Không INSERT `MaterialIssue` hay `MaterialIssueLine`. | Abnormal |
| IT_B8_005 | SEED-B8 | Một dòng không có `materialId` lẫn `orderLineId` | [API]: 400/409; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_006 | SEED-B8 | Phiếu MATERIAL có dòng `{materialId:M1, productComponentMaterialId:PCM1, issuedQty:10}` | [API]: 400/409 (PCM chỉ được đi kèm `OrderLineId`).<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_007 | SEED-B8 | Như 001 với `issuedQty:0` | [API]: 400 `COMMON_VALIDATION` hoặc 409 `COMMON_CONSTRAINT_VIOLATION` (CHECK `>0`); không trả 500.<br>[DB]: Không INSERT. | Boundary |
| IT_B8_008 | SEED-B8 | Như 001 với `issuedQty:-1` | [API]: 400/409.<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_009 | SEED-B8 | Như 001 với `issuedQty:0.001` | [API]: 200.<br>[DB]: `IssuedQty=0.001`. | Boundary |
| IT_B8_010 | SEED-B8 | Như 001 với `issuedQty:0.0005` (4 chữ số thập phân) | [API]: 400, hoặc 200 làm tròn `[?]`; không trả 500.<br>[DB]: Nếu 200 thì giá trị lưu khớp `decimal(18,3)` và không bằng 0 (CHECK `>0`); nếu 400 thì không INSERT. | Boundary |
| IT_B8_011 | SEED-B8 | Như 001 với `issuedQty:1000000000000000` (vượt `decimal(18,3)`) | [API]: 400; không trả 500 do tràn kiểu.<br>[DB]: Không INSERT. | Boundary |
| IT_B8_012 | SEED-B8 | `lines:[{materialId:M1, issuedQty:10},{materialId:M1, issuedQty:20}]` | [API]: 400 hoặc 409 `COMMON_DUPLICATE` (`UQ_MIL`).<br>[DB]: Không có header `MaterialIssue` mồ côi; không INSERT dòng nào. | Abnormal |
| IT_B8_013 | SEED-B8 | Phiếu SEMI_FINISHED `lines:[{orderLineId:OL1, issuedQty:5},{orderLineId:OL1, issuedQty:6}]` (PCM đều NULL) | [API]: 409 `COMMON_DUPLICATE` hoặc 400: `UQ_MIL` không filter nên NULL được coi là bằng nhau.<br>[DB]: Không INSERT. | Boundary |
| IT_B8_014 | SEED-B8 | Như 001 với `materialId:999999` | [API]: 400/404 hoặc 409 `COMMON_CONSTRAINT_VIOLATION` (FK); không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_015 | SEED-B8 | Như 001 với `receivingTeamId:999999` | [API]: 400/404/409; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_016 | SEED-B8 | Như 001 nhưng không gửi `receivingTeamId`, không có `workOrderId`/`requestId` | [API]: 400 (cột NN; service suy tổ từ phiếu giao/đơn xin `[?]`); không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_017 | SEED-B8 | Như 001 nhưng `orderId:null`, không có `workOrderId` | [API]: 400; không trả 500 (cột `OrderId` NN).<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_018 | SEED-B8 | Như 001 nhưng bỏ trường `issueDate` (bind thành `0001-01-01`) | [API]: 400 `COMMON_VALIDATION`.<br>[DB]: Không có `MaterialIssue` nào với `IssueDate='0001-01-01'`. | Boundary |
| IT_B8_019 | SEED-B8 | Như 001 với `warehouseType:"FINISHED"` | [API]: 400/409 (CHECK chỉ cho `MATERIAL`, `SEMI_FINISHED`).<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_020 | SEED-B8 | Như 001 với `warehouseType:"material"` (chữ thường) | [API]: 400, hoặc 200 nếu service chuẩn hóa `[?]`; không trả 500.<br>[DB]: Nếu 200 thì lưu `'MATERIAL'` (chữ HOA). | Boundary |
| IT_B8_021 | SEED-B8 (M1 OnHand=500) | Như 001 với `{materialId:M1, issuedQty:600}` | [API]: 400 hoặc 409 `COMMON_DB_RULE` (vượt tồn khả dụng `[?]`).<br>[DB]: Không INSERT; `StockBalance` M1 vẫn 500. | Abnormal |
| IT_B8_022 | SEED-B8 | Như 001 với `lines:[]` | [API]: 400.<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_023 | SEED-B8 | Dòng 1 hợp lệ, dòng 2 có `materialId:999999` | [API]: 4xx.<br>[DB]: Rollback toàn bộ: không có `MaterialIssue` và không có dòng 1. | Abnormal |
| IT_B8_024 | SEED-B8 | Bắn đồng thời 10 request tạo phiếu hợp lệ, mỗi phiếu M2 10 | [API]: Mọi request trả 200; nếu sinh trùng mã thì 409 `COMMON_DUPLICATE`; không request nào trả 500.<br>[DB]: Số phiếu bằng số response 200; mọi `IssueCode` khác nhau. | Boundary |
| IT_B8_025 | SEED-B8 (M1 OnHand=500) | Bắn đồng thời 2 request, mỗi request M1 300 | [API]: Tối đa 1 request trả 200 nếu service kiểm giữ chỗ `[?]`; request còn lại 400/409; không trả 500.<br>[DB]: Tổng `IssuedQty` M1 của các phiếu `PENDING_RECEIPT` không vượt 500 `[?]`. | Boundary |
| IT_B8_026 | Phiếu cấp `I1` từ 001 (`PENDING_RECEIPT`); token `tl_c` | `POST /api/v1/team-leader/material-issues/{I1}/confirm` `{lines:[{materialIssueLineId:L1, confirmedQty:100},{materialIssueLineId:L2, confirmedQty:200}]}` | [API]: 200.<br>[DB]: `MaterialIssue.Status='RECEIVED'`, `ReceivedBy`=tl_c, `ReceivedAt` khác null, `RowVer` đổi; `ConfirmedQty` bằng `IssuedQty`; `StockTransaction` gồm 2 dòng `SourceDocType='MATERIAL_ISSUE'`, `QtyChange` -100 / -200 `[?]`; `StockBalance` M1=400, M2=800, khớp `BalanceAfter`. | Normal |
| IT_B8_027 | I1 mới; token `tl_c` | L1 `confirmedQty:90, discrepancyReason:"Thiếu 10m"`, L2 `confirmedQty:200` | [API]: 200.<br>[DB]: L1 `ConfirmedQty=90`, có `DiscrepancyReason`; `StockBalance` M1=410 (trừ theo số đã nhận `[?]`). | Normal |
| IT_B8_028 | I1 mới | L1 `confirmedQty:90`, không có `discrepancyReason` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`.<br>[DB]: Phiếu vẫn `PENDING_RECEIPT`; không có `StockTransaction`; `StockBalance` không đổi. | Abnormal |
| IT_B8_029 | I1 mới | L1 `confirmedQty:100.001` kèm lý do | [API]: 400/409 (CHECK `0..IssuedQty`).<br>[DB]: Không đổi. | Boundary |
| IT_B8_030 | I1 mới | L1 `confirmedQty:0, discrepancyReason:"Không nhận"`, L2 `confirmedQty:200` | [API]: 200.<br>[DB]: L1 `ConfirmedQty=0`; không có `StockTransaction` cho L1 (CHECK `QtyChange<>0` `[?]`); M1 vẫn 500. | Boundary |
| IT_B8_031 | I1 mới | L1 `confirmedQty:-1` | [API]: 400/409.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_032 | I1 mới | L1 `confirmedQty:90`, `discrepancyReason` dài 500 ký tự | [API]: 200.<br>[DB]: Lưu đủ 500 ký tự. | Boundary |
| IT_B8_033 | I1 mới | L1 `confirmedQty:90`, `discrepancyReason` dài 501 ký tự | [API]: 400; không trả 500 do cắt chuỗi.<br>[DB]: Không đổi. | Boundary |
| IT_B8_034 | I1 và phiếu I2 khác có dòng L9 | Confirm I1 với `materialIssueLineId:L9` | [API]: 400/404.<br>[DB]: Cả I1 và I2 không đổi. | Abnormal |
| IT_B8_035 | I1 chỉ có L1, L2 | Confirm chỉ gửi L1 (thiếu L2) | [API]: 400 `[?]` (phải xác nhận đủ dòng).<br>[DB]: Không đổi. | Abnormal |
| IT_B8_036 | I1 đã `RECEIVED` (sau 026) | Gọi lại confirm như 026 | [API]: 409.<br>[DB]: Không có `StockTransaction` trùng (`UQ_ST_SourceLine`); M1 vẫn 400. | Abnormal |
| IT_B8_037 | I1 mới | Bắn đồng thời 2 request confirm giống hệt nhau | [API]: Đúng 1 request trả 200, request kia 409 (`COMMON_CONCURRENCY_CONFLICT`/`COMMON_DUPLICATE`); không trả 500.<br>[DB]: Đúng 1 bộ `StockTransaction`; M1=400. | Boundary |
| IT_B8_038 | I1 mới; token `tl_s2` (tổ TS2) | Confirm I1 như 026 | [API]: 403/404; không lộ dữ liệu phiếu.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_039 | I1 (M1 100) mới; sau khi tạo I1, giảm M1 còn 50 qua 1 phiếu khác đã nhận | tl_c confirm I1 đủ 100 | [API]: 409 `COMMON_DB_RULE` hoặc `COMMON_CONSTRAINT_VIOLATION` (tồn âm, `trg_StockBalance_Check`/CHECK `>=0`); không trả 500.<br>[DB]: Rollback toàn bộ: I1 vẫn `PENDING_RECEIPT`, không có `StockTransaction`, M1 vẫn 50. | Boundary |
| IT_B8_040 | I1 mới (có `RequestId` R1 như 002); token `tl_c` | `POST /api/v1/team-leader/material-issues/{I1}/reject` `{reason:"Sai màu"}` | [API]: 200.<br>[DB]: `Status='REJECTED'`, `RejectReason='Sai màu'`, `ReceivedBy` có thể NULL; R1 mở lại `[?]`; `StockBalance` không đổi. | Normal |
| IT_B8_041 | I1 mới | Reject với `{reason:""}` | [API]: 400.<br>[DB]: I1 vẫn `PENDING_RECEIPT`. | Abnormal |
| IT_B8_042 | I1 mới | Reject với `reason` dài 500 ký tự | [API]: 200.<br>[DB]: `RejectReason` đủ 500 ký tự. | Boundary |
| IT_B8_043 | I1 mới | Reject với `reason` dài 501 ký tự | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B8_044 | I1 đã `RECEIVED` | Reject `{reason:"x"}` | [API]: 409.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_045 | I1 mới; token `tl_s2` | Reject I1 | [API]: 403/404.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_046 | Có phiếu cấp cho TC (I1) và TS (I3); token `tl_c` | `GET /api/v1/team-leader/material-issues` | [API]: 200; chỉ có phiếu của TC, không có I3.<br>[DB]: Không đổi. | Normal |
| IT_B8_047 | I3 thuộc TS; token `tl_c` | `GET /api/v1/team-leader/material-issues/{I3}` | [API]: 403/404; body không chứa dữ liệu I3.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_048 | Nhiều phiếu thuộc nhiều trạng thái và loại kho; token `wk` | `GET /api/v1/warehouse-keeper/material-issues?status=PENDING_RECEIPT&warehouseType=MATERIAL&orderId=O1` | [API]: 200; mọi phần tử khớp đủ 3 bộ lọc.<br>[DB]: Không đổi. | Normal |
| IT_B8_049 | Token `wk` | `GET .../material-issues?pageSize=101` | [API]: 200 với tối đa 100 phần tử, hoặc 400 `[?]`; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B8_050 | Token `wk` | `GET .../material-issues?pageSize=0&page=0` | [API]: 200 (kẹp về page=1, pageSize=20) hoặc 400 `[?]`; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B8_051 | Token `wk` | `GET .../material-issues/999999` | [API]: 404, `success=false`.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_052 | I1 tồn tại; token `wk` | `GET .../material-issues/{I1}/excel` | [API]: 200, `Content-Type` là xlsx, file không rỗng.<br>[DB]: Không đổi. | Normal |
| IT_B8_053 | Token `wk` | `GET .../material-issues/999999/excel` | [API]: 404, body JSON lỗi (không trả file).<br>[DB]: Không đổi. | Abnormal |
| IT_B8_054 | I3 thuộc TS; token `tl_c` | `GET /api/v1/team-leader/material-issues/{I3}/excel` | [API]: 403/404; không trả file.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_055 | Token `adm` | `POST /api/v1/warehouse-keeper/material-issues` (body như 001) | [API]: 403 (Admin không thuộc prefix warehouse-keeper).<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_056 | I1 mới; token `mgr` | `POST /api/v1/team-leader/material-issues/{I1}/confirm` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_057 | I1 mới; token `wk` | `POST /api/v1/team-leader/material-issues/{I1}/confirm` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_058 | Token `wkr` (Worker) | `GET /api/v1/warehouse-keeper/material-issues` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_059 | Không có token | `POST /api/v1/warehouse-keeper/material-issues` (body như 001) | [API]: 401.<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_060 | TC đã nhận M1 100 (sau 026); token `tl_c` | `POST /api/v1/team-leader/material-returns` `{warehouseType:"MATERIAL", orderId:O1, note:"Trả thừa", lines:[{materialId:M1, returnedQty:20},{materialId:M9, returnedQty:5}]}` | [API]: 200, mã bắt đầu bằng `TV`.<br>[DB]: `MaterialReturn` có `Status='PENDING'`, `ReturningTeamId=TC`, `MaterialIssueId IS NULL`; 2 dòng `MaterialReturnLine` có `ConfirmedQty IS NULL`; `StockBalance` không đổi. | Normal |
| IT_B8_061 | TS đã nhận BTP OL1/PCM1 50; token `tl_s` | Phiếu trả `{warehouseType:"SEMI_FINISHED", orderId:O1, lines:[{orderLineId:OL1, returnedQty:5}]}` | [API]: 200 (tổ may được lập phiếu trả theo DEV-ALL-112, khác comment DDL).<br>[DB]: `MaterialReturn.ReturningTeamId=TS`. | Normal |
| IT_B8_062 | Như 060 | Dòng `returnedQty:0` | [API]: 400/409; không trả 500.<br>[DB]: Không INSERT. | Boundary |
| IT_B8_063 | Như 060 | `lines:[{materialId:M1, returnedQty:5},{materialId:M1, returnedQty:6}]` | [API]: 400 hoặc 409 `COMMON_DUPLICATE` (unique filtered theo `MaterialId`).<br>[DB]: Không INSERT header hay dòng. | Abnormal |
| IT_B8_064 | Như 060 | Dòng có cả `materialId:M1` và `orderLineId:OL1` | [API]: 400/409.<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_065 | TC đang giữ M1 = 100 | Phiếu trả M1 `returnedQty:150` | [API]: 400 hoặc 409 `COMMON_DB_RULE` (vượt số đang giữ `[?]`).<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_066 | Như 060 | `note` dài 500 ký tự | [API]: 200.<br>[DB]: `Note` đủ 500 ký tự. | Boundary |
| IT_B8_067 | Như 060 | `note` dài 501 ký tự | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B8_068 | Như 060 | Dòng `materialId:999999` | [API]: 400/404/409; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_069 | TC đang giữ M1, M2; token `tl_c` | `GET /api/v1/team-leader/material-returns/returnable?warehouseType=MATERIAL&orderId=O1` | [API]: 200; danh sách mặt hàng TC còn giữ, số lượng = đã nhận − đã trả xác nhận `[?]`.<br>[DB]: Không đổi. | Normal |
| IT_B8_070 | Token `tl_c` | `GET .../material-returns/returnable` (không có `warehouseType`) | [API]: 400; không trả 500.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_071 | Phiếu trả RT1 (`PENDING`) của TC; token `tl_c` | `POST /api/v1/team-leader/material-returns/{RT1}/cancel` | [API]: 200.<br>[DB]: `MaterialReturn.Status='CANCELLED'`; `StockBalance` không đổi. | Normal |
| IT_B8_072 | RT1 đã `CONFIRMED` | Cancel RT1 | [API]: 409.<br>[DB]: Vẫn `CONFIRMED`. | Abnormal |
| IT_B8_073 | RT1 `PENDING` của TC; token `tl_s2` | Cancel RT1 | [API]: 403/404.<br>[DB]: Vẫn `PENDING`. | Abnormal |
| IT_B8_074 | Có RT1 của TC và RT2 của TS; token `tl_c` | `GET /api/v1/team-leader/material-returns` | [API]: 200; chỉ có RT1.<br>[DB]: Không đổi. | Normal |
| IT_B8_075 | RT2 của TS; token `tl_c` | `GET /api/v1/team-leader/material-returns/{RT2}` | [API]: 403/404; không lộ dữ liệu.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_076 | RT1 (M1 20, M9 5) `PENDING`; chưa có `StockBalance` cho M9; token `wk` | `POST /api/v1/warehouse-keeper/material-returns/{RT1}/confirm` `{lines:[{materialReturnLineId:RL1, confirmedQty:20},{materialReturnLineId:RL2, confirmedQty:5}]}` | [API]: 200.<br>[DB]: RT1 `Status='CONFIRMED'`, `ConfirmedBy`=wk, `ConfirmedAt` khác null; `StockTransaction` `MATERIAL_RETURN` +20 và +5; M1 tăng 20; tạo `StockBalance(MATERIAL, M9)` OnHand=5 `[?]`. | Normal |
| IT_B8_077 | RT1 `PENDING` | RL1 `confirmedQty:18, discrepancyReason:"Hụt 2m"` | [API]: 200.<br>[DB]: RL1 `ConfirmedQty=18`; M1 tăng 18. | Normal |
| IT_B8_078 | RT1 `PENDING` | RL1 `confirmedQty:18`, không có lý do | [API]: 400/409.<br>[DB]: RT1 vẫn `PENDING`; không có `StockTransaction`. | Abnormal |
| IT_B8_079 | RT1 `PENDING` (RL1 trả 20) | RL1 `confirmedQty:25, discrepancyReason:"Nhận dư"` | [API]: Theo đặc tả `[?]` (DB không có CHECK trần): 400/409 hoặc 200; không trả 500.<br>[DB]: Nếu 200 thì `StockTransaction` +25 khớp mức tăng của `StockBalance`; nếu lỗi thì không đổi. | Boundary |
| IT_B8_080 | RT1 `PENDING` | Bắn đồng thời 2 request confirm | [API]: Đúng 1 request trả 200, request kia 409; không trả 500.<br>[DB]: Chỉ 1 bộ `StockTransaction` `MATERIAL_RETURN` cho RT1. | Boundary |
| IT_B8_081 | RT1 `PENDING`; token `wk` | `POST .../material-returns/{RT1}/reject` `{reason:"Sai mặt hàng"}` | [API]: 200.<br>[DB]: `Status='REJECTED'`, `RejectReason` đúng, `ConfirmedBy`=wk `[?]`; `StockBalance` không đổi. | Normal |
| IT_B8_082 | RT1 `PENDING` | Reject với `{}` (thiếu `reason`) | [API]: 400.<br>[DB]: Vẫn `PENDING`. | Abnormal |
| IT_B8_083 | RT1 đã `CANCELLED` | Confirm RT1 | [API]: 409.<br>[DB]: Không có `StockTransaction`. | Abnormal |
| IT_B8_084 | RT1 `PENDING`; token `adm` | `POST /api/v1/warehouse-keeper/material-returns/{RT1}/confirm` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_085 | Token `tl_c` | `POST /api/v1/warehouse-keeper/material-returns/{RT1}/confirm` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_086 | SEED-B8; token `adm` | `GET /api/v1/admin/inventories` | [API]: 200; mặc định `warehouseType=MATERIAL`; M1 `onHandQty` bằng `StockBalance.OnHandQty`.<br>[DB]: Không đổi. | Normal |
| IT_B8_087 | SEED-B8; token `mgr` | `GET /api/v1/manager/inventories` | [API]: 200, dữ liệu giống 086.<br>[DB]: Không đổi. | Normal |
| IT_B8_088 | SEED-B8; token `wk` | `GET /api/v1/warehouse-keeper/inventories` | [API]: 200, dữ liệu giống 086.<br>[DB]: Không đổi. | Normal |
| IT_B8_089 | Có tồn gắn O1 và tồn không gắn đơn | `GET .../inventories?orderScope=NO_ORDER` | [API]: 200; chỉ có tồn không gắn đơn `[?]`.<br>[DB]: Không đổi. | Normal |
| IT_B8_090 | SEED-B8 | `GET .../inventories?warehouseType=XYZ` | [API]: 400 hoặc 200 rỗng `[?]`; không trả 500.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_091 | Đã chạy 026 và 076 | `GET /api/v1/warehouse-keeper/inventories/stock-card?warehouseType=MATERIAL&materialId=M1` | [API]: 200; các giao dịch theo thời gian; `BalanceAfter` liên tiếp đúng; Σ `qtyChange` = `OnHandQty` hiện tại.<br>[DB]: Khớp `StockTransaction` của `StockBalance` M1. | Normal |
| IT_B8_092 | SEED-B8 | `GET .../inventories/stock-card?warehouseType=MATERIAL` (thiếu `materialId`) | [API]: 400 `[?]`; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B8_093 | Có giao dịch của O1 trong tháng 12/2026 | `GET .../inventories/nxt-report?warehouseType=MATERIAL&orderId=O1&fromDate=2026-12-01&toDate=2026-12-31` | [API]: 200; mỗi mặt hàng thỏa tồn đầu + nhập − xuất = tồn cuối.<br>[DB]: Khớp Σ `StockTransaction` trong kỳ. | Normal |
| IT_B8_094 | SEED-B8 | `GET .../inventories/nxt-report` (thiếu `orderId`, `fromDate`, `toDate`) | [API]: 400; không trả 200 với `0001-01-01` và không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B8_095 | SEED-B8 | `nxt-report?orderId=O1&fromDate=2026-12-31&toDate=2026-12-01` | [API]: 400 `[?]`; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B8_096 | TC nhận 100 M1, trả xác nhận 20; token `mgr` | `GET /api/v1/manager/inventories/team-holdings?teamId=TC&orderId=O1` | [API]: 200; TC đang giữ M1 = 80 `[?]`.<br>[DB]: Không đổi. | Normal |
| IT_B8_097 | Có đơn xin hoặc phiếu cấp đang giữ chỗ M1 | `GET .../inventories` và query `vw_StockBalance` cho M1 | [API]: `reservedQty`/`availableQty` của M1 bằng giá trị trong View (`AvailableQty = OnHand − Reserved` `[?]`).<br>[DB]: View khớp với `StockBalance` thực tế. | Normal |
| IT_B8_098 | Token `tl_c` | `GET /api/v1/manager/inventories` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_099 | Token `mgr` | `GET /api/v1/admin/inventories` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_100 | Token `wkr` | `GET /api/v1/warehouse-keeper/inventories/stock-card?warehouseType=MATERIAL&materialId=M1` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_101 | SEED-B8 (M1 500, M2 1000); token `wk` | `POST /api/v1/warehouse-keeper/stocktakes` `{warehouseType:"MATERIAL", scope:"Kho vải", stocktakeDate:<hôm nay>, lines:[{materialId:M1, countedQty:495},{materialId:M2, countedQty:null}]}` | [API]: 200, mã bắt đầu bằng `KK`.<br>[DB]: `Stocktake.Status='PENDING_APPROVAL'`; `StocktakeLine` M1 có `BookQty=500`, `DifferenceQty=-5`; M2 có `BookQty=1000`, `CountedQty IS NULL`, `DifferenceQty=0`; `StockBalance` không đổi. | Normal |
| IT_B8_102 | SEED-B8 | Lines có M1 hai lần | [API]: 400 hoặc 409 `COMMON_DUPLICATE` (`UQ (StocktakeId, StockBalanceId)`).<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_103 | SEED-B8 | M1 `countedQty:-1` | [API]: 400/409; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_104 | SEED-B8 | `scope` dài 300 ký tự | [API]: 200.<br>[DB]: `Scope` đủ 300 ký tự. | Boundary |
| IT_B8_105 | SEED-B8 | `scope` dài 301 ký tự | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B8_106 | SEED-B8 | Dòng có `note` dài 301 ký tự (cột 300) | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B8_107 | SEED-B8; có tồn FINISHED cho OL1 | `{warehouseType:"FINISHED", stocktakeDate:<hôm nay>, lines:[{orderLineId:OL1, countedQty:10}]}` | [API]: 200 (CHECK cho phép FINISHED).<br>[DB]: `Stocktake.WarehouseType='FINISHED'`. | Normal |
| IT_B8_108 | SEED-B8 | Phiếu FINISHED nhưng dòng dùng `materialId:M1` | [API]: 400/409; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_109 | M2 chưa có `StockBalance` của loại MATERIAL không gắn đơn `[?]`, hoặc dùng NVL mới M3 chưa có tồn | Dòng `{materialId:M3, countedQty:7}` | [API]: 200.<br>[DB]: INSERT `StockBalance(MATERIAL, M3)` với OnHand=0 `[?]`; `StocktakeLine` có `BookQty=0`, `DifferenceQty=7`. | Boundary |
| IT_B8_110 | SEED-B8 | Thiếu `stocktakeDate` (bind thành `0001-01-01`) | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B8_111 | Phiếu KK1 từ 101 (`PENDING_APPROVAL`); token `mgr` | `POST /api/v1/manager/stocktakes/{KK1}/approve` | [API]: 200.<br>[DB]: `Stocktake.Status='APPROVED'`, `ApprovedAt` khác null; 1 `StockTransaction` `SourceDocType='STOCKTAKE'` với `QtyChange=-5` cho M1 (M2 không lệch nên không có dòng); M1=495; M2=1000. | Normal |
| IT_B8_112 | KK1 `PENDING_APPROVAL`; token `adm` | `POST /api/v1/admin/stocktakes/{KK1}/approve` | [API]: 200.<br>[DB]: Như 111. | Normal |
| IT_B8_113 | KK1 đã `APPROVED` | Approve lại | [API]: 409.<br>[DB]: Không có `StockTransaction` STOCKTAKE mới; M1 vẫn 495. | Abnormal |
| IT_B8_114 | KK1 `PENDING_APPROVAL` | Gửi đồng thời `adm` → admin/approve và `mgr` → manager/approve | [API]: Đúng 1 request trả 200, request kia 409; không trả 500.<br>[DB]: Đúng 1 `StockTransaction` STOCKTAKE; M1=495. | Boundary |
| IT_B8_115 | Phiếu KK2: M1 `countedQty:0` | Approve KK2 | [API]: 200.<br>[DB]: M1 OnHand=0, `BalanceAfter=0` (CHECK `>=0` vẫn hợp lệ). | Boundary |
| IT_B8_116 | KK1 lập lúc M1=500 (`BookQty=500`, đếm 495); trước khi duyệt, tl_c nhận phiếu cấp làm M1 còn 3 | Approve KK1 | [API]: 200 nếu áp chênh lệch −5 vẫn không âm, nếu không thì 409 `COMMON_DB_RULE`/`COMMON_CONSTRAINT_VIOLATION`; không trả 500 `[?]`.<br>[DB]: `StockBalance` không bao giờ âm; nếu lỗi thì rollback, KK1 vẫn `PENDING_APPROVAL`. | Boundary |
| IT_B8_117 | Không có phiếu id 999999 | `POST /api/v1/manager/stocktakes/999999/approve` | [API]: 404.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_118 | KK1 `PENDING_APPROVAL`; token `mgr` | `POST /api/v1/manager/stocktakes/{KK1}/return` `{reason:"Đếm lại kệ B"}` | [API]: 200.<br>[DB]: `Status='RETURNED'`, `ReturnReason` đúng; `StockBalance` không đổi; không có `StockTransaction`. | Normal |
| IT_B8_119 | KK1 `PENDING_APPROVAL` | Return với `{reason:""}` | [API]: 400.<br>[DB]: Vẫn `PENDING_APPROVAL`. | Abnormal |
| IT_B8_120 | KK1 `PENDING_APPROVAL` | Return với `reason` dài 501 ký tự | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B8_121 | KK1 đã `APPROVED` | Return KK1 | [API]: 409.<br>[DB]: Vẫn `APPROVED`. | Abnormal |
| IT_B8_122 | KK1 `RETURNED`; token `wk` | `PUT /api/v1/warehouse-keeper/stocktakes/{KK1}` với M1 `countedQty:498` | [API]: 200.<br>[DB]: `Status='PENDING_APPROVAL'`; dòng M1 `CountedQty=498`, `DifferenceQty=-2`; không còn dòng cũ trùng `[?]`. | Normal |
| IT_B8_123 | KK1 đã `APPROVED` | `PUT .../stocktakes/{KK1}` | [API]: 409.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_124 | KK1 đang `PENDING_APPROVAL` (chưa bị trả) | `PUT .../stocktakes/{KK1}` | [API]: 409 hoặc 400 `[?]` (chỉ sửa được phiếu bị trả).<br>[DB]: Không đổi. | Abnormal |
| IT_B8_125 | KK1 `RETURNED` | PUT với dòng M1 hai lần | [API]: 400/409.<br>[DB]: Rollback: KK1 vẫn `RETURNED`, dòng cũ giữ nguyên. | Abnormal |
| IT_B8_126 | Có phiếu kiểm kê MATERIAL và FINISHED; token `adm` | `GET /api/v1/admin/stocktakes?status=PENDING_APPROVAL&warehouseType=MATERIAL` | [API]: 200; mọi phần tử khớp bộ lọc; `differenceQty` khác null.<br>[DB]: Không đổi. | Normal |
| IT_B8_127 | KK1 tồn tại; token `wk` | `GET /api/v1/warehouse-keeper/stocktakes/{KK1}` | [API]: 200; mỗi dòng có khóa mặt hàng và `bookQty`, `countedQty`, `differenceQty` khớp `StocktakeLine` (join qua `StockBalance`).<br>[DB]: Không đổi. | Normal |
| IT_B8_128 | KK1 `PENDING_APPROVAL`; token `wk` | `POST /api/v1/manager/stocktakes/{KK1}/approve` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_129 | Token `mgr` | `POST /api/v1/warehouse-keeper/stocktakes` (body như 101) | [API]: 403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_130 | Token `adm` | `POST /api/v1/warehouse-keeper/stocktakes` (body như 101) | [API]: 403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B8_131 | KK1 `PENDING_APPROVAL`; token `tl_c` | `POST /api/v1/admin/stocktakes/{KK1}/approve` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_132 | Không có token | `GET /api/v1/manager/stocktakes` | [API]: 401.<br>[DB]: Không đổi. | Abnormal |
| IT_B8_133 | Kết nối DB trực tiếp; có 1 dòng `StockTransaction` | `DELETE FROM StockTransaction WHERE StockTransactionId=<id>` | [API]: —<br>[DB]: Bị `trg_StockTransaction_AppendOnly` chặn; dòng còn nguyên. | Abnormal |
| IT_B8_134 | Kết nối DB trực tiếp | `UPDATE StockTransaction SET QtyChange=1 WHERE StockTransactionId=<id>` | [API]: —<br>[DB]: Bị chặn (append-only); giá trị không đổi. | Abnormal |
| IT_B8_135 | Kết nối DB trực tiếp | `INSERT StockTransaction` hợp lệ về cột nhưng không đi qua `usp_Stock_Post` | [API]: —<br>[DB]: Bị `trg_StockTransaction_PostOnly` chặn; không có dòng mới. | Abnormal |
| IT_B8_136 | Kết nối DB trực tiếp | INSERT `StockBalance(MATERIAL, M1, NULL, NULL)` lần thứ hai | [API]: —<br>[DB]: Vi phạm `UQ_SB_Item` (NULL được coi là bằng nhau); không có dòng mới. | Boundary |
