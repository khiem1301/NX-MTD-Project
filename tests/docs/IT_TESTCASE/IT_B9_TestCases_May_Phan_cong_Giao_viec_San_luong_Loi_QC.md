## BATCH 9 — May_Phan_cong_Giao_viec_San_luong_Loi_QC

**Seed dùng chung (SEED-B9).** Seed theo chuỗi bắt buộc ở Mục 4.3: tổ SEWING → `OrderLineTeam` → phiếu cấp BTP đã `RECEIVED` → `WorkAllocation` `CONFIRMED` → `OutputRecord` (cần `PieceRate` đã duyệt).

- Đơn và mã hàng:
  - Đơn `O1` (`IN_PRODUCTION`): dòng `OL1`, mã hàng `P1`.
  - Đơn `O2`: đã chia cho tổ TS, chưa có phân công.
  - Đơn `O3`: không chia cho TS.
- Công đoạn: `OP1`, `OP2` của P1 (`ACTIVE`, có `PieceRate` `APPROVED` đang hiệu lực); `OP4` của P1 không có đơn giá đã duyệt; `OP3` thuộc mã hàng khác P2.
- Tổ:
  - `TS` (SEWING): `OrderLineTeam(OL1→TS)`, đã nhận BTP OL1 = 100 bộ qua phiếu cấp `RECEIVED`.
  - `TS2` (SEWING): tổ khác.
  - `TC` (CUTTING).
- Tài khoản:
  - Tổ TS: `tl_s` (TeamLeader), `dep_s` (TeamDeputy), `w1`, `w2` (Worker, có chấm công hôm nay), `qa` (QaQc).
  - Tổ TS2: `tl_s2` (TeamLeader), `w3` (Worker), `qa2` (QaQc).
  - Tổ TC: `tl_c` (TeamLeader).
  - Không thuộc tổ: `mgr` (Manager), `adm` (Admin).
- Kỳ kế toán: tháng hiện tại `OPEN`; tháng `2026-10` `LOCKED`.
- `RowVer` gửi dạng base64.

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| IT_B9_001 | SEED-B9; token `tl_s` | `POST /api/v1/team-leader/operation-assignments` `{orderId:O1, operationId:OP1, workerId:w1}` | [API]: 200, `success=true`.<br>[DB]: 1 dòng `OperationAssignment` với `SewingTeamId=TS`, `OrderId=O1`, `OperationId=OP1`, `WorkerId=w1`, `ValidFrom`=hôm nay, `ValidTo IS NULL`, `AssignedAt` khác null. | Normal |
| IT_B9_002 | Đã chạy 001 | Gửi lại body như 001 | [API]: 409 `COMMON_DUPLICATE` hoặc 400; không trả 500.<br>[DB]: Vẫn đúng 1 dòng đang hiệu lực (`ValidTo IS NULL`). | Abnormal |
| IT_B9_003 | SEED-B9 | `{orderId:O1, operationId:OP1, workerId:w3}` (w3 thuộc TS2) | [API]: 400/403; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_004 | SEED-B9 | `{orderId:O1, operationId:OP3, workerId:w1}` (OP3 không thuộc mã hàng của O1) | [API]: 400 hoặc 409 `COMMON_DB_RULE` (`trg_OperationAssignment_Check`).<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_005 | SEED-B9 | `{orderId:O1, operationId:999999, workerId:w1}` | [API]: 400/404 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_006 | SEED-B9 | `{orderId:O3, operationId:OP1, workerId:w1}` (O3 không chia cho TS) | [API]: 400/403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_007 | SEED-B9 | `{orderId:O1, operationId:OP1, workerId:<id của mgr>}` (không phải Worker) | [API]: 400.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_008 | SEED-B9; token `tl_s` | `POST .../operation-assignments/bulk` `{orderId:O1, workerId:w2, operationIds:[OP1, OP2]}` | [API]: 200.<br>[DB]: 2 dòng `OperationAssignment` cho w2, đều có `ValidTo IS NULL`. | Normal |
| IT_B9_009 | SEED-B9 | Bulk `{orderId:O1, workerId:w2, operationIds:[OP1, OP3]}` (OP3 sai) | [API]: 400/409.<br>[DB]: All-or-nothing: không INSERT cả OP1. | Abnormal |
| IT_B9_010 | SEED-B9 | Bulk với `operationIds:[]` | [API]: 400.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_011 | SEED-B9 | Bulk `operationIds:[OP1, OP1]` | [API]: 400, hoặc 200 khử trùng `[?]`; không trả 500.<br>[DB]: Tối đa 1 dòng OP1 cho w2 đang hiệu lực. | Boundary |
| IT_B9_012 | Phân công A1 (OP1→w1) từ 001; token `tl_s` | `POST .../operation-assignments/{A1}/replace` `{newWorkerId:w2}` | [API]: 200.<br>[DB]: A1 có `ValidTo` khác null (hôm nay hoặc ngày trước `[?]`); INSERT dòng mới OP1→w2 với `ValidTo IS NULL`; CHECK `ValidTo>=ValidFrom` thỏa. | Normal |
| IT_B9_013 | A1 đang hiệu lực | Replace A1 với `{newWorkerId:w1}` (trùng người cũ) | [API]: 400/409; không trả 500.<br>[DB]: A1 không đổi; không có dòng mới. | Abnormal |
| IT_B9_014 | Phân công A9 của tổ TS2; token `tl_s` | `POST .../operation-assignments/{A9}/replace` `{newWorkerId:w1}` | [API]: 403/404; không lộ dữ liệu.<br>[DB]: A9 không đổi. | Abnormal |
| IT_B9_015 | A1 tạo từ hôm qua, đang hiệu lực | `POST .../operation-assignments/{A1}/close` | [API]: 200.<br>[DB]: A1 có `ValidTo` khác null. | Normal |
| IT_B9_016 | A1 tạo hôm nay | `POST .../{A1}/close` | [API]: 200.<br>[DB]: A1 bị xóa, hoặc có `ValidTo`=hôm nay `[?]`; không vi phạm CHECK `ValidTo>=ValidFrom`. | Boundary |
| IT_B9_017 | A1 đã đóng | Gọi close lại | [API]: 409/400.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_018 | A9 thuộc TS2; token `tl_s` | `POST .../{A9}/close` | [API]: 403/404.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_019 | O1 có 3 phân công đang hiệu lực; O2 chưa có | `POST .../operation-assignments/copy` `{fromOrderId:O1, toOrderId:O2}` | [API]: 200.<br>[DB]: INSERT 3 `OperationAssignment` cho O2 với cùng worker/công đoạn (công đoạn được ánh xạ theo mã hàng `[?]`). | Normal |
| IT_B9_020 | O2 đã có sẵn 1 phân công trùng với O1 | Copy O1 → O2 | [API]: 200 (bỏ qua dòng trùng) hoặc 409; không trả 500.<br>[DB]: Không có 2 dòng hiệu lực trùng khóa unique filtered. | Boundary |
| IT_B9_021 | SEED-B9 | Copy `{fromOrderId:O1, toOrderId:O3}` (O3 không thuộc TS) | [API]: 400/403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_022 | Có phân công của TS và TS2 cho O1; token `tl_s` | `GET /api/v1/team-leader/operation-assignments?orderId=O1` | [API]: 200; chỉ có phân công của TS.<br>[DB]: Không đổi. | Normal |
| IT_B9_023 | Token `tl_s` | `GET .../operation-assignments/operations?orderId=O1` | [API]: 200; danh sách công đoạn `ACTIVE` của P1.<br>[DB]: Không đổi. | Normal |
| IT_B9_024 | Token `tl_s` | `GET .../operation-assignments` (không có `orderId`) | [API]: 400, hoặc 200 rỗng với `orderId=0` `[?]`; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B9_025 | SEED-B9 | Bắn đồng thời 2 request như 001 | [API]: 1 request trả 200, request kia 409 `COMMON_DUPLICATE`; không trả 500.<br>[DB]: Đúng 1 dòng hiệu lực. | Boundary |
| IT_B9_026 | Token `tl_c` (TeamLeader tổ cắt) | `POST .../operation-assignments` như 001 | [API]: 400/403 (không phải tổ may; prefix không có filter loại tổ `[?]`); không trả 500.<br>[DB]: Không INSERT. | Boundary |
| IT_B9_027 | Token `dep_s` (TeamDeputy) | Như 001 với `workerId:w2` | [API]: 200 (role TeamDeputy được phép).<br>[DB]: `SewingTeamId=TS`. | Normal |
| IT_B9_028 | Token `adm` | `POST /api/v1/team-leader/operation-assignments` | [API]: 403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_029 | Token `mgr` | `GET /api/v1/team-leader/operation-assignments?orderId=O1` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_030 | Token `w1` | `POST /api/v1/team-leader/operation-assignments` | [API]: 403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_031 | Không có token | `GET /api/v1/team-leader/operation-assignments?orderId=O1` | [API]: 401.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_032 | SEED-B9; token `tl_s` | `POST /api/v1/team-leader/work-allocations` `{movementType:"HANDOVER", workerId:w1, orderLineId:OL1, operationId:OP1, quantity:30}` | [API]: 200.<br>[DB]: `WorkAllocation` có `MovementType='HANDOVER'`, `Status='PENDING'`, `Quantity=30`, `SewingTeamId=TS`, `WorkDate`=hôm nay (giờ VN), `ConfirmedQty IS NULL`, `ConfirmMode` khác null (giá trị `[?]`). | Normal |
| IT_B9_033 | TS đã nhận 100 bộ; đã giao 70 | HANDOVER `quantity:30` (tổng = 100) | [API]: 200.<br>[DB]: Thêm dòng; tổng giao = 100. | Boundary |
| IT_B9_034 | TS đã nhận 100 bộ; đã giao 100 | HANDOVER `quantity:1` | [API]: 409 `COMMON_DB_RULE` (`trg_WorkAllocation_Check` THROW 50050) hoặc 400; không trả 500.<br>[DB]: Không INSERT. | Boundary |
| IT_B9_035 | SEED-B9 | HANDOVER `quantity:0` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`.<br>[DB]: Không INSERT. | Boundary |
| IT_B9_036 | SEED-B9 | HANDOVER `quantity:-5` | [API]: 400/409.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_037 | w1 có 30 đã giao `CONFIRMED` | `{movementType:"RETRIEVAL", workerId:w1, orderLineId:OL1, operationId:OP1, quantity:10}` (không có `retrievalReason`) | [API]: 400/409.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_038 | Như 037 | Như 037 với `retrievalReason:"WORKER_ABSENT"` | [API]: 200.<br>[DB]: Dòng `RETRIEVAL` có `RetrievalReason='WORKER_ABSENT'`, `Status='PENDING'`. | Normal |
| IT_B9_039 | Như 037 | `retrievalReason:"FOO"` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_040 | Như 037 | `retrievalReason:"WorkerAbsent"` (PascalCase) | [API]: 400, hoặc 200 nếu service chuẩn hóa `[?]`.<br>[DB]: Nếu 200 thì lưu `'WORKER_ABSENT'`. | Boundary |
| IT_B9_041 | w1 mới được giao 30 | RETRIEVAL `quantity:31` kèm lý do | [API]: 400/409 (thu hồi vượt số đã giao `[?]`).<br>[DB]: Không INSERT. | Boundary |
| IT_B9_042 | SEED-B9 | `movementType:"handover"` (chữ thường) | [API]: 400 `[?]`; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_043 | SEED-B9 | `movementType:"MOVE"` | [API]: 400/409.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_044 | SEED-B9 | HANDOVER cho `workerId:w3` (tổ TS2) | [API]: 400/403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_045 | OL2 không chia cho TS | HANDOVER với `orderLineId:OL2` | [API]: 400/403/409.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_046 | SEED-B9 | HANDOVER với `operationId:OP3` (mã hàng khác) | [API]: 400/409.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_047 | TS nhận 100, đã giao 40 | Bắn đồng thời 2 HANDOVER, mỗi cái `quantity:40` | [API]: Cả hai trả 200 (tổng 120 > 100 thì 1 request phải 409 `COMMON_DB_RULE`); không trả 500.<br>[DB]: Tổng `Quantity` HANDOVER ≤ 100. | Boundary |
| IT_B9_048 | Có phiếu giao hôm nay; token `tl_s` | `GET /api/v1/team-leader/work-allocations/daily?workDate=<hôm nay>&orderId=O1` | [API]: 200; mỗi (worker, dòng đơn, công đoạn) có tổng số đã giao trong ngày.<br>[DB]: Không đổi. | Normal |
| IT_B9_049 | Token `tl_s` | `GET .../work-allocations/daily?orderId=O1` (thiếu `workDate`) | [API]: 400; không trả dữ liệu ngày `0001-01-01`, không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B9_050 | w1/OL1/OP1 hôm nay đã giao 30 | `PUT /api/v1/team-leader/work-allocations/daily` `{workDate:<hôm nay>, items:[{workerId:w1, orderLineId:OL1, operationId:OP1, quantity:40}]}` | [API]: 200.<br>[DB]: Thêm HANDOVER 10 (hoặc sửa phiếu chờ `[?]`); tổng ngày = 40. | Normal |
| IT_B9_051 | Như 050 | `quantity:20`, không có `reason` | [API]: 400 (hạ số bắt buộc lý do).<br>[DB]: Không đổi. | Abnormal |
| IT_B9_052 | Như 050 | `quantity:20`, `reason:"Đổi công đoạn"` | [API]: 200.<br>[DB]: INSERT RETRIEVAL 10 với `RetrievalReason='ADJUSTED'` `[?]`, hoặc giảm phiếu chờ; tổng ngày = 20. | Normal |
| IT_B9_053 | Như 050 | `quantity:0`, `reason:"Bỏ"` | [API]: 200.<br>[DB]: Tổng ngày = 0 (thu hồi hết hoặc xóa phiếu chờ `[?]`). | Boundary |
| IT_B9_054 | SEED-B9 | Items có 2 dòng: dòng 1 hợp lệ, dòng 2 `workerId:w3` | [API]: 400/403.<br>[DB]: Rollback: dòng 1 cũng không ghi. | Abnormal |
| IT_B9_055 | TS còn 10 bộ chưa giao | Items: dòng 1 tăng 5, dòng 2 tăng 20 (vượt) | [API]: 409 `COMMON_DB_RULE`/400.<br>[DB]: Rollback toàn bộ, kể cả dòng 1. | Abnormal |
| IT_B9_056 | Có giao, thu hồi, sản lượng; token `tl_s` | `GET .../work-allocations/board?orderId=O1` | [API]: 200; số liệu từng ô khớp `vw_OperationAllocationProgress`.<br>[DB]: Không đổi. | Normal |
| IT_B9_057 | Phiếu giao TS và TS2; token `tl_s` | `GET .../work-allocations?status=PENDING&movementType=HANDOVER&workerId=w1&orderId=O1` | [API]: 200; chỉ phiếu của TS khớp đủ bộ lọc.<br>[DB]: Không đổi. | Normal |
| IT_B9_058 | Token `tl_s` | `GET .../work-allocations?workerId=w3` | [API]: 200 rỗng hoặc 403; không có phiếu của TS2.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_059 | Token `tl_s` | `GET .../work-allocations/workers` | [API]: 200; chỉ worker của TS.<br>[DB]: Không đổi. | Normal |
| IT_B9_060 | Phiếu WA1 (`PENDING`, 30) của w1; token `tl_s` | `POST .../work-allocations/{WA1}/confirm-on-behalf` `{onBehalfReason:"w1 không có điện thoại"}` | [API]: 200.<br>[DB]: `Status='CONFIRMED'`, `ConfirmMode='ON_BEHALF'`, `OnBehalfReason` đúng, `ConfirmedQty=30`, `ConfirmedAt` khác null. | Normal |
| IT_B9_061 | WA1 `PENDING` | Confirm-on-behalf với `{onBehalfReason:""}` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`.<br>[DB]: Vẫn `PENDING`. | Abnormal |
| IT_B9_062 | WA1 `PENDING` | `onBehalfReason` dài 500 ký tự | [API]: 200.<br>[DB]: Lưu đủ 500 ký tự. | Boundary |
| IT_B9_063 | WA1 `PENDING` | `onBehalfReason` dài 501 ký tự | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B9_064 | w1 có 3 phiếu `PENDING` | `POST .../work-allocations/workers/{w1}/confirm-on-behalf` `{onBehalfReason:"Xác nhận hộ cuối ca"}` | [API]: 200.<br>[DB]: Cả 3 phiếu `CONFIRMED` với `ConfirmMode='ON_BEHALF'`. | Normal |
| IT_B9_065 | Phiếu WA9 của TS2; token `tl_s` | `POST .../work-allocations/{WA9}/confirm-on-behalf` | [API]: 403/404.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_066 | Token `tl_s` | `POST .../work-allocations/workers/{w3}/confirm-on-behalf` | [API]: 403/404.<br>[DB]: Phiếu của w3 không đổi. | Abnormal |
| IT_B9_067 | WA1 đã `CONFIRMED` | Confirm-on-behalf WA1 | [API]: 409.<br>[DB]: `ConfirmMode`, `ConfirmedAt` không đổi. | Abnormal |
| IT_B9_068 | Có phiếu của w1, w2; token `w1` | `GET /api/v1/worker/work-allocations` | [API]: 200; chỉ phiếu của w1.<br>[DB]: Không đổi. | Normal |
| IT_B9_069 | Token `w1` | `GET /api/v1/worker/work-allocations?workerId=w2` | [API]: 200; vẫn chỉ phiếu của w1 (tham số bị bỏ qua).<br>[DB]: Không đổi. | Abnormal |
| IT_B9_070 | WA1 `PENDING` của w1; token `w1` | `POST /api/v1/worker/work-allocations/{WA1}/confirm` | [API]: 200.<br>[DB]: `Status='CONFIRMED'`, `ConfirmMode='WORKER'`, `ConfirmedQty=30`, `ConfirmedAt` khác null. | Normal |
| IT_B9_071 | WA2 `PENDING` của w2; token `w1` | `POST .../worker/work-allocations/{WA2}/confirm` | [API]: 403/404.<br>[DB]: WA2 vẫn `PENDING`. | Abnormal |
| IT_B9_072 | WA1, WA3 `PENDING` của w1 | `POST .../worker/work-allocations/confirm-batch` `{workAllocationIds:[WA1, WA3]}` | [API]: 200.<br>[DB]: Cả hai `CONFIRMED`, `ConfirmMode='WORKER'`. | Normal |
| IT_B9_073 | WA1 (của w1), WA2 (của w2) | Confirm-batch `[WA1, WA2]` bằng token `w1` | [API]: 403/404/400.<br>[DB]: All-or-nothing: WA1 vẫn `PENDING`. | Abnormal |
| IT_B9_074 | WA1 `PENDING`, WA4 đã `CONFIRMED` | Confirm-batch `[WA1, WA4]` | [API]: 409/400.<br>[DB]: WA1 vẫn `PENDING`. | Abnormal |
| IT_B9_075 | Token `w1` | Confirm-batch `{workAllocationIds:[]}` | [API]: 400.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_076 | WA1 `PENDING` | `POST .../worker/work-allocations/{WA1}/reject` `{reason:"Không nhận đủ bộ"}` | [API]: 200.<br>[DB]: `Status='REJECTED'`, `RejectReason` đúng. | Normal |
| IT_B9_077 | WA1 `PENDING` | Reject với `{reason:""}` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`.<br>[DB]: Vẫn `PENDING`. | Abnormal |
| IT_B9_078 | WA1 `PENDING` | Reject với `reason` dài 501 ký tự | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B9_079 | WA1 đã `CONFIRMED` | Reject WA1 | [API]: 409.<br>[DB]: Vẫn `CONFIRMED`. | Abnormal |
| IT_B9_080 | WA1 `PENDING` | Đồng thời `w1` confirm và `tl_s` confirm-on-behalf | [API]: Đúng 1 request trả 200, request kia 409; không trả 500.<br>[DB]: Chỉ một `ConfirmMode` (`WORKER` hoặc `ON_BEHALF`); `ConfirmedAt` ghi một lần. | Boundary |
| IT_B9_081 | Token `tl_s` | `POST /api/v1/worker/work-allocations/{WA1}/confirm` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_082 | WA5 `PENDING`, `CreatedAt` lùi 61 phút (`AllocationAutoConfirmWindow`=60) | `GET /api/v1/worker/work-allocations` bằng token `w1` | [API]: 200; WA5 hiển thị `CONFIRMED` `[?]`.<br>[DB]: WA5 `Status='CONFIRMED'`, `ConfirmMode='SYSTEM'` nếu GET tự xác nhận `[?]`. | Boundary |
| IT_B9_083 | WA6 `PENDING`, `CreatedAt` lùi 59 phút | GET như 082 | [API]: WA6 vẫn `PENDING`.<br>[DB]: Không đổi. | Boundary |
| IT_B9_084 | w1 nhận xác nhận 30, sản lượng 20; token `tl_s` | `GET /api/v1/team-leader/piece-holdings?orderId=O1` | [API]: 200; w1/OP1 còn giữ 10, khớp `vw_WorkerOutputCap` trừ sản lượng `[?]`.<br>[DB]: Không đổi. | Normal |
| IT_B9_085 | w1 nhận xác nhận 30 (OP1); token `tl_s` | `POST /api/v1/team-leader/output-records` `{workDate:<hôm nay>, shiftCode:"MORNING", orderLineId:OL1, rows:[{operationId:OP1, workerId:w1, quantity:20}], transferExcess:false}` | [API]: 200.<br>[DB]: `OutputRecord` có `SewingTeamId=TS`, `Quantity=20`, `PieceRateId`=đơn giá đã duyệt của OP1, `Status='SAVED'`, `EditDeadline`=hết ngày làm việc kế tiếp, `IsOutsideAssignment=0`, `NoAttendanceWarning=0`. | Normal |
| IT_B9_086 | Như 085 | `quantity:30` (bằng trần) | [API]: 200.<br>[DB]: `Quantity=30`. | Boundary |
| IT_B9_087 | Như 085 | `quantity:31` (vượt trần `vw_WorkerOutputCap`), `transferExcess:false` | [API]: 400 hoặc 409 `COMMON_DB_RULE`; không trả 500.<br>[DB]: Không INSERT. | Boundary |
| IT_B9_088 | Như 085; w2 còn giữ OP1 | `quantity:31`, `transferExcess:true` | [API]: 200 `[?]`.<br>[DB]: `OutputRecord` 31; INSERT `WorkAllocation` chuyển phần dư `[?]`; tổng giao không vượt số bộ đã nhận. | Boundary |
| IT_B9_089 | Đã có R1 từ 085 (RowVer V1) | Lưu lại cùng khóa với `rows:[{operationId:OP1, workerId:w1, quantity:25, rowVer:V1}]` | [API]: 200.<br>[DB]: R1 `Quantity=25`, `UpdatedAt` khác null, `RowVer` đổi; không có dòng trùng (UNIQUE 6 cột). | Normal |
| IT_B9_090 | Như 089 | `quantity:0`, `rowVer:<mới>` | [API]: 200.<br>[DB]: R1 bị xóa. | Boundary |
| IT_B9_091 | R1 đã sửa, `RowVer` hiện tại khác V1 | Lưu với `rowVer:V1` | [API]: 409 `COMMON_CONCURRENCY_CONFLICT`.<br>[DB]: Giá trị R1 không đổi. | Abnormal |
| IT_B9_092 | R1 tồn tại | Lưu cùng khóa nhưng không có `rowVer` | [API]: 409 `COMMON_DUPLICATE`/`COMMON_CONCURRENCY_CONFLICT`, hoặc 200 ghi đè `[?]`; không trả 500.<br>[DB]: Vẫn đúng 1 dòng. | Boundary |
| IT_B9_093 | SEED-B9 | `shiftCode:"ALL"` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION` (ALL chỉ dùng để xem).<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_094 | SEED-B9 | `shiftCode:"morning"` | [API]: 400 `[?]`; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_095 | w1 được giao OP4 (không có đơn giá đã duyệt) | Lưu sản lượng OP4 | [API]: 400/409 (`PieceRateId` NN); không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_096 | w2 không có chấm công hôm nay; đã nhận giao OP1 | Lưu sản lượng cho w2 | [API]: 200.<br>[DB]: `NoAttendanceWarning=1`. | Boundary |
| IT_B9_097 | w1 đã nhận giao OP2 nhưng không có `OperationAssignment` OP2 | Lưu sản lượng w1 OP2 | [API]: 200.<br>[DB]: `IsOutsideAssignment=1`. | Boundary |
| IT_B9_098 | R1 có `EditDeadline` đã qua (seed lùi) | Sửa R1, không có `reason` | [API]: 400/409.<br>[DB]: R1 không đổi. | Boundary |
| IT_B9_099 | Như 098 | Sửa R1 với `reason:"Bổ sung số liệu"` | [API]: 200 hoặc 409 tùy quy tắc sau hạn `[?]`.<br>[DB]: Nếu 200 thì `Quantity` mới và ghi `AuditLog` `[?]`. | Boundary |
| IT_B9_100 | SEED-B9; token `tl_s` | Body như 085 + `sewingTeamId:TS2` | [API]: 200.<br>[DB]: `OutputRecord.SewingTeamId=TS` (controller ép null, service lấy tổ của TL). | Abnormal |
| IT_B9_101 | Kỳ `2026-10` `LOCKED` | `workDate:"2026-10-15"` | [API]: 409 `COMMON_DB_RULE` (`trg_OutputRecord_PeriodLock`) hoặc mã nghiệp vụ `[?]`; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_102 | SEED-B9 | `rows`: dòng 1 hợp lệ (w1 OP1 10), dòng 2 vượt trần (w2 OP1 999) | [API]: 400/409.<br>[DB]: Rollback: dòng 1 không ghi. | Abnormal |
| IT_B9_103 | SEED-B9 | Thiếu `workDate` | [API]: 400.<br>[DB]: Không có `OutputRecord` ngày `0001-01-01`. | Boundary |
| IT_B9_104 | Chưa có dòng cùng khóa | Bắn đồng thời 2 request như 085 | [API]: Một request trả 200, request kia 409 `COMMON_DUPLICATE` hoặc 200 cập nhật `[?]`; không trả 500.<br>[DB]: Đúng 1 dòng theo UNIQUE 6 cột. | Boundary |
| IT_B9_105 | SEED-B9; token `mgr` | `POST /api/v1/manager/output-records` như 085 + `sewingTeamId:TS` | [API]: 200.<br>[DB]: `OutputRecord.SewingTeamId=TS`; INSERT `AuditLog`. | Normal |
| IT_B9_106 | Token `mgr` | Như 105 nhưng không có `sewingTeamId` | [API]: 400; không trả 500.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_107 | Có sản lượng; token `tl_s` | `GET /api/v1/team-leader/output-records/grid?workDate=<hôm nay>&shiftCode=MORNING&orderLineId=OL1&allDay=false` | [API]: 200; ô của w1/OP1 = 20, có `rowVer`.<br>[DB]: Không đổi. | Normal |
| IT_B9_108 | Token `mgr` | `GET /api/v1/manager/output-records/grid?workDate=<hôm nay>&orderLineId=OL1&allDay=true&sewingTeamId=TS` | [API]: 200; tổng sản lượng cả ngày của TS.<br>[DB]: Không đổi. | Normal |
| IT_B9_109 | Token `tl_s` | `GET .../output-records/grid?orderLineId=OL1` (thiếu `workDate`) | [API]: 400; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B9_110 | Token `adm` | `POST /api/v1/team-leader/output-records` | [API]: 403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_111 | Token `tl_s` | `POST /api/v1/manager/output-records` | [API]: 403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_112 | w1 có sản lượng OP1 20; token `tl_s` | `POST /api/v1/team-leader/defect-records` `{workDate:<hôm nay>, shiftCode:"MORNING", orderLineId:OL1, operationId:OP1, responsibleWorkerId:w1, defectType:"Rework", quantity:2, reasonCode:"SkippedStitch"}` | [API]: 200; có mã lỗi.<br>[DB]: `DefectRecord` có `DefectType='REWORK'`, `DefectReasonCode='SKIPPED_STITCH'`, `Status='RECORDED'`, `RecordedBy`=tl_s, `SewingTeamId=TS`, `PieceRateId` NULL hoặc không khóa, `EditDeadline`≈ +24 giờ; `DefectCode` unique. | Normal |
| IT_B9_113 | Như 112 | `defectType:"Scrap"`, `quantity:1`, `reasonCode:"Torn"` | [API]: 200.<br>[DB]: `DefectType='SCRAP'`, `PieceRateId` khác null (bắt buộc với SCRAP). | Normal |
| IT_B9_114 | Như 112 | `defectType:"OutputErr"`, `quantity:1`, `reasonCode:"WrongSize"` | [API]: 200.<br>[DB]: `DefectType='OUTPUT_ERR'`, `PieceRateId` khác null. | Normal |
| IT_B9_115 | Có QcBatch dương của TS/OL1 | `defectType:"QcLoss"`, `operationId:OP1`, `quantity:1`, `reasonCode:"Stained"` | [API]: 200.<br>[DB]: `DefectRecord.OperationId IS NULL` (DTO bỏ qua `operationId`); INSERT `QcBatch` âm với `DefectRecordId` = id lỗi, `FinishedQty=-1`. | Normal |
| IT_B9_116 | Như 112 | `reasonCode:"Other"`, không có `reasonNote` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_117 | Như 112 | `reasonCode:"Other"`, `reasonNote` dài 500 ký tự | [API]: 200.<br>[DB]: `ReasonNote` đủ 500 ký tự. | Boundary |
| IT_B9_118 | Như 112 | `reasonCode:"Other"`, `reasonNote` dài 501 ký tự | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B9_119 | Như 112 | `defectType:"REWORK"` (dạng HOA) | [API]: 400, hoặc 200 nếu service chấp nhận `[?]`; không trả 500.<br>[DB]: Nếu 200 thì lưu `'REWORK'`. | Boundary |
| IT_B9_120 | Như 112 | `defectType:"Broken"` | [API]: 400.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_121 | Như 112 | `quantity:0` | [API]: 400/409.<br>[DB]: Không INSERT. | Boundary |
| IT_B9_122 | w1 OP1 có sản lượng 20 | `GET /api/v1/team-leader/defect-records/limit?orderLineId=OL1&defectType=Scrap&operationId=OP1&responsibleWorkerId=w1&workDate=<hôm nay>` | [API]: 200; trả trần số lỗi còn được ghi `[?]`.<br>[DB]: Không đổi. | Normal |
| IT_B9_123 | Trần ở 122 = L | Tạo lỗi Scrap `quantity:L+1` | [API]: 400 hoặc 409 `COMMON_DB_RULE` (`trg_DefectRecord_Check`).<br>[DB]: Không INSERT. | Boundary |
| IT_B9_124 | Như 122 | Tạo lỗi Scrap `quantity:L` | [API]: 200.<br>[DB]: INSERT. | Boundary |
| IT_B9_125 | SEED-B9 | Lỗi với `responsibleWorkerId:w3` (TS2) | [API]: 400/403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_126 | Kỳ `2026-10` `LOCKED` | Lỗi với `workDate:"2026-10-15"` | [API]: 409 `COMMON_DB_RULE` (`trg_DefectRecord_PeriodLock`).<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_127 | Bắn đồng thời 5 request tạo lỗi hợp lệ | — | [API]: Mọi request trả 200, hoặc 409 `COMMON_DUPLICATE` nếu trùng mã; không trả 500.<br>[DB]: Mọi `DefectCode` khác nhau. | Boundary |
| IT_B9_128 | D1 (REWORK 2) trong 24 giờ, RowVer V1; token `tl_s` | `PUT /api/v1/team-leader/defect-records/{D1}` `{operationId:OP1, responsibleWorkerId:w1, defectType:"Rework", quantity:3, reasonCode:"CrookedSeam", rowVer:V1}` | [API]: 200.<br>[DB]: `Quantity=3`, `DefectReasonCode='CROOKED_SEAM'`, `UpdatedAt` khác null, `RowVer` đổi; INSERT `AuditLog`. | Normal |
| IT_B9_129 | D1 có `EditDeadline` đã qua | PUT như 128 bằng token `tl_s` | [API]: 409/400.<br>[DB]: Không đổi. | Boundary |
| IT_B9_130 | D1 có RowVer hiện tại ≠ V1 | PUT với `rowVer:V1` | [API]: 409 `COMMON_CONCURRENCY_CONFLICT`.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_131 | D1; token `mgr` | `PUT /api/v1/manager/defect-records/{D1}` không có `reason` | [API]: 400 (bắt buộc với Quản đốc).<br>[DB]: Không đổi. | Abnormal |
| IT_B9_132 | D1; token `mgr` | PUT có `reason:"Điều chỉnh theo biên bản"` | [API]: 200.<br>[DB]: Cập nhật; `AuditLog` có lý do. | Normal |
| IT_B9_133 | D1 là REWORK | PUT đổi `defectType:"QcLoss"` | [API]: 200 hoặc 400 `[?]`.<br>[DB]: Nếu 200 thì `OperationId IS NULL` và INSERT `QcBatch` âm; CHECK "OperationId NULL ⇔ QC_LOSS" thỏa. | Boundary |
| IT_B9_134 | D9 thuộc TS2; token `tl_s` | `PUT /api/v1/team-leader/defect-records/{D9}` | [API]: 403/404.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_135 | D1 `RECORDED` | `POST .../defect-records/{D1}/cancel` `{rowVer}` (không có `reason`) | [API]: 400 (bắt buộc với mọi vai trò).<br>[DB]: Vẫn `RECORDED`. | Abnormal |
| IT_B9_136 | D1 `RECORDED` | Cancel `{reason:"Ghi nhầm", rowVer}` | [API]: 200.<br>[DB]: `Status='CANCELLED'`; INSERT `AuditLog`. | Normal |
| IT_B9_137 | D2 (QC_LOSS) có `QcBatch` âm | Cancel D2 có lý do | [API]: 200.<br>[DB]: `DefectRecord` `CANCELLED`; `QcBatch` âm gắn D2 bị xóa `[?]`. | Normal |
| IT_B9_138 | D1 đã `CANCELLED` | Cancel lại | [API]: 409.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_139 | D9 thuộc TS2; token `tl_s` | Cancel D9 | [API]: 403/404.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_140 | Có lỗi của TS và TS2; token `tl_s` | `GET /api/v1/team-leader/defect-records?sewingTeamId=TS2` | [API]: 200; không có lỗi nào của TS2.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_141 | Có lỗi các trạng thái; token `mgr` | `GET /api/v1/manager/defect-records?sewingTeamId=TS2&status=Recorded&defectType=Scrap` | [API]: 200; khớp bộ lọc.<br>[DB]: Không đổi. | Normal |
| IT_B9_142 | Có lỗi QcLoss/OutputErr đã khóa | `GET .../defect-records?defectType=QcLoss` và `status=Locked` | [API]: 200 lọc đúng (comment DTO thiếu giá trị này) hoặc 400 `[?]`; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B9_143 | w1 có 2 lỗi, w2 có 1; token `w1` | `GET /api/v1/common/my-defects` | [API]: 200; chỉ 2 lỗi có `ResponsibleWorkerId=w1`.<br>[DB]: Không đổi. | Normal |
| IT_B9_144 | Như 143 | `GET .../common/my-defects?sewingTeamId=TS2` | [API]: 200; vẫn chỉ lỗi của w1.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_145 | Token `mgr` | `GET /api/v1/common/my-defects` | [API]: 200 (rỗng).<br>[DB]: Không đổi. | Boundary |
| IT_B9_146 | `qa` thuộc TS; OL1 đã có sản lượng công đoạn cuối | `POST /api/v1/qa-qc/qc-batches` `{workDate:<hôm nay>, shiftCode:"MORNING", batchTime:"09:30", orderLineId:OL1, finishedQty:15}` | [API]: 200.<br>[DB]: `QcBatch` có `SewingTeamId=TS` (theo tài khoản), `InspectorId`=qa, `FinishedQty=15`, `EditDeadline`=hết ca. | Normal |
| IT_B9_147 | Như 146 | Body thêm `sewingTeamId:TS2` | [API]: 200 vẫn ghi cho TS, hoặc 403 `[?]`.<br>[DB]: Không có `QcBatch` nào của TS2. | Abnormal |
| IT_B9_148 | Đã có QcBatch 146 | Tạo lại cùng `workDate`, `shiftCode`, `batchTime`, `orderLineId` | [API]: 409 `COMMON_DUPLICATE`.<br>[DB]: Vẫn 1 dòng. | Abnormal |
| IT_B9_149 | SEED-B9 | `finishedQty:0` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`.<br>[DB]: Không INSERT. | Boundary |
| IT_B9_150 | SEED-B9 | `finishedQty:-3` (không gắn lỗi) | [API]: 400/409.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_151 | Sản lượng công đoạn cuối = 15 | `finishedQty:16` | [API]: 400/409 (vượt hàng đã may xong `[?]`).<br>[DB]: Không INSERT. | Boundary |
| IT_B9_152 | SEED-B9 | Thiếu `batchTime` (bind thành `00:00`) | [API]: 400, hoặc 200 với `00:00` `[?]`; không trả 500.<br>[DB]: Khớp kỳ vọng đã khóa. | Boundary |
| IT_B9_153 | Kỳ `2026-10` `LOCKED` | `workDate:"2026-10-15"` | [API]: 409 `COMMON_DB_RULE` (`trg_QcBatch_PeriodLock`).<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_154 | QB1 (15) trong ca, RowVer V1; token `qa` | `PUT /api/v1/qa-qc/qc-batches/{QB1}` `{finishedQty:12, rowVer:V1}` | [API]: 200.<br>[DB]: `FinishedQty=12`, `UpdatedAt` khác null, `RowVer` đổi. | Normal |
| IT_B9_155 | QB1 có `EditDeadline` đã qua | PUT như 154 bằng token `qa` | [API]: 409/400.<br>[DB]: Không đổi. | Boundary |
| IT_B9_156 | QB1 có RowVer ≠ V1 | PUT với V1 | [API]: 409 `COMMON_CONCURRENCY_CONFLICT`.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_157 | QB1; token `mgr` | `PUT /api/v1/manager/qc-batches/{QB1}` `{finishedQty:10, reason:"Đếm lại", rowVer}` | [API]: 200.<br>[DB]: `FinishedQty=10`; INSERT `AuditLog`. | Normal |
| IT_B9_158 | QB9 thuộc TS2 (do qa2 tạo); token `qa` | `PUT /api/v1/qa-qc/qc-batches/{QB9}` | [API]: 403/404.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_159 | QB1; token `qa` | `POST /api/v1/qa-qc/qc-batches/{QB1}/delete` `{reason:"Ghi nhầm", rowVer}` | [API]: 200.<br>[DB]: Dòng QB1 bị xóa cứng. | Normal |
| IT_B9_160 | `QcBatch` âm gắn lỗi D2 (QC_LOSS) | Delete QcBatch âm | [API]: 400/409 (phải hủy lỗi `[?]`); không trả 500.<br>[DB]: Dòng vẫn còn. | Abnormal |
| IT_B9_161 | QB1 thuộc kỳ đã khóa (seed rồi khóa kỳ) | Delete QB1 | [API]: 409 `COMMON_DB_RULE`.<br>[DB]: Dòng vẫn còn. | Abnormal |
| IT_B9_162 | QB1; token `mgr` | `POST /api/v1/manager/qc-batches/{QB1}/delete` `{reason:"Trùng", rowVer}` | [API]: 200.<br>[DB]: Xóa QB1; INSERT `AuditLog`. | Normal |
| IT_B9_163 | QB1 tồn tại | Đồng thời `qa` delete và `mgr` PUT với cùng RowVer | [API]: Đúng 1 request thành công, request kia 409/404; không trả 500.<br>[DB]: Trạng thái cuối nhất quán (dòng đã xóa, hoặc đã sửa). | Boundary |
| IT_B9_164 | Có QcBatch TS và TS2; token `qa` | `GET /api/v1/qa-qc/qc-batches?workDate=<hôm nay>` | [API]: 200; chỉ phiếu của TS `[?]`.<br>[DB]: Không đổi. | Normal |
| IT_B9_165 | Token `qa` | `GET /api/v1/qa-qc/qc-batches/on-line?orderLineId=OL1` | [API]: 200; số liệu chuyền TS.<br>[DB]: Không đổi. | Normal |
| IT_B9_166 | Token `qa` | `GET .../qc-batches/on-line?orderLineId=OL1&sewingTeamId=TS2` | [API]: 403/404, hoặc 200 với dữ liệu TS `[?]`; không lộ số liệu TS2 nếu chính sách cấm.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_167 | Token `mgr` | `GET /api/v1/manager/qc-batches?sewingTeamId=TS2&orderLineId=OL1` | [API]: 200 lọc đúng.<br>[DB]: Không đổi. | Normal |
| IT_B9_168 | Token `adm` | `POST /api/v1/qa-qc/qc-batches` | [API]: 403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_169 | Token `qa` | `PUT /api/v1/manager/qc-batches/{QB1}` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_170 | Token `tl_s` | `POST /api/v1/qa-qc/qc-batches` | [API]: 403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_171 | Token `w1` | `POST /api/v1/team-leader/defect-records` | [API]: 403.<br>[DB]: Không INSERT. | Abnormal |
| IT_B9_172 | Không có token | `GET /api/v1/common/my-defects` | [API]: 401.<br>[DB]: Không đổi. | Abnormal |
| IT_B9_173 | Không có token | `POST /api/v1/worker/work-allocations/{WA1}/confirm` | [API]: 401.<br>[DB]: Không đổi. | Abnormal |
