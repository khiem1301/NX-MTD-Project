## BATCH 10 — Thanh_pham_Xuat_giao_khach_Chuyen_xe

**Seed dùng chung (SEED-B10).** Tồn kho chỉ tạo qua luồng API, tức là đi qua `usp_Stock_Post`. Không INSERT thẳng vào `StockTransaction`.

- Đơn `O1` (`IN_PRODUCTION`), mã hàng `P1`, dòng đơn `OL1` (đặt 100) và `OL2` (đặt 50). Đơn `O2` của mã hàng `P2` có dòng `OL9`. Đơn `O3` ở trạng thái `CANCELLED`.
- Tổ `TS` (SEWING) đã qua QC: `OL1` = 80, `OL2` = 40 (tổng `QcBatch` dương). Tổ `TS2` (SEWING) đã QC `OL9` = 30.
- Tài khoản:
  - `qa`: QaQc thuộc TS
  - `qa2`: QaQc thuộc TS2
  - `qa0`: QaQc không có tổ
  - `wk`: WarehouseKeeper
  - `mgr`: Manager
  - `adm`: Admin
  - `acc`: Accountant
  - `tl_s`: TeamLeader
  - `wkr`: Worker
- Xe:
  - `V1`: `ACTIVE`, định mức 10 L/100km
  - `V2`: `ACTIVE`, đã có 1 chuyến `COMPLETED` với `OdometerStart=1000`, `OdometerEnd=1100`, `TripDate=2026-12-01`
  - `V3`: `DISCONTINUED`
- Nhân viên lái xe: `E_DRV`.
- `RowVer` gửi dạng base64. Envelope lỗi: `{success:false, errorCode, message, errors?}`.

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| IT_B10_001 | SEED-B10; token `qa` | `POST /api/v1/qa-qc/fg-handovers` `{orderId:O1, productId:P1, lines:[{orderLineId:OL1, handedQty:50},{orderLineId:OL2, handedQty:20}]}` | [API]: 200, `success=true`, mã phiếu bắt đầu bằng `TP`.<br>[DB]: `FgHandover` có `Status='PENDING'`, `InspectorId`=qa, `HandedAt` khác null, `ConfirmedBy IS NULL`; 2 dòng `FgHandoverLine` có `ConfirmedQty IS NULL`; không có `StockTransaction`. | Normal |
| IT_B10_002 | SEED-B10 (OL1 bàn giao được 80) | `lines:[{orderLineId:OL1, handedQty:80}]` | [API]: 200.<br>[DB]: `HandedQty=80`. | Boundary |
| IT_B10_003 | SEED-B10 | `lines:[{orderLineId:OL1, handedQty:81}]` | [API]: 400 hoặc 409 `COMMON_DB_RULE` (`trg_FgHandoverLine_Check` `[?]`); không trả 500.<br>[DB]: Không INSERT. | Boundary |
| IT_B10_004 | SEED-B10 | `handedQty:0` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION` (CHECK `>0`).<br>[DB]: Không INSERT. | Boundary |
| IT_B10_005 | SEED-B10 | `handedQty:-1` | [API]: 400/409.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_006 | SEED-B10 | `lines:[{OL1, 10},{OL1, 5}]` | [API]: 400 hoặc 409 `COMMON_DUPLICATE` (`UQ (FgHandoverId, OrderLineId)`).<br>[DB]: Không INSERT header hay dòng. | Abnormal |
| IT_B10_007 | SEED-B10 | `{orderId:O1, productId:P1, lines:[{orderLineId:OL9, handedQty:5}]}` (OL9 thuộc đơn khác) | [API]: 400.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_008 | SEED-B10 | `{orderId:O1, productId:P2, ...}` (P2 không có trong O1) | [API]: 400.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_009 | SEED-B10 | `orderId:999999` | [API]: 400/404 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_010 | SEED-B10 | `lines:[]` | [API]: 400.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_011 | SEED-B10 | `lines:[{OL1, 10},{orderLineId:999999, handedQty:5}]` | [API]: 4xx.<br>[DB]: Rollback: không có `FgHandover` và không có dòng OL1. | Abnormal |
| IT_B10_012 | SEED-B10 (OL1 bàn giao được 80) | Bắn đồng thời 2 request, mỗi request OL1 50 | [API]: Tối đa 1 request trả 200, request kia 400/409; không trả 500.<br>[DB]: Tổng `HandedQty` OL1 của phiếu `PENDING`+`CONFIRMED` ≤ 80. | Boundary |
| IT_B10_013 | SEED-B10 | Bắn đồng thời 5 phiếu nhỏ hợp lệ (OL2, mỗi phiếu 5) | [API]: 200, hoặc 409 `COMMON_DUPLICATE` nếu trùng mã; không trả 500.<br>[DB]: Mọi `HandoverCode` khác nhau. | Boundary |
| IT_B10_014 | SEED-B10; token `qa` | `POST /api/v1/qa-qc/fg-handovers/handover-all` (không body) | [API]: 200; danh sách phiếu đã tạo.<br>[DB]: INSERT `FgHandover` cho mỗi (đơn, mã hàng) còn bàn giao được của TS; dòng OL1 = 80, OL2 = 40; `Status='PENDING'`. | Normal |
| IT_B10_015 | Đã chạy 014 (không còn gì để bàn giao) | Gọi lại `handover-all` | [API]: 200 với danh sách rỗng, hoặc 400 `[?]`; không trả 500.<br>[DB]: Không INSERT thêm. | Boundary |
| IT_B10_016 | SEED-B10 | Bắn đồng thời 2 request `handover-all` | [API]: Không trả 500.<br>[DB]: Không bàn giao trùng: tổng `HandedQty` mỗi dòng đơn ≤ số đã QC. | Boundary |
| IT_B10_017 | Token `qa0` (không có tổ) | `POST .../fg-handovers/handover-all` | [API]: 400/403 `[?]`; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_018 | SEED-B10; token `qa` | `GET /api/v1/qa-qc/fg-handovers/handoverable?orderId=O1` | [API]: 200; OL1 = 80, OL2 = 40 (đã QC − đã bàn giao chưa hủy/từ chối).<br>[DB]: Không đổi. | Normal |
| IT_B10_019 | Token `qa` | `GET .../handoverable` (thiếu `orderId`) | [API]: 400, hoặc 200 rỗng với `orderId=0` `[?]`; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B10_020 | Token `qa` (TS) | `GET .../handoverable?orderId=O2` (O2 chỉ do TS2 làm) | [API]: 200 rỗng hoặc 403 `[?]`; không lộ số liệu của TS2.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_021 | Token `qa` | `GET /api/v1/qa-qc/fg-handovers/team-handoverable` | [API]: 200; dữ liệu theo tổ SEWING TS.<br>[DB]: Không đổi. | Normal |
| IT_B10_022 | Token `qa0` | `GET .../team-handoverable` | [API]: 200, `data=null`.<br>[DB]: Không đổi. | Boundary |
| IT_B10_023 | Có phiếu của `qa` (H1) và `qa2` (H9); token `qa` | `GET /api/v1/qa-qc/fg-handovers` | [API]: 200; chỉ có H1.<br>[DB]: Không đổi. | Normal |
| IT_B10_024 | H9 của `qa2`; token `qa` | `GET /api/v1/qa-qc/fg-handovers/{H9}` | [API]: 403/404; không lộ dữ liệu.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_025 | Có phiếu nhiều trạng thái | `GET .../qa-qc/fg-handovers?status=PENDING&orderId=O1` | [API]: 200; khớp bộ lọc.<br>[DB]: Không đổi. | Normal |
| IT_B10_026 | H1 `PENDING` của `qa` | `POST /api/v1/qa-qc/fg-handovers/{H1}/cancel` | [API]: 200.<br>[DB]: `Status='CANCELLED'`; số bàn giao được của OL1 quay lại. | Normal |
| IT_B10_027 | H9 `PENDING` của `qa2`; token `qa` | `POST .../fg-handovers/{H9}/cancel` | [API]: 403/404.<br>[DB]: H9 vẫn `PENDING`. | Abnormal |
| IT_B10_028 | H1 đã `CONFIRMED` | Cancel H1 | [API]: 409.<br>[DB]: Vẫn `CONFIRMED`; tồn kho không đổi. | Abnormal |
| IT_B10_029 | H1 (OL1 50, OL2 20) `PENDING`; chưa có `StockBalance` FINISHED; token `wk` | `POST /api/v1/warehouse-keeper/fg-handovers/{H1}/confirm` `{lines:[{fgHandoverLineId:FL1, confirmedQty:50},{fgHandoverLineId:FL2, confirmedQty:20}]}` | [API]: 200.<br>[DB]: `FgHandover.Status='CONFIRMED'`, `ConfirmedBy`=wk, `ConfirmedAt` khác null; `ConfirmedQty` bằng `HandedQty`; INSERT `StockBalance(FINISHED, OL1)`=50, `(FINISHED, OL2)`=20; `StockTransaction` `SourceDocType='FG_HANDOVER'` +50, +20 khớp `BalanceAfter`. | Normal |
| IT_B10_030 | H1 `PENDING` | FL1 `confirmedQty:48, discrepancyReason:"2 áo lỗi"`, FL2 `confirmedQty:20` | [API]: 200.<br>[DB]: FL1 `ConfirmedQty=48`; tồn FINISHED OL1 +48. | Normal |
| IT_B10_031 | H1 `PENDING` | FL1 `confirmedQty:48`, không có lý do | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`.<br>[DB]: H1 vẫn `PENDING`; không có `StockTransaction`. | Abnormal |
| IT_B10_032 | H1 `PENDING` | FL1 `confirmedQty:51, discrepancyReason:"Dư"` (DB không có CHECK trần) | [API]: 400/409 hoặc 200 `[?]`; không trả 500.<br>[DB]: Nếu 200 thì `StockTransaction` +51 khớp `StockBalance`. | Boundary |
| IT_B10_033 | H1 `PENDING` | FL1 `confirmedQty:-1` | [API]: 400/409.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_034 | H1 `PENDING` | FL1 `confirmedQty:0, discrepancyReason:"Không nhận"`, FL2 20 | [API]: 200 `[?]`.<br>[DB]: Không có `StockTransaction` cho FL1 (`QtyChange<>0`). | Boundary |
| IT_B10_035 | H1 `PENDING` | FL1 `discrepancyReason` dài 501 ký tự, `confirmedQty:48` | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B10_036 | H1, và H2 có dòng FL9 | Confirm H1 với `fgHandoverLineId:FL9` | [API]: 400/404.<br>[DB]: H1, H2 không đổi. | Abnormal |
| IT_B10_037 | H1 đã `CONFIRMED` | Confirm lại | [API]: 409.<br>[DB]: Không có `StockTransaction` trùng (`UQ_ST_SourceLine`). | Abnormal |
| IT_B10_038 | H1 `PENDING` | Bắn đồng thời 2 request confirm | [API]: Đúng 1 request trả 200, request kia 409; không trả 500.<br>[DB]: Chỉ 1 bộ `StockTransaction` FG_HANDOVER. | Boundary |
| IT_B10_039 | H1 `CANCELLED` | Confirm H1 | [API]: 409.<br>[DB]: Không có tồn mới. | Abnormal |
| IT_B10_040 | H1 `PENDING`; token `wk` | `POST .../warehouse-keeper/fg-handovers/{H1}/reject` `{reason:"Sai số lượng"}` | [API]: 200.<br>[DB]: `Status='REJECTED'`, `RejectReason` đúng; tồn không đổi. | Normal |
| IT_B10_041 | H1 `PENDING` | Reject `{reason:""}` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`.<br>[DB]: Vẫn `PENDING`. | Abnormal |
| IT_B10_042 | H1 `PENDING` | Reject với `reason` dài 500 ký tự | [API]: 200.<br>[DB]: Lưu đủ 500 ký tự. | Boundary |
| IT_B10_043 | H1 `PENDING` | Reject với `reason` dài 501 ký tự | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B10_044 | H1 `CONFIRMED` | Reject H1 | [API]: 409.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_045 | Nhiều phiếu; token `wk` | `GET /api/v1/warehouse-keeper/fg-handovers?status=PENDING&orderId=O1` | [API]: 200; thấy phiếu của mọi QA, khớp bộ lọc.<br>[DB]: Không đổi. | Normal |
| IT_B10_046 | Token `adm` | `POST /api/v1/warehouse-keeper/fg-handovers/{H1}/confirm` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_047 | Token `qa` | `POST /api/v1/warehouse-keeper/fg-handovers/{H1}/confirm` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_048 | Token `adm` | `POST /api/v1/qa-qc/fg-handovers` | [API]: 403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_049 | Token `mgr` | `GET /api/v1/qa-qc/fg-handovers` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_050 | Tồn FINISHED: OL1 = 50, OL2 = 20; token `mgr` | `GET /api/v1/manager/dispatch-notes/dispatchable?orderId=O1` | [API]: 200; OL1 = 50, OL2 = 20 (tồn − giữ chỗ của phiếu `PENDING`).<br>[DB]: Không đổi. | Normal |
| IT_B10_051 | Như 050; token `mgr` | `POST /api/v1/manager/dispatch-notes` `{orderId:O1, deliveryDate:<ngày mai>, deliveryAddress:"12 Lê Lợi, Q1", note:"Giao đợt 1", lines:[{orderLineId:OL1, issueQty:30}]}` | [API]: 200, mã phiếu bắt đầu bằng `XH`.<br>[DB]: `DispatchNote` có `Status='PENDING'`, `DeliveryMethod IS NULL`, `DispatchedBy IS NULL`, `RowVer` khác null; 1 dòng `DispatchNoteLine` `IssueQty=30`; `StockBalance` OL1 vẫn 50 (giữ chỗ không lưu cột). | Normal |
| IT_B10_052 | Sau 051 | `GET .../dispatchable?orderId=O1` và query `vw_StockBalance` cho OL1 | [API]: OL1 còn xuất được 20.<br>[DB]: `vw_StockBalance` OL1 có tồn 50, giữ chỗ 30, khớp API. | Normal |
| IT_B10_053 | Như 052 (còn 20) | Phiếu mới OL1 `issueQty:20` | [API]: 200.<br>[DB]: INSERT. | Boundary |
| IT_B10_054 | Như 052 | Phiếu mới OL1 `issueQty:21` | [API]: 400 hoặc 409 `COMMON_DB_RULE` (`trg_DispatchNoteLine_Check` `[?]`); không trả 500.<br>[DB]: Không INSERT. | Boundary |
| IT_B10_055 | SEED-B10 | `issueQty:0` | [API]: 400/409.<br>[DB]: Không INSERT. | Boundary |
| IT_B10_056 | SEED-B10 | `lines:[{OL1, 5},{OL1, 5}]` | [API]: 400 hoặc 409 `COMMON_DUPLICATE`.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_057 | SEED-B10 | `deliveryAddress:""` | [API]: 400 (cột NN; chuỗi rỗng phải bị chặn).<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_058 | SEED-B10 | Thiếu `deliveryAddress` | [API]: 400; không trả 500 do NULL vào cột NN.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_059 | SEED-B10 | `deliveryAddress` dài 500 ký tự | [API]: 200.<br>[DB]: Lưu đủ 500 ký tự. | Boundary |
| IT_B10_060 | SEED-B10 | `deliveryAddress` dài 501 ký tự | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B10_061 | SEED-B10 | `note` dài 1001 ký tự | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B10_062 | SEED-B10 | Thiếu `deliveryDate` (bind thành `0001-01-01`) | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B10_063 | SEED-B10 | `lines:[{orderLineId:OL9, issueQty:1}]` (OL9 thuộc O2) | [API]: 400.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_064 | O3 `CANCELLED` có tồn TP | Tạo phiếu xuất cho O3 | [API]: 400/409 `[?]`.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_065 | Tồn OL2 = 20, chưa giữ chỗ | Bắn đồng thời 2 phiếu, mỗi phiếu OL2 15 | [API]: Tối đa 1 request trả 200, request kia 400/409; không trả 500.<br>[DB]: Tổng `IssueQty` OL2 của phiếu chưa hủy/từ chối ≤ 20. | Boundary |
| IT_B10_066 | SEED-B10 | `lines:[{OL1, 5},{orderLineId:999999, issueQty:1}]` | [API]: 4xx.<br>[DB]: Rollback: không INSERT header hay dòng OL1. | Abnormal |
| IT_B10_067 | Token `adm` | `POST /api/v1/manager/dispatch-notes` (body như 051) | [API]: 200 (Admin thuộc prefix manager).<br>[DB]: INSERT. | Normal |
| IT_B10_068 | Token `wk` | `POST /api/v1/manager/dispatch-notes` | [API]: 403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_069 | Token `acc` | `POST /api/v1/manager/dispatch-notes` | [API]: 403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_070 | DN1 `PENDING` (từ 051), RowVer R1; token `mgr` | `POST /api/v1/manager/dispatch-notes/{DN1}/cancel` `{rowVer:R1}` | [API]: 200.<br>[DB]: `Status='CANCELLED'`; `dispatchable` OL1 trở lại 50. | Normal |
| IT_B10_071 | DN1 `PENDING`, RowVer hiện tại ≠ R0 | Cancel với `rowVer:R0` | [API]: 409 `COMMON_CONCURRENCY_CONFLICT`.<br>[DB]: Vẫn `PENDING`. | Abnormal |
| IT_B10_072 | DN1 `IN_DELIVERY` | Cancel DN1 | [API]: 409.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_073 | DN1 `PENDING`; token `wk` | `POST /api/v1/manager/dispatch-notes/{DN1}/cancel` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_074 | DN1 `PENDING` (OL1 30), RowVer R1; token `wk` | `POST /api/v1/warehouse-keeper/dispatch-notes/{DN1}/export` `{rowVer:R1, deliveryMethod:"CUSTOMER_PICKUP"}` | [API]: 200.<br>[DB]: `Status='IN_DELIVERY'`, `DispatchedBy`=wk, `DispatchedAt` khác null, `DeliveryMethod='CUSTOMER_PICKUP'`, `RowVer` đổi; `StockTransaction` `DISPATCH_NOTE` −30; FINISHED OL1 = 20; không có `VehicleTrip`; `CustomerOrder.Status='IN_DELIVERY'` `[?]`. | Normal |
| IT_B10_075 | DN1 `PENDING`; V1 không có chuyến mở | Export `{rowVer, deliveryMethod:"COMPANY_VEHICLE", vehicleId:V1, driverName:"Nguyễn Văn A", odometerStart:5000}` | [API]: 200.<br>[DB]: `DeliveryMethod='COMPANY_VEHICLE'`; INSERT `VehicleTrip` với `VehicleId=V1`, `Status='STARTED'`, `DispatchNoteId=DN1`, `OdometerStart=5000`, `DriverName` đúng, `DriverEmployeeId IS NULL`; tồn giảm 30. | Normal |
| IT_B10_076 | DN1 `PENDING` | `COMPANY_VEHICLE` không có `vehicleId` | [API]: 400.<br>[DB]: Rollback: DN1 vẫn `PENDING`, không có `StockTransaction`, không có `VehicleTrip`. | Abnormal |
| IT_B10_077 | DN1 `PENDING` | `COMPANY_VEHICLE` không có `odometerStart` | [API]: 400.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_078 | DN1 `PENDING` | `COMPANY_VEHICLE` không có `driverName` | [API]: 400; không trả 500 do CHECK "đúng một trong hai".<br>[DB]: Không đổi. | Abnormal |
| IT_B10_079 | DN1 `PENDING` | `COMPANY_VEHICLE` với `vehicleId:V3` (`DISCONTINUED`) | [API]: 400/409.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_080 | V1 đang có chuyến `STARTED` | Export DN1 bằng V1 | [API]: 409 (`UQ_VT_OneOpen`) hoặc 400; không trả 500.<br>[DB]: Rollback: DN1 vẫn `PENDING`; tồn không đổi; vẫn chỉ 1 chuyến mở của V1. | Abnormal |
| IT_B10_081 | DN1 `PENDING` | `COMPANY_VEHICLE` với `odometerStart:-1` | [API]: 400/409.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_082 | V2 kết thúc chuyến trước ở 1100 | Export bằng V2 với `odometerStart:1050` (nhỏ hơn số kết thúc trước) | [API]: 400, hoặc 200 với cảnh báo `[?]`; không trả 500.<br>[DB]: Nếu 200 thì `VehicleTrip` mới gắn cờ phù hợp `[?]`. | Boundary |
| IT_B10_083 | DN1 `PENDING` | `deliveryMethod:"TRUCK"` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_084 | DN1 `PENDING` | `deliveryMethod:"CustomerPickup"` (PascalCase) | [API]: 400, hoặc 200 nếu chuẩn hóa `[?]`.<br>[DB]: Nếu 200 thì lưu `'CUSTOMER_PICKUP'`. | Boundary |
| IT_B10_085 | DN1 `PENDING`, RowVer cũ | Export với RowVer cũ | [API]: 409 `COMMON_CONCURRENCY_CONFLICT`.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_086 | DN1 đã `IN_DELIVERY` | Export lại | [API]: 409.<br>[DB]: Không có `StockTransaction` trùng. | Abnormal |
| IT_B10_087 | DN1 `CANCELLED` | Export DN1 | [API]: 409.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_088 | DN1 `PENDING` | Bắn đồng thời 2 request export với cùng RowVer | [API]: Đúng 1 request trả 200, request kia 409; không trả 500.<br>[DB]: Đúng 1 `StockTransaction` DISPATCH_NOTE; tối đa 1 `VehicleTrip`. | Boundary |
| IT_B10_089 | DN1 (OL1 30) `PENDING`; trước khi xuất, tồn OL1 bị giảm còn 10 bởi phiếu khác đã xuất | Export DN1 | [API]: 409 `COMMON_DB_RULE`/`COMMON_CONSTRAINT_VIOLATION` (tồn âm); không trả 500.<br>[DB]: Rollback: DN1 vẫn `PENDING`, không có `VehicleTrip`, tồn vẫn 10. | Boundary |
| IT_B10_090 | DN1 `PENDING`; token `wk` | `POST .../warehouse-keeper/dispatch-notes/{DN1}/reject` `{reason:"Thiếu thông tin xe", rowVer}` | [API]: 200.<br>[DB]: `Status='REJECTED'`, `RejectReason` đúng; giữ chỗ được giải phóng. | Normal |
| IT_B10_091 | DN1 `PENDING` | Reject `{rowVer}` (không có `reason`) | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`.<br>[DB]: Vẫn `PENDING`. | Abnormal |
| IT_B10_092 | DN1 `PENDING` | Reject với `reason` dài 501 ký tự | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B10_093 | DN1 `IN_DELIVERY` | Reject DN1 | [API]: 409.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_094 | DN1 tồn tại; token `wk` | `GET /api/v1/warehouse-keeper/dispatch-notes/{DN1}/excel` | [API]: 200, `Content-Type` là xlsx.<br>[DB]: Không đổi. | Normal |
| IT_B10_095 | Token `acc` | `GET /api/v1/accountant/dispatch-notes/999999/excel` | [API]: 404 JSON (không trả file).<br>[DB]: Không đổi. | Abnormal |
| IT_B10_096 | Token `adm` | `POST /api/v1/warehouse-keeper/dispatch-notes/{DN1}/export` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_097 | Token `mgr` | `POST /api/v1/warehouse-keeper/dispatch-notes/{DN1}/export` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_098 | DN1 `IN_DELIVERY` (xuất ngày 2026-12-08), RowVer R2; token `acc` | `POST /api/v1/accountant/dispatch-notes/{DN1}/confirm-delivery` `{customerReceivedDate:"2026-12-08", rowVer:R2}` | [API]: 200.<br>[DB]: `Status='DELIVERED'`, `CustomerReceivedDate=2026-12-08`; `CustomerOrder.Status` thành `PARTIALLY_DELIVERED` (chưa giao đủ đơn) `[?]`. | Normal |
| IT_B10_099 | Các phiếu đã giao đủ toàn bộ OL1 = 100, OL2 = 50 | Confirm-delivery phiếu cuối | [API]: 200.<br>[DB]: `CustomerOrder.Status='DELIVERED'` `[?]`. | Normal |
| IT_B10_100 | DN1 `IN_DELIVERY` | Thiếu `customerReceivedDate` (bind thành `0001-01-01`) | [API]: 400.<br>[DB]: Vẫn `IN_DELIVERY`. | Boundary |
| IT_B10_101 | DN1 xuất ngày 2026-12-08 | `customerReceivedDate:"2026-12-07"` (trước ngày xuất) | [API]: 400 `[?]`; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B10_102 | DN1 `IN_DELIVERY` | `customerReceivedDate` = ngày mai | [API]: 400 `[?]`.<br>[DB]: Không đổi. | Boundary |
| IT_B10_103 | DN1 `PENDING` | Confirm-delivery | [API]: 409 (CHECK yêu cầu `DispatchedBy/At`).<br>[DB]: Không đổi. | Abnormal |
| IT_B10_104 | DN1 `IN_DELIVERY`, RowVer cũ | Confirm với RowVer cũ | [API]: 409 `COMMON_CONCURRENCY_CONFLICT`.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_105 | DN1 `IN_DELIVERY`; chưa upload ảnh biên bản (`Attachment`) | Confirm-delivery hợp lệ | [API]: 200, hoặc 400 nếu bắt buộc ảnh `[?]`.<br>[DB]: Khớp kỳ vọng đã khóa. | Boundary |
| IT_B10_106 | DN1 `DELIVERED` | Confirm-delivery lại | [API]: 409.<br>[DB]: `CustomerReceivedDate` không đổi. | Abnormal |
| IT_B10_107 | DN1 `IN_DELIVERY`; token `adm` | `POST /api/v1/accountant/dispatch-notes/{DN1}/confirm-delivery` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_108 | DN1 xuất bằng V1 (075); token `acc` | `GET /api/v1/accountant/dispatch-notes/{DN1}` | [API]: 200; `vehiclePlate` = biển số V1, `driverName` khớp `VehicleTrip`.<br>[DB]: Không đổi. | Normal |
| IT_B10_109 | Nhiều phiếu nhiều trạng thái; token `acc` | `GET /api/v1/accountant/dispatch-notes?status=IN_DELIVERY&orderId=O1` | [API]: 200 lọc đúng.<br>[DB]: Không đổi. | Normal |
| IT_B10_110 | Token `wk` | `GET /api/v1/manager/dispatch-notes` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_111 | Sau 029 và 074 | So sánh `GET /api/v1/manager/dispatch-notes/dispatchable?orderId=O1` với `StockBalance` FINISHED và Σ `StockTransaction` | [API]: Tồn OL1 = nhận 50 − xuất 30 = 20.<br>[DB]: `StockBalance.OnHandQty` OL1 = 20 = Σ `QtyChange` của các `StockTransaction` liên quan. | Normal |
| IT_B10_112 | V2 không có chuyến mở; token `acc` | `POST /api/v1/accountant/vehicle-trips` `{vehicleId:V2, tripDate:"2026-12-08", driverEmployeeId:E_DRV, purpose:"Mua vật tư", odometerStart:1100}` | [API]: 200.<br>[DB]: `VehicleTrip` có `Status='STARTED'`, `DriverEmployeeId=E_DRV`, `DriverName IS NULL`, `RecordedAt` khác null, cờ cảnh báo = 0. | Normal |
| IT_B10_113 | V2 không có chuyến mở | `{vehicleId:V2, tripDate:"2026-12-08", driverName:"Trần B", odometerStart:1100}` | [API]: 200.<br>[DB]: `DriverName='Trần B'`, `DriverEmployeeId IS NULL`. | Normal |
| IT_B10_114 | V2 không có chuyến mở | Gửi cả `driverName` và `driverEmployeeId` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION` (CHECK đúng một trong hai); không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_115 | V2 không có chuyến mở | Không gửi `driverName` lẫn `driverEmployeeId` | [API]: 400/409.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_116 | V2 đang có chuyến `STARTED` | Mở chuyến mới cho V2 | [API]: 409 (`UQ_VT_OneOpen`) hoặc 400.<br>[DB]: Vẫn 1 chuyến mở. | Abnormal |
| IT_B10_117 | V2 không có chuyến mở | Bắn đồng thời 2 request mở chuyến V2 (odometer khác nhau) | [API]: Đúng 1 request trả 200, request kia 409; không trả 500.<br>[DB]: Đúng 1 chuyến `STARTED` của V2. | Boundary |
| IT_B10_118 | V2 có chuyến cũ (2026-12-01, odometer 1000) | Mở chuyến `{vehicleId:V2, tripDate:"2026-12-01", odometerStart:1000, driverName:"C"}` | [API]: 409 `COMMON_DUPLICATE` (`UQ (VehicleId, TripDate, OdometerStart)`).<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_119 | SEED-B10 | `odometerStart:-1` | [API]: 400/409.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_120 | SEED-B10 | `odometerStart:0` | [API]: 200 (CHECK `>=0`) hoặc cảnh báo `[?]`.<br>[DB]: INSERT với `OdometerStart=0`. | Boundary |
| IT_B10_121 | SEED-B10 | `vehicleId:V3` (`DISCONTINUED`) | [API]: 400/409.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_122 | SEED-B10 | `vehicleId:999999` | [API]: 400/404 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_123 | SEED-B10 | `purpose` dài 301 ký tự | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B10_124 | SEED-B10 | `driverName` dài 101 ký tự | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B10_125 | SEED-B10 | `dispatchNoteId:999999` | [API]: 400/404/409; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_126 | SEED-B10 | Thiếu `tripDate` (bind thành `0001-01-01`) | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B10_127 | Chuyến T1 của V1 `STARTED`, `OdometerStart=5000` | `POST /api/v1/accountant/vehicle-trips/{T1}/complete` `{odometerEnd:5100, fuelLiters:9, fuelCost:200000}` | [API]: 200.<br>[DB]: `Status='COMPLETED'`, `OdometerEnd=5100`, `FuelLiters=9.00`, `FuelCost=200000.00`, `FuelOverNormWarning=0` (9 ≤ 10 L/100km). | Normal |
| IT_B10_128 | T1 `STARTED`, start 5000 | Complete `{odometerEnd:5100, fuelLiters:15}` | [API]: 200.<br>[DB]: `FuelOverNormWarning=1` (15 > 10 L/100km). | Boundary |
| IT_B10_129 | T1 `STARTED`, start 5000 | `odometerEnd:5000` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION` (CHECK `> Start`).<br>[DB]: Vẫn `STARTED`. | Boundary |
| IT_B10_130 | T1 `STARTED`, start 5000 | `odometerEnd:5001` | [API]: 200.<br>[DB]: `COMPLETED`. | Boundary |
| IT_B10_131 | T1 `STARTED` | `odometerEnd:4999` | [API]: 400/409.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_132 | T1 `STARTED` | `fuelLiters:-1` | [API]: 400/409.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_133 | T1 `STARTED` | `fuelCost:-1` | [API]: 400/409.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_134 | T1 `STARTED` | `fuelLiters:10000000` (vượt `decimal(8,2)`) | [API]: 400; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B10_135 | T1 `STARTED` | `fuelCost:1e17` (vượt `decimal(18,2)`) | [API]: 400; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B10_136 | T1 đã `COMPLETED` | Complete lại | [API]: 409.<br>[DB]: `OdometerEnd` không đổi. | Abnormal |
| IT_B10_137 | T1 `STARTED` | Bắn đồng thời 2 request complete | [API]: Đúng 1 request trả 200, request kia 409; không trả 500.<br>[DB]: `OdometerEnd` theo đúng request thành công. | Boundary |
| IT_B10_138 | V2 kết thúc chuyến trước ở 1100 | Mở chuyến V2 với `odometerStart:1250` rồi complete | [API]: 200.<br>[DB]: `KmGapWarning=1` (hở 150 km so với chuyến trước `[?]`). | Boundary |
| IT_B10_139 | Có chuyến có cảnh báo và không cảnh báo | `GET /api/v1/accountant/vehicle-trips?warningsOnly=true&vehicleId=V2` | [API]: 200; chỉ chuyến có `KmGapWarning=1` hoặc `FuelOverNormWarning=1`.<br>[DB]: Không đổi. | Normal |
| IT_B10_140 | Token `acc` | `GET .../vehicle-trips?fromDate=2026-12-31&toDate=2026-12-01` | [API]: 400 `[?]`; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B10_141 | T1 tồn tại | `GET /api/v1/accountant/vehicle-trips/{T1}` | [API]: 200; `driverName` khác null (ghép tên nhân viên nếu dùng `DriverEmployeeId`).<br>[DB]: Không đổi. | Normal |
| IT_B10_142 | Token `wk` | `POST /api/v1/accountant/vehicle-trips` | [API]: 403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B10_143 | Token `adm` | `GET /api/v1/accountant/vehicle-trips` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_144 | V1 có chuyến `STARTED`, V2 không; token `adm` | `GET /api/v1/admin/vehicles?running=true` | [API]: 200; chỉ V1 với `isRunning=true`, `openTripCount=1`, `currentTripId`, `odometerStart`, `driverName`, `dispatchCode` khớp `VehicleTrip`.<br>[DB]: Không đổi. | Normal |
| IT_B10_145 | Như 144 | `GET /api/v1/admin/vehicles?running=false` | [API]: 200; V2, V3 với `isRunning=false`.<br>[DB]: Không đổi. | Normal |
| IT_B10_146 | Như 144; token `wk` | `GET /api/v1/warehouse-keeper/vehicles/available` | [API]: 200; chỉ V2 (`ACTIVE` và không có chuyến `STARTED`).<br>[DB]: Không đổi. | Normal |
| IT_B10_147 | Token `mgr` | `GET /api/v1/admin/vehicles` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_148 | Token `acc` | `GET /api/v1/admin/vehicles` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_149 | Token `adm` | `GET /api/v1/warehouse-keeper/vehicles/available` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_150 | Không có token | `GET /api/v1/qa-qc/fg-handovers` | [API]: 401.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_151 | Không có token | `POST /api/v1/accountant/dispatch-notes/{DN1}/confirm-delivery` | [API]: 401.<br>[DB]: Không đổi. | Abnormal |
| IT_B10_152 | Kết nối DB trực tiếp | INSERT `DispatchNote` với `Status='IN_DELIVERY'` nhưng `DispatchedBy IS NULL` | [API]: —<br>[DB]: Vi phạm CHECK; không có dòng mới. | Abnormal |
