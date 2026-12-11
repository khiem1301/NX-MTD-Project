## BATCH 12 — Thanh_toan_don_Luong_Chi_phi_thang

**Seed dùng chung (SEED-B12).** Tháng `2026-11` chỉ dùng cho Batch 12 vì thao tác `approve` sẽ khóa kỳ (xem Mục 4.1).

- **Tài khoản**
  - `acc`: Accountant
  - `adm`: Admin
  - `mgr`: Manager
  - `w1`: Worker, `AttendanceCode` 1001
  - `w2`: Worker, `AttendanceCode` 1002
  - `wk`: WarehouseKeeper
- **Đơn hàng**
  - `O1` (`DELIVERED`): tổng tiền gia công `OrderAmount` = Σ(SL × đơn giá CMT) = 10 000 000, `FinalAmount IS NULL`, RowVer `RV1`.
  - `O2` (`IN_PRODUCTION`).
  - `O3` (`DELIVERED`): đã có `OrderPayment` `OP9`.
- **Kỳ kế toán**
  - `AccountingPeriod` `2026-10` ở trạng thái `LOCKED`, có `Payroll` `APPROVED` `PR10` với phiếu lương của w1.
  - `2026-11` chưa có `AccountingPeriod`.
  - `w1` có `DailyTimesheet` và sản lượng tháng 12.
- **Hạ tầng test host**
  - Storage file dùng S3 giả lập hoặc cục bộ.
- **File mẫu `.xlsx` hợp lệ**
  - `PAYROLL_OK`: 2 dòng định danh theo 1001, 1002.
  - `COST_OK`: dòng `MEALS` FIXED, dòng `UTILITIES` FIXED, dòng `SCRAP` VARIABLE với `ProductCode` P1.
- **Mã lỗi**
  - File lỗi trả `400 ImportFileInvalid`.
  - Kỳ đã khóa trả `409` (MSG21).

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| IT_B12_001 | SEED-B12; token `acc` | `GET /api/v1/accountant/order-payments?state=NotSet&page=1&pageSize=20` | [API]: 200; có O1 với `state="NotSet"`; mọi phần tử khớp bộ lọc.<br>[DB]: Không đổi. | Normal |
| IT_B12_002 | SEED-B12 | `GET /api/v1/accountant/order-payments/{O1}` | [API]: 200; `orderAmount=10000000`, `finalAmount=null`, `payments=[]`, có `rowVer`; JSON **không có** `cmtUnitPrice` (GBR-02).<br>[DB]: Không đổi. | Normal |
| IT_B12_003 | SEED-B12 | `GET .../order-payments/999999` | [API]: 404.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_004 | SEED-B12 | `GET .../order-payments?state=Foo` | [API]: 400, hoặc 200 rỗng `[?]`; không trả 500.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_005 | O1 chưa có giá trị chốt | `PUT /api/v1/accountant/order-payments/{O1}/final-amount` `{amount:9500000, reason:"Trừ 500k hàng lỗi", rowVer:RV1}` | [API]: 200.<br>[DB]: `CustomerOrder.FinalAmount=9500000.00`, `FinalAmountReason` đúng, `FinalAmountSetAt` ≈ `fn_VnNow()`, `RowVer` đổi; INSERT `AuditLog`. | Normal |
| IT_B12_006 | O1 chưa có giá trị chốt | Như 005 nhưng không có `reason` | [API]: 400, hoặc 409 `COMMON_CONSTRAINT_VIOLATION` (`CK_CustomerOrder_Final` bắt lý do ngay lần đầu), hoặc 200 nếu service tự điền `[?]`; không trả 500.<br>[DB]: Nếu lỗi thì `FinalAmount IS NULL`; nếu 200 thì `FinalAmountReason` khác null. | Boundary |
| IT_B12_007 | O1 chưa có giá trị chốt | `{amount:-500000, reason:"Khách trả lại hàng", rowVer}` | [API]: 200 (cho phép âm).<br>[DB]: `FinalAmount=-500000.00`. | Boundary |
| IT_B12_008 | O1 chưa có giá trị chốt | `{amount:0, reason:"Bù trừ hết", rowVer}` | [API]: 200.<br>[DB]: `FinalAmount=0.00`. | Boundary |
| IT_B12_009 | Sau 005 (`SetAt` = now − 1 giờ) | `{amount:9600000, reason:"Điều chỉnh lại", rowVer:<mới>}` | [API]: 200.<br>[DB]: `FinalAmount=9600000.00`, `FinalAmountReason` mới; `FinalAmountSetAt` **không đổi**. | Normal |
| IT_B12_010 | Như 009 | `{amount:9600000, rowVer}` (không có `reason`) | [API]: 400.<br>[DB]: `FinalAmount` giữ 9500000. | Abnormal |
| IT_B12_011 | `FinalAmountSetAt` = now − 24 giờ 01 phút | Sửa có lý do | [API]: 409/400 (quá 24 giờ).<br>[DB]: Không đổi. | Boundary |
| IT_B12_012 | `FinalAmountSetAt` = now − 23 giờ 59 phút | Sửa có lý do | [API]: 200.<br>[DB]: Cập nhật. | Boundary |
| IT_B12_013 | O1, RowVer hiện tại ≠ RV1 | Final-amount với `rowVer:RV1` | [API]: 409 `COMMON_CONCURRENCY_CONFLICT`.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_014 | O1 chưa chốt | `reason` dài 500 ký tự | [API]: 200.<br>[DB]: Lưu đủ 500 ký tự. | Boundary |
| IT_B12_015 | O1 chưa chốt | `reason` dài 501 ký tự | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B12_016 | O1 chưa chốt | `amount:1e17` (vượt `decimal(18,2)`) | [API]: 400; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B12_017 | O2 `IN_PRODUCTION` | Final-amount cho O2 | [API]: 400/409 (đơn chưa giao xong `[?]`).<br>[DB]: Không đổi. | Abnormal |
| IT_B12_018 | O1 chưa chốt | Bắn đồng thời 2 request final-amount cùng `RV1` | [API]: Đúng 1 request trả 200, request kia 409; không trả 500.<br>[DB]: `FinalAmount` theo đúng request thành công; `FinalAmountSetAt` đặt một lần. | Boundary |
| IT_B12_019 | O1 đã chốt 9500000 | `POST /api/v1/accountant/order-payments/{O1}/payments` `{paymentDate:"2026-12-08", amount:5000000, paymentMethod:"BankTransfer", paymentNote:"Đợt 1", rowVer}` | [API]: 200.<br>[DB]: INSERT `OrderPayment` với `Amount=5000000.00`, `PaymentMethod='BANK_TRANSFER'`, `CreatedAt` khác null, `UpdatedAt IS NULL`, `EditReason IS NULL`; `CustomerOrder.RowVer` đổi; INSERT `AuditLog`. | Normal |
| IT_B12_020 | Sau 019 | `GET .../order-payments?state=Partial` | [API]: O1 có `state="Partial"`, `paidAmount=5000000`.<br>[DB]: Không đổi. | Normal |
| IT_B12_021 | Sau 019 | Thêm thanh toán 4500000 | [API]: 200; GET chi tiết có `state="Settled"`.<br>[DB]: 2 `OrderPayment`, Σ = 9500000. | Normal |
| IT_B12_022 | O1 chốt 9500000, đã trả 9500000 | Thêm thanh toán 1 | [API]: 400 (vượt giá trị chốt `[?]`), hoặc 200.<br>[DB]: Khớp kỳ vọng đã khóa; không trả 500. | Boundary |
| IT_B12_023 | O1 đã chốt | `amount:0` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION` (CHECK `<>0`).<br>[DB]: Không INSERT. | Boundary |
| IT_B12_024 | O1 đã chốt | `amount:-1000000, paymentNote:"Hoàn tiền"` | [API]: 200 (CHECK chỉ cấm 0), hoặc 400 `[?]`.<br>[DB]: Nếu 200 thì `Amount=-1000000.00`. | Boundary |
| IT_B12_025 | O1 đã chốt | `paymentMethod:"BANK_TRANSFER"` (dạng HOA) | [API]: 200, hoặc 400 `[?]`.<br>[DB]: Nếu 200 thì lưu `'BANK_TRANSFER'`. | Boundary |
| IT_B12_026 | O1 đã chốt | `paymentMethod:"Card"` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`.<br>[DB]: Không INSERT. | Abnormal |
| IT_B12_027 | O1 đã chốt | Thiếu `paymentDate` (bind thành `0001-01-01`) | [API]: 400.<br>[DB]: Không có `OrderPayment` ngày `0001-01-01`. | Boundary |
| IT_B12_028 | O1 đã chốt | `paymentNote` dài 501 ký tự | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B12_029 | O1, RowVer cũ | Thêm thanh toán với RowVer cũ | [API]: 409 `COMMON_CONCURRENCY_CONFLICT`.<br>[DB]: Không INSERT. | Abnormal |
| IT_B12_030 | O1 chưa chốt giá trị | Thêm thanh toán | [API]: 400/409 (chưa có giá trị chốt `[?]`), hoặc 200.<br>[DB]: Khớp kỳ vọng đã khóa. | Boundary |
| IT_B12_031 | O1 đã chốt | Bắn đồng thời 2 request thanh toán với cùng RowVer | [API]: Đúng 1 request trả 200, request kia 409; không trả 500.<br>[DB]: Đúng 1 `OrderPayment` mới. | Boundary |
| IT_B12_032 | Thanh toán `P1` của O1 tạo cách đây 1 giờ | `PUT /api/v1/accountant/order-payments/{O1}/payments/{P1}` `{paymentDate:"2026-12-08", amount:5200000, paymentMethod:"Cash", paymentNote:"Sửa", reason:"Nhập nhầm số", rowVer}` | [API]: 200.<br>[DB]: P1 có `Amount=5200000.00`, `PaymentMethod='CASH'`, `UpdatedAt` khác null, `EditReason` đúng (thỏa CHECK cùng có); INSERT `AuditLog`; `CustomerOrder.RowVer` đổi. | Normal |
| IT_B12_033 | Như 032 | PUT không có `reason` | [API]: 400.<br>[DB]: P1 không đổi; `UpdatedAt IS NULL`. | Abnormal |
| IT_B12_034 | P1 có `CreatedAt` = now − 24 giờ 01 phút | PUT có lý do | [API]: 409/400.<br>[DB]: Không đổi. | Boundary |
| IT_B12_035 | P1 có `CreatedAt` = now − 23 giờ 59 phút | PUT có lý do | [API]: 200.<br>[DB]: Cập nhật. | Boundary |
| IT_B12_036 | `OP9` thuộc O3 | `PUT /api/v1/accountant/order-payments/{O1}/payments/{OP9}` | [API]: 404/400 (thanh toán không thuộc đơn).<br>[DB]: OP9 không đổi. | Abnormal |
| IT_B12_037 | Như 032 | PUT với `amount:0` | [API]: 400/409.<br>[DB]: Không đổi. | Boundary |
| IT_B12_038 | Như 032; RowVer cũ | PUT với RowVer cũ | [API]: 409 `COMMON_CONCURRENCY_CONFLICT`.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_039 | P1 tồn tại | `DELETE /api/v1/accountant/order-payments/{O1}/payments/{P1}` | [API]: 404/405 (không có endpoint xóa).<br>[DB]: P1 vẫn còn. | Abnormal |
| IT_B12_040 | Token `adm` | `GET /api/v1/accountant/order-payments` | [API]: 403 (Admin không vào prefix accountant).<br>[DB]: Không đổi. | Abnormal |
| IT_B12_041 | Token `mgr` | `PUT /api/v1/accountant/order-payments/{O1}/final-amount` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_042 | Không có token | `GET /api/v1/accountant/order-payments` | [API]: 401.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_043 | Kỳ `2026-11` chưa có bảng lương; token `acc` | `GET /api/v1/accountant/payrolls?periodMonth=2026-11` | [API]: 200, `data=null`/rỗng, hoặc 404 `[?]`.<br>[DB]: Không INSERT `AccountingPeriod`. | Boundary |
| IT_B12_044 | w1, w2 có công và sản lượng tháng 11 | `GET /api/v1/accountant/payrolls/export?periodMonth=2026-11` | [API]: 200, `Content-Type` xlsx; số dòng và giá trị khớp `vw_PayrollExportData` cho 2026-11.<br>[DB]: Không đổi. | Normal |
| IT_B12_045 | Token `acc` | `GET .../payrolls/export?periodMonth=2026-13` | [API]: 400; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B12_046 | Token `acc`; file `PAYROLL_OK` | `POST /api/v1/accountant/payrolls/import/preview` (multipart `file`) | [API]: 200; 2 dòng `rowStatus="Valid"`.<br>[DB]: Không INSERT `Payroll`, `Payslip`, `Attachment`. | Normal |
| IT_B12_047 | Token `acc` | Preview không có phần `file` | [API]: 400 `ImportFileInvalid`.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_048 | Token `acc` | `file` 0 byte | [API]: 400 `ImportFileInvalid`.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_049 | Token `acc` | File `.xls` (hoặc `.csv`) | [API]: 400 `ImportFileInvalid`.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_050 | Token `acc` | File `.xlsx` 10 MB + 1 byte | [API]: 400 `ImportFileInvalid` (hoặc 413 từ giới hạn request `[?]`); không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B12_051 | Token `acc` | File `.xlsx` đúng 10 MB, nội dung hợp lệ | [API]: 200.<br>[DB]: Không đổi. | Boundary |
| IT_B12_052 | Token `acc` | File có đuôi `.xlsx` nhưng nội dung là PDF | [API]: 400 `ImportFileInvalid`.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_053 | Kỳ `2026-11` chưa có; token `acc` | `POST /api/v1/accountant/payrolls/import?periodMonth=2026-11` (file `PAYROLL_OK`) | [API]: 200.<br>[DB]: INSERT `AccountingPeriod('2026-11', StartDate=2026-11-01, EndDate=2026-11-30, Status='OPEN')` `[?]`; `Payroll(Status='DRAFT', PeriodId)`; 2 `Payslip` (w1, w2) với `NetPay` đúng; `PayslipItem` theo nhóm `ADDITION/DEDUCTION/INSURANCE/INFO`; `Attachment(OwnerType='PAYROLL', Purpose='IMPORT_FILE', IsCurrent=1, FileUrl)` khác null. | Normal |
| IT_B12_054 | Kỳ `2026-11` chưa có | File có dòng `AttendanceCode` 9999 (không có nhân viên) | [API]: 400 (lỗi dòng).<br>[DB]: Rollback: không có `Payroll`, `Payslip`, `Attachment`. | Abnormal |
| IT_B12_055 | Kỳ `2026-11` chưa có | File có 1001 xuất hiện hai lần | [API]: 400 hoặc 409 `COMMON_DUPLICATE` (`UQ (PayrollId, EmployeeId)`).<br>[DB]: Rollback toàn bộ. | Abnormal |
| IT_B12_056 | Kỳ `2026-11` chưa có | File 5 dòng, dòng 3 có ô tiền là chữ "abc" | [API]: 400.<br>[DB]: Rollback: dòng 1–2 cũng không được ghi. | Abnormal |
| IT_B12_057 | Kỳ `2026-11` chưa có | Một ô tiền `1e17` (vượt `decimal(18,2)`) | [API]: 400; không trả 500.<br>[DB]: Không INSERT. | Boundary |
| IT_B12_058 | Kỳ `2026-11` chưa có | File có tên khoản (`ItemName`) dài 101 ký tự | [API]: 400; không trả 500.<br>[DB]: Không INSERT. | Boundary |
| IT_B12_059 | `Payroll` 2026-11 ở `DRAFT` (sau 053) | Import lại file mới (w1 đổi `NetPay`) | [API]: 200.<br>[DB]: Vẫn 1 `Payroll` cho kỳ; `Payslip`/`PayslipItem` cũ bị thay; `Attachment` cũ có `IsCurrent=0`, bản mới `IsCurrent=1`. | Normal |
| IT_B12_060 | `Payroll` 2026-11 `PENDING_APPROVAL` | Import lại | [API]: 409.<br>[DB]: `Payslip` không đổi. | Abnormal |
| IT_B12_061 | Kỳ `2026-10` `LOCKED` (`PR10` `APPROVED`) | `POST .../payrolls/import?periodMonth=2026-10` | [API]: 409 (MSG21 tháng đã khóa).<br>[DB]: `PR10` và phiếu lương không đổi. | Abnormal |
| IT_B12_062 | Token `acc` | `POST .../payrolls/import?periodMonth=2026/11` | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B12_063 | Token `acc` | `POST .../payrolls/import` (thiếu `periodMonth`) | [API]: 400.<br>[DB]: Không INSERT. | Boundary |
| IT_B12_064 | Kỳ `2026-11` chưa có | Bắn đồng thời 2 request import cùng tháng | [API]: Một request trả 200, request kia 200 (lần nhập lại) hoặc 409 `COMMON_DUPLICATE`; không trả 500.<br>[DB]: Đúng 1 `AccountingPeriod` và đúng 1 `Payroll` cho 2026-11; không có `Payslip` trùng. | Boundary |
| IT_B12_065 | Sau 053 | `GET /api/v1/accountant/payrolls/{PR11}/file` | [API]: 200, trả đúng file `.xlsx` đã nhập (bản `IsCurrent=1`).<br>[DB]: Không đổi. | Normal |
| IT_B12_066 | Payroll không có file (seed thẳng) | `GET .../payrolls/{id}/file` | [API]: 404 JSON.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_067 | PR11 `DRAFT` | `POST /api/v1/accountant/payrolls/{PR11}/submit` | [API]: 200.<br>[DB]: `Status='PENDING_APPROVAL'`, `SubmittedAt` khác null. | Normal |
| IT_B12_068 | PR11 `PENDING_APPROVAL` | Submit lại | [API]: 409.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_069 | PR11 `PENDING_APPROVAL` | `POST .../payrolls/{PR11}/withdraw` | [API]: 200.<br>[DB]: `Status='DRAFT'`. | Normal |
| IT_B12_070 | PR10 `APPROVED` | Withdraw PR10 | [API]: 409.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_071 | PR11 `PENDING_APPROVAL`; token `adm` | `GET /api/v1/admin/payrolls?status=PendingApproval&page=1&pageSize=20` | [API]: 200; có PR11 với `totalAmount` = Σ `NetPay`, `hasImportedFile=true`.<br>[DB]: Không đổi. | Normal |
| IT_B12_072 | Như 071 | `GET /api/v1/admin/payrolls/{PR11}` | [API]: 200; `payslips[]` kèm `items[]` khớp `PayslipItem`.<br>[DB]: Không đổi. | Normal |
| IT_B12_073 | Token `adm` | `GET /api/v1/admin/payrolls?pageSize=1000` | [API]: 200 kẹp giới hạn, hoặc 400 `[?]` (không kế thừa `PageQuery`); không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B12_074 | PR11 `PENDING_APPROVAL` | `POST /api/v1/admin/payrolls/{PR11}/approve` | [API]: 200.<br>[DB]: `Payroll.Status='APPROVED'`, `ApprovedAt` khác null; `AccountingPeriod(2026-11)` có `Status='LOCKED'`, `LockedAt` khác null; INSERT `AuditLog`; `OutputRecord`/`DefectRecord`/`CuttingLay` tháng 11 chuyển `LOCKED` `[?]`; `Notification` `[?]`. | Normal |
| IT_B12_075 | Sau 074 (kỳ 11 đã khóa) | `POST /api/v1/accountant/attendance/adjustments` cho w1, `workDate:"2026-11-20"` | [API]: 409 `COMMON_DB_RULE` (`trg_AttendanceAdjustment_PeriodLock`).<br>[DB]: Không INSERT. | Abnormal |
| IT_B12_076 | PR11 `DRAFT` | Approve PR11 | [API]: 409.<br>[DB]: Kỳ vẫn `OPEN`. | Abnormal |
| IT_B12_077 | PR11 `PENDING_APPROVAL` | Bắn đồng thời 2 request approve | [API]: Đúng 1 request trả 200, request kia 409; không trả 500.<br>[DB]: `ApprovedAt` ghi một lần; 1 dòng `AuditLog` approve. | Boundary |
| IT_B12_078 | PR11 `PENDING_APPROVAL` | Đồng thời `acc` withdraw và `adm` approve | [API]: Đúng 1 request trả 200, request kia 409; không trả 500.<br>[DB]: Trạng thái cuối nhất quán; nếu `APPROVED` thì kỳ `LOCKED`, nếu `DRAFT` thì kỳ `OPEN`. | Boundary |
| IT_B12_079 | PR11 `PENDING_APPROVAL` | `POST .../admin/payrolls/{PR11}/reject` `{reason:"Sai phụ cấp tổ 2"}` | [API]: 200.<br>[DB]: `Status='REJECTED'`, `RejectReason` đúng; kỳ vẫn `OPEN`. | Normal |
| IT_B12_080 | PR11 `PENDING_APPROVAL` | Reject `{reason:""}` | [API]: 400 hoặc 409 `COMMON_CONSTRAINT_VIOLATION`.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_081 | PR11 `PENDING_APPROVAL` | Reject với `reason` dài 500 ký tự | [API]: 200.<br>[DB]: Lưu đủ 500 ký tự. | Boundary |
| IT_B12_082 | PR11 `PENDING_APPROVAL` | Reject với `reason` dài 501 ký tự | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B12_083 | PR11 `REJECTED` | Acc import lại rồi submit | [API]: 200 cho cả hai.<br>[DB]: `Status` đi `DRAFT` → `PENDING_APPROVAL` `[?]`. | Normal |
| IT_B12_084 | PR11 `APPROVED`, kỳ `LOCKED` | `POST .../admin/payrolls/{PR11}/reopen` `{reason:"Bổ sung 2 công nhân"}` | [API]: 200.<br>[DB]: `Payroll.Status='DRAFT'`; `AccountingPeriod.Status='OPEN'`; INSERT `AuditLog` hành động `UNLOCK` kèm lý do; `GET` trả `reopenReason`. | Normal |
| IT_B12_085 | PR11 `APPROVED` | Reopen `{reason:""}` | [API]: 400.<br>[DB]: Vẫn `APPROVED`/`LOCKED`. | Abnormal |
| IT_B12_086 | PR11 `DRAFT` | Reopen | [API]: 409.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_087 | Token `acc` | `POST /api/v1/admin/payrolls/{PR11}/approve` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_088 | Token `adm` | `POST /api/v1/accountant/payrolls/{PR11}/submit` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_089 | Token `mgr` | `GET /api/v1/admin/payrolls` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_090 | PR10 `APPROVED` có phiếu w1; PR11 `DRAFT` có phiếu w1 | `GET /api/v1/common/my-payslips` (token `w1`) | [API]: 200; chỉ có kỳ 2026-10 (chỉ bảng lương `APPROVED`).<br>[DB]: Không đổi. | Normal |
| IT_B12_091 | Như 090 | `GET .../common/my-payslips/2026-10` | [API]: 200; phiếu của w1 với `netPay` và `items` khớp `Payslip`/`PayslipItem`.<br>[DB]: Không đổi. | Normal |
| IT_B12_092 | Như 090 | `GET .../common/my-payslips/2026-11` (đang `DRAFT`) | [API]: 404; không lộ dữ liệu nháp.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_093 | Token `w1` | `GET .../common/my-payslips/2026-13` | [API]: 400/404; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B12_094 | Token `w1` | `GET .../common/my-payslips/abc` | [API]: 400/404.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_095 | PR10 có phiếu w1, không có phiếu w2; token `w2` | `GET .../common/my-payslips/2026-10` | [API]: 404; không trả phiếu của w1.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_096 | Token `adm` (không có phiếu) | `GET /api/v1/common/my-payslips` | [API]: 200 rỗng (chỉ của mình).<br>[DB]: Không đổi. | Boundary |
| IT_B12_097 | w1 có sản lượng và công tháng 12 | `GET /api/v1/common/my-estimated-pay` (token `w1`, không có tham số) | [API]: 200; khoảng mặc định từ 2026-12-01 đến hôm nay; tổng khớp Σ `vw_WorkerDailyEstimatedPay` của w1.<br>[DB]: Không đổi. | Normal |
| IT_B12_098 | Như 097 | `GET .../my-estimated-pay?from=2026-12-05&to=2026-12-01` | [API]: 400 `[?]`; không trả 500.<br>[DB]: Không đổi. | Boundary |
| IT_B12_099 | Như 097 | `GET .../my-estimated-pay/days/2026-12-05` | [API]: 200; chi tiết ngày khớp dòng View ngày đó của w1.<br>[DB]: Không đổi. | Normal |
| IT_B12_100 | Token `w1` | `GET .../my-estimated-pay/days/2026-02-30` | [API]: 400/404 (ngày không hợp lệ cho route `DateOnly`).<br>[DB]: Không đổi. | Boundary |
| IT_B12_101 | Token `w1` | `GET .../my-estimated-pay?employeeId=w2` | [API]: 200; vẫn chỉ dữ liệu w1.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_102 | Không có token | `GET /api/v1/common/my-estimated-pay` | [API]: 401.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_103 | Token `acc` | `GET /api/v1/accountant/monthly-costs/template` | [API]: 200, `Content-Type` xlsx.<br>[DB]: Không đổi. | Normal |
| IT_B12_104 | Kỳ `2026-11` `OPEN`; token `acc`; file `COST_OK` | `POST /api/v1/accountant/monthly-costs/import/preview?periodMonth=2026-11` (multipart `file`) | [API]: 200; 3 dòng `rowStatus="Valid"`; có cảnh báo mềm nếu `MEALS` lệch `vw_DailyMealTotal`.<br>[DB]: Không INSERT `MonthlyCost`. | Normal |
| IT_B12_105 | Như 104 | `POST .../monthly-costs/import?periodMonth=2026-11` | [API]: 200.<br>[DB]: 3 `MonthlyCost` của kỳ 11: `MEALS`/`FIXED` có `ProductId IS NULL`; `SCRAP`/`VARIABLE` có `ProductId`=P1; `ImportedAt` khác null; `Attachment(OwnerType='ACCOUNTING_PERIOD', Purpose='IMPORT_FILE')` `[?]`. | Normal |
| IT_B12_106 | Sau 105 | Import file khác 2 dòng | [API]: 200.<br>[DB]: Kỳ 11 chỉ còn 2 dòng mới (thay toàn bộ); dòng cũ bị DELETE. | Normal |
| IT_B12_107 | Kỳ 11 có dữ liệu cũ | File có dòng `SCRAP` `VARIABLE` thiếu `ProductCode` | [API]: 400 (preview `Error`).<br>[DB]: Rollback: dữ liệu cũ của kỳ giữ nguyên. | Abnormal |
| IT_B12_108 | Như 107 | File có 2 dòng `UTILITIES` `FIXED` | [API]: 400, preview `rowStatus="Duplicate"` (`UQ_MC` coi `ProductId` NULL là bằng nhau).<br>[DB]: Dữ liệu cũ giữ nguyên. | Boundary |
| IT_B12_109 | Như 107 | Dòng có `costCategoryCode:"TRAVEL"` | [API]: 400 (`Error`).<br>[DB]: Không đổi. | Abnormal |
| IT_B12_110 | Như 107 | Dòng `amount:-1` | [API]: 400.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_111 | Như 107 | Dòng `amount:0` | [API]: 200 (CHECK `>=0`).<br>[DB]: Dòng có `Amount=0.00`. | Boundary |
| IT_B12_112 | Như 107 | Dòng có `note` dài 301 ký tự | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B12_113 | Như 107 | Dòng `VARIABLE` với `productCode:"KHONG_CO"` | [API]: 400 (`Error`).<br>[DB]: Không đổi. | Abnormal |
| IT_B12_114 | Như 107 | Dòng `FIXED` nhưng có `productCode:"P1"` | [API]: 400, hoặc 200 bỏ qua mã hàng `[?]`; không trả 500.<br>[DB]: Khớp kỳ vọng đã khóa. | Boundary |
| IT_B12_115 | Như 107 | Dòng `quantity:-5` | [API]: 400 `[?]` (DB không có CHECK); không trả 500.<br>[DB]: Khớp kỳ vọng đã khóa. | Boundary |
| IT_B12_116 | Kỳ `2026-10` `LOCKED` | Import chi phí `periodMonth=2026-10` | [API]: 409 `COMMON_DB_RULE` (`trg_MonthlyCost_PeriodLock`) hoặc MSG21.<br>[DB]: `MonthlyCost` kỳ 10 không đổi. | Abnormal |
| IT_B12_117 | Kỳ 11 có `DailyMeal` tổng 3 000 000 | File `MEALS` = 2 500 000 | [API]: 200 kèm cảnh báo lệch (cảnh báo mềm, không chặn).<br>[DB]: `MonthlyCost` `MEALS` = 2500000. | Boundary |
| IT_B12_118 | Token `acc` | `POST .../monthly-costs/import?periodMonth=2026-11` không có `file` | [API]: 400 `ImportFileInvalid`.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_119 | Token `acc` | File 0 byte | [API]: 400 `ImportFileInvalid`.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_120 | Token `acc` | File `.csv` | [API]: 400 `ImportFileInvalid`.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_121 | Token `acc` | `POST .../monthly-costs/import` (thiếu `periodMonth`) | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B12_122 | Token `acc` | `POST /api/v1/accountant/monthly-costs/import/rows/preview` `{periodMonth:"2026-11", rows:[{rowNumber:1, costCategoryCode:"UTILITIES", costType:"FIXED", amount:2000000}]}` | [API]: 200; dòng 1 `rowStatus="Valid"`.<br>[DB]: Không đổi. | Normal |
| IT_B12_123 | Như 122 | `POST .../monthly-costs/import/rows` cùng body | [API]: 200.<br>[DB]: `MonthlyCost` kỳ 11 thay bằng 1 dòng `UTILITIES` 2000000. | Normal |
| IT_B12_124 | Token `acc` | Body rows không có `periodMonth` | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B12_125 | Token `acc` | Rows có dòng `parseError:"Ô tiền không hợp lệ"` | [API]: 400 (không nhập được khi còn lỗi).<br>[DB]: Không đổi. | Abnormal |
| IT_B12_126 | Kỳ 11 có dữ liệu cũ | `import/rows` với `rows:[]` | [API]: 400, hoặc 200 xóa hết `[?]`; không trả 500.<br>[DB]: Khớp kỳ vọng đã khóa. | Boundary |
| IT_B12_127 | Kỳ 11 có dữ liệu cũ | Rows: dòng 1 hợp lệ, dòng 2 `amount:1e17` (vượt `decimal(18,2)`) | [API]: 400; không trả 500.<br>[DB]: Rollback: dữ liệu cũ giữ nguyên; dòng 1 không ghi. | Abnormal |
| IT_B12_128 | Kỳ 11 `OPEN` | Bắn đồng thời 2 request `import/rows` với 2 bộ dữ liệu khác nhau | [API]: Cả hai 200, hoặc 1 request 409; không trả 500.<br>[DB]: Kỳ 11 chứa trọn đúng một bộ (không lẫn dòng hai bộ, không vi phạm `UQ_MC`). | Boundary |
| IT_B12_129 | Sau 123 | `GET /api/v1/accountant/monthly-costs?periodMonth=2026-11` | [API]: 200; danh sách khớp bảng `MonthlyCost` kỳ 11.<br>[DB]: Không đổi. | Normal |
| IT_B12_130 | Token `adm` | `POST /api/v1/accountant/monthly-costs/import?periodMonth=2026-11` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_131 | Token `wk` | `GET /api/v1/accountant/monthly-costs?periodMonth=2026-11` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B12_132 | Kết nối DB trực tiếp | INSERT `OrderPayment` với `UpdatedAt` khác null nhưng `EditReason=NULL` | [API]: —<br>[DB]: Vi phạm CHECK; không có dòng mới. | Abnormal |
| IT_B12_133 | Kết nối DB trực tiếp | INSERT `AccountingPeriod` `PeriodMonth='2026-11'` lần hai | [API]: —<br>[DB]: Vi phạm UNIQUE; không có dòng mới. | Abnormal |
| IT_B12_134 | Kết nối DB trực tiếp | UPDATE `Payroll` sang `Status='APPROVED'` với `ApprovedAt=NULL` | [API]: —<br>[DB]: Vi phạm CHECK; giá trị không đổi. | Abnormal |
