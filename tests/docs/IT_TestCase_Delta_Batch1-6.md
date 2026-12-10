# IT Test Case Delta — Batch 1–6 (cập nhật 07/12/2026)

Nguồn: chỉ mục `## 0. DELTA THAY ĐỔI NGHIỆP VỤ MỚI` (so với commit `55b6361f`) của 6 file IT_CONTRACT, có đối chiếu Mục 1–4 khi cần.

## Quy ước

| Mục | Nội dung |
|---|---|
| Mã TC mới | `IT_B{batch}_N+k`, với **N = mã cuối cùng hiện có của batch**. 6 file hợp đồng không chứa danh sách TC hiện có nên chưa biết N: khi nhập vào bộ test, thay `N+01`, `N+02`… bằng số thực, giữ nguyên thứ tự. |
| `[XÓA]` / `[SỬA]` | Hợp đồng không ghi mã TC cũ, nên các dòng XÓA/SỬA mô tả **nhóm TC** theo endpoint, helper hoặc assert (vd `B5TestBase`). QA lọc bộ test theo mô tả này. |
| `[THAM CHIẾU]` | Endpoint đã kiểm thử ở batch khác thì không nhân bản TC: E26 → Batch 2 S8; A1/A2 Batch 3 = P11/P12 Batch 2; `ProductRates` và `order-limits` → Batch 14. |
| `[?]` | Mã HTTP, giá trị DB hoặc quy tắc chưa xác nhận được qua Controller/DTO/Config. Khóa kỳ vọng theo bảng đặc tả QA (Assert-Locking), không đổi kỳ vọng để ép Pass. Mọi case lỗi đều **không được trả 500**. |
| Route | Route thực tế là kebab-case (`purchase-orders`, `purchase-payments`, `piece-rates`, `skill-factors`, `short-deliveries`…). URL PascalCase cũ trả 404 (đã xác nhận ở IT_B6 Round 1). |
| Type | **Normal** = luồng hợp lệ · **Abnormal** = lỗi, sai quyền, sai dữ liệu · **Boundary** = giá trị biên, mốc thời gian, điểm `[?]` |
| Giờ | Mốc 24 giờ (E23 tính từ `PurchaseOrder.CreatedAt`, E25 tính từ `ActualAmountSetAt`) phải seed và assert bằng cùng nguồn giờ `dbo.fn_VnNow()` (giờ VN). |

## Tổng hợp

| Batch | XÓA | SỬA | THÊM MỚI | Tham chiếu |
|---|---|---|---|---|
| B1 Auth & HR | 0 | 1 | 8 | 0 |
| B2 Master Catalog | 0 | 3 | 22 | 0 |
| B3 Định mức & Công đoạn | 9 | 5 | 26 | 1 |
| B4 Đơn hàng & NVL đơn | 0 | 6 | 26 | 1 |
| B5 Mua hàng | 2 | 6 | 51 | 1 |
| B6 Nhập kho & thiếu giao | 0 | 1 | 9 | 0 |

---

## Batch 1 — Auth & HR nền

Delta: `ImportEmployeeFromRjDto.GradeCode` (`string?`, mặc định null; DEV-ALL-222) trên `POST admin|manager/employees/from-rj`.

Seed dùng chung (gọi tắt **SEED-RJ**): `RjEmployeeSnapshots` có `AttendanceCode=9001` chưa được nhập; `GradeLevelCode` có `B3` (Status `ACTIVE`) và `B5` (đã ngừng dùng); tổ may T1 `ACTIVE`; trần/điều kiện khác như TC gốc.

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| [SỬA] Các TC hiện có gọi `from-rj` thành công mà không gửi `gradeCode` | Như TC gốc | Như TC gốc (body không có `gradeCode`) | [API]: Giữ nguyên kỳ vọng gốc (200, `CreatedEmployeeDto`).<br>[DB]: **Bổ sung** assert `Employee.CurrentGradeCode IS NULL`. | Normal |
| IT_B1_N+01 | SEED-RJ; token Admin | `POST /api/v1/admin/employees/from-rj`<br>`{attendanceCode: 9001, teamId: T1, payType: <hợp lệ như TC gốc>, startDate: "2026-12-01", gradeCode: "B3"}` | [API]: 200, `Success=true`, `Data` có `EmployeeId`, `Username`, `TemporaryPassword`.<br>[DB]: Thêm 1 `Employee` với `AttendanceCode=9001`, `CurrentGradeCode='B3'`, `RoleId` = role `WORKER`; thêm 1 `Account` với `EmployeeId` mới. | Normal |
| IT_B1_N+02 | SEED-RJ; token Admin | Như N+01 nhưng `gradeCode: null` | [API]: 200.<br>[DB]: `Employee` mới có `CurrentGradeCode IS NULL`; có `Account`. | Normal |
| IT_B1_N+03 | SEED-RJ; token Manager | `POST /api/v1/manager/employees/from-rj`, body như N+01 | [API]: 200.<br>[DB]: Như N+01 (`CurrentGradeCode='B3'`). | Normal |
| IT_B1_N+04 | SEED-RJ; mã `ZZ9` không có trong `GradeLevelCode`; token Admin | Như N+01 nhưng `gradeCode: "ZZ9"` | [API]: 4xx (400/404 theo bảng QA `[?]`), `Success=false`, có `ErrorCode`; không 500.<br>[DB]: Số dòng `Employee` và `Account` không đổi; không có `Employee` với `AttendanceCode=9001`; `RjEmployeeSnapshots` không đổi. | Abnormal |
| IT_B1_N+05 | SEED-RJ; `B5` đã ngừng dùng; token Admin | Như N+01 nhưng `gradeCode: "B5"` | [API]: 4xx `[?]`, `Success=false`.<br>[DB]: Không INSERT `Employee`, `Account`. | Abnormal |
| IT_B1_N+06 | SEED-RJ; token Admin | Như N+01 nhưng `gradeCode: ""` | [API]: Theo đặc tả QA `[?]`: hoặc coi như null (200) hoặc 400; không 500.<br>[DB]: Nếu 200 thì `CurrentGradeCode IS NULL` (không lưu chuỗi rỗng); nếu 400 thì không INSERT. | Boundary |
| IT_B1_N+07 | SEED-RJ; token Admin | Như N+01 nhưng `gradeCode: "ABCDEF"` (6 ký tự, cột `varchar(5)`) | [API]: 400/404 `[?]`; không 500 do cắt chuỗi hay lỗi FK.<br>[DB]: Không INSERT `Employee`, `Account`. | Boundary |
| IT_B1_N+08 | SEED-RJ; danh mục chỉ có `B3` (chữ hoa); collation `Vietnamese_100_CI_AS` | Như N+01 nhưng `gradeCode: "b3"` | [API]: Theo đặc tả QA `[?]` (chấp nhận do so sánh không phân biệt hoa/thường, hoặc 400); không 500.<br>[DB]: Nếu 200 thì `CurrentGradeCode` khớp FK tới `B3`; nếu lỗi thì không INSERT. | Boundary |

---

## Batch 2 — Master Catalog

Delta: endpoint mới S8 `GET admin/suppliers/{id}/purchase-orders`; sheet "NVL" trong Excel bundle (P11 `excel/parse`, P12 `excel/check`).

Seed S8 (gọi tắt **SEED-S8**): NCC `SA` có PO1 (2 dòng: L1 vải V-0001, L2 phụ liệu PL-0001) và PO2 (1 dòng); NCC `SB` có PO3; NCC `SC` không có PO.

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| [SỬA] TC hiện có P11 `excel/parse` (file không có sheet "NVL") | Như TC gốc | Như TC gốc | [API]: Giữ kỳ vọng gốc, **bổ sung** `Data.hasMaterials=false`, `Data.materials=null`.<br>[DB]: Không đổi. | Normal |
| [SỬA] TC hiện có P12 `excel/check` | Như TC gốc | Như TC gốc (không có `pendingMaterials`, `bundle.hasMaterials=false`) | [API]: Bổ sung `Data.materials=null`; mỗi phần tử `missingMaterials` có thêm `suggestedWidthM`, `suggestedColor`, `fromSheet=false`.<br>[DB]: Không đổi. | Normal |
| [SỬA] TC so khớp schema/snapshot JSON của `ExcelBundleDto`, `ExcelBundleCheckDto`, `ExcelBundleCheckResultDto`, `MissingMaterialDto` | — | — | [API]: Cập nhật schema theo các trường mới; trường mới có giá trị mặc định thì không làm vỡ assert cũ.<br>[DB]: — | Normal |
| IT_B2_N+01 | SEED-S8; token Admin | `GET /api/v1/admin/suppliers/{SA}/purchase-orders` | [API]: 200; chỉ trả PO1, PO2 (không có PO3); mỗi phần tử có `purchaseOrderId`, `poCode`, `orderCode`, `orderDate`, `goodsStatus`, `paymentStatus`, `lines[]`; PO1 có 2 dòng với `materialCode`, `materialName`, `unit`, `color`, `orderedQty`, `receivedQty`, `notReplenishedQty` khớp seed.<br>[DB]: Số dòng `PurchaseOrder`, `PurchaseOrderLine` không đổi. | Normal |
| IT_B2_N+02 | SEED-S8; token Admin | `GET /api/v1/admin/suppliers/{SC}/purchase-orders` | [API]: 200, danh sách rỗng (nếu có phân trang thì `totalCount=0`).<br>[DB]: Không đổi. | Normal |
| IT_B2_N+03 | SEED-S8; PO2 là đơn dự trữ (`OrderId IS NULL`) | `GET .../suppliers/{SA}/purchase-orders` | [API]: PO2 có `orderCode=null`.<br>[DB]: Không đổi. | Boundary |
| IT_B2_N+04 | SEED-S8; L1 `OrderedQty=100`; phiếu nhập R1 đã xác nhận `AcceptedQty=60`, phiếu R2 `PENDING` `AcceptedQty=20` | `GET .../suppliers/{SA}/purchase-orders` | [API]: L1 `receivedQty=60` (chỉ tính phiếu đã xác nhận `[?]`), `notReplenishedQty` khớp DB.<br>[DB]: Không đổi. | Boundary |
| IT_B2_N+05 | SEED-S8; thêm PO4 của SA ở trạng thái `PENDING_FINALISATION` (chưa đặt) | `GET .../suppliers/{SA}/purchase-orders` | [API]: Theo DEV-ALL-227 ("đơn mua đã đặt") PO4 **không** xuất hiện `[?]`.<br>[DB]: Không đổi. | Boundary |
| IT_B2_N+06 | SEED-S8; SA đã ngừng hợp tác (S5) | `GET .../suppliers/{SA}/purchase-orders` | [API]: 200, vẫn trả PO1, PO2 `[?]`.<br>[DB]: Không đổi. | Boundary |
| IT_B2_N+07 | SA có 3 PO đã đặt | `GET .../suppliers/{SA}/purchase-orders?page=1&pageSize=2` rồi `page=2` | [API]: Trang 1 có 2 phần tử, trang 2 có 1 (bọc phân trang `[?]`).<br>[DB]: Không đổi. | Boundary |
| IT_B2_N+08 | Không có NCC id 999999 | `GET .../suppliers/999999/purchase-orders` | [API]: 404 `[?]`, `Success=false`; không 500.<br>[DB]: Không đổi. | Abnormal |
| IT_B2_N+09 | — | `GET .../suppliers/abc/purchase-orders` | [API]: 404 (không khớp ràng buộc route `:int`).<br>[DB]: Không đổi. | Abnormal |
| IT_B2_N+10 | SEED-S8; token Manager | `GET /api/v1/admin/suppliers/{SA}/purchase-orders` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B2_N+11 | SEED-S8; token Accountant (lặp lại với WarehouseKeeper) | Như N+10 | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B2_N+12 | Không có token | Như N+10 | [API]: 401.<br>[DB]: Không đổi. | Abnormal |
| IT_B2_N+13 | Token Admin; file .xlsx có sheet "NVL" 3 dòng hợp lệ (V-0001 FABRIC có `WidthM`, PL-0001 TRIM, mã mới NEW-01) | `POST /api/v1/admin/products/excel/parse` (multipart `file`) | [API]: 200; `hasMaterials=true`; `materials` có 3 phần tử với `rowNumber`, `materialCode`, `materialName`, `materialType`, `unit`, `color`, `widthM`; `parseError=null`.<br>[DB]: Số dòng `Material` không đổi. | Normal |
| IT_B2_N+14 | Như N+13 nhưng dòng 2 sheet NVL có `WidthM="abc"` | Như N+13 | [API]: 200; dòng lỗi có `parseError` khác null; các dòng khác vẫn được đọc.<br>[DB]: Không đổi. | Abnormal |
| IT_B2_N+15 | Sheet "NVL" chỉ có dòng tiêu đề | Như N+13 | [API]: 200; `hasMaterials=true` `[?]`, `materials=[]`.<br>[DB]: Không đổi. | Boundary |
| IT_B2_N+16 | V-0001 đã có trong danh mục; NEW-01 chưa có | `POST .../products/excel/check`, `bundle.hasMaterials=true`, `bundle.materials=[V-0001 trùng mọi thông tin, NEW-01]` | [API]: 200; `materials` có V-0001 `action=Unchanged`, NEW-01 `action=New`.<br>[DB]: **Không** INSERT `Material` (check chỉ đọc). | Normal |
| IT_B2_N+17 | V-0001 đã có, tên danh mục "Vải kate" | `bundle.materials=[V-0001 với materialName="Vải khác"]` (lặp lại với `color` khác) | [API]: 200; V-0001 `action=Error`, `error` khác null.<br>[DB]: `Material` V-0001 không đổi. | Abnormal |
| IT_B2_N+18 | V-0001 có `WidthM=1.50` | `bundle.materials=[V-0001 với widthM=1.5]`, các trường khác trùng | [API]: `action=Unchanged` (so sánh theo số, không theo chuỗi).<br>[DB]: Không đổi. | Boundary |
| IT_B2_N+19 | NEW-02 chưa có trong danh mục | `bundle.orderMaterials` dùng NEW-02; `pendingMaterials=[NEW-02 …]` | [API]: 200; NEW-02 **không** có trong `missingMaterials`; dòng NVL đơn dùng NEW-02 không bị `Error` (DEV-ALL-193).<br>[DB]: Không INSERT `Material`. | Normal |
| IT_B2_N+20 | Như N+19 | Như N+19 nhưng không gửi `pendingMaterials` | [API]: NEW-02 có trong `missingMaterials` với `suggestedType`, `suggestedWidthM`/`suggestedColor` (nếu file có), `fromSheet=false`.<br>[DB]: Không đổi. | Normal |
| IT_B2_N+21 | NEW-03 chưa có | NEW-03 khai trong `bundle.materials` **và** dùng trong `bundle.orderMaterials` | [API]: Theo đặc tả `[?]`: NEW-03 không nằm trong `missingMaterials`, hoặc nằm với `fromSheet=true`; không có `Error`.<br>[DB]: Không đổi. | Boundary |
| IT_B2_N+22 | Token Manager | `POST /api/v1/admin/products/excel/check` (body hợp lệ) | [API]: 403.<br>[DB]: Không đổi. | Abnormal |

---

## Batch 3 — Định mức mã hàng & Công đoạn

Delta: xóa 7 endpoint ghi `PieceRates` (G2–G4, H2–H5); import công đoạn D2–D5 thêm query `totalPrice` và bỏ cột TIỀN; thêm `SkillFactors` (S1/S2); Excel bundle như Batch 2.

Seed import (gọi tắt **SEED-OP**): mã hàng P1 `ACTIVE`; hệ số bậc 2 = 1.0, bậc 3 = 1.2; body `OperationExcelSheetDto` 3 dòng: STT1 bậc 2, TGCT 30s · STT2 bậc 3, TGCT 50s · STT3 bậc 2, TGCT 20s → TGQĐ 30 / 60 / 20, tổng 110.

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| [XÓA] Mọi TC G2 `POST admin/piece-rates/{id}/approve` | — | — | Endpoint và `ApprovePieceRateDto` đã xóa. Thay bằng IT_B3_N+04 (route trả 404/405). Duyệt đơn giá chuyển sang Batch 14 (`ProductRates`). | — |
| [XÓA] Mọi TC G3 `POST admin/piece-rates/approve-many` | — | — | Endpoint và `ApproveManyPieceRatesDto` đã xóa. Thay bằng IT_B3_N+04. | — |
| [XÓA] Mọi TC G4 `POST admin/piece-rates/{id}/reject` | — | — | Endpoint và `RejectPieceRateDto` đã xóa. Biên `Reason` 500/501 chuyển sang Batch 14. | — |
| [XÓA] Mọi TC H2 `POST accountant/piece-rates` | — | — | Endpoint đã xóa. Thay bằng IT_B3_N+01. | — |
| [XÓA] Mọi TC H3 `PUT accountant/piece-rates/{id}` | — | — | Endpoint đã xóa. Thay bằng IT_B3_N+02. | — |
| [XÓA] Mọi TC H4 `POST accountant/piece-rates/submit-many` | — | — | Endpoint và `SubmitPieceRatesDto` đã xóa. Thay bằng IT_B3_N+03. | — |
| [XÓA] Mọi TC H5 `POST accountant/piece-rates/{id}/submit` | — | — | Endpoint đã xóa. Thay bằng IT_B3_N+03. | — |
| [XÓA] TC D2–D5 đọc đơn giá từ cột TIỀN trong file (`rows[].rate`, `hasRateColumn`) | — | — | `OperationExcelRowDto.Rate`, `OperationExcelSheetDto.HasRateColumn`, `OperationImportPreviewDto.HasRateColumn` đã xóa. Thay bằng IT_B3_N+05 … N+19 (`totalPrice`). | — |
| [XÓA] Assert `OperationImportResultDto.skipped` trong TC D3/D5 | — | — | Trường đã xóa; xóa riêng dòng assert, giữ các assert khác của TC. | — |
| [SỬA] TC G1/H1 (GET lịch sử đơn giá) đang seed đơn giá bằng H2/H5/G2 | Đổi: seed `PieceRate` trực tiếp DB (Status `DRAFT` / chờ duyệt / đã duyệt, giá trị DB `[?]`) hoặc qua D5 có `totalPrice` | Như TC gốc | [API]: Giữ kỳ vọng gốc (Admin không thấy `DRAFT`, Accountant thấy `[?]`).<br>[DB]: Không đổi. | Normal |
| [SỬA] TC D4/D5 gửi body có `rows[].rate` | Như TC gốc | Như TC gốc (vẫn có `rate`) | [API]: Trường `rate` bị bỏ qua (System.Text.Json mặc định `[?]`); 200 như luồng không có giá.<br>[DB]: Khi không có `totalPrice` thì **không** INSERT/UPDATE `PieceRate`. | Boundary |
| [SỬA] TC D2/D4 assert shape `OperationImportPreviewDto` | Như TC gốc | Như TC gốc | [API]: Bỏ assert `hasRateColumn`; thêm `skillFactors[]`, `totalConvertedTime`, `rateSum`, `outsideFile`, `rateProblem`; mỗi dòng có `convertedTime`.<br>[DB]: Không đổi. | Normal |
| [SỬA] TC D3/D5 assert `OperationImportResultDto` | Như TC gốc | Như TC gốc | [API]: Bỏ `skipped`; giữ `created`, `updated`, `unchanged`, `rateCreated`, `rateUpdated`, `rateUnchanged`, `rateSkipped`, `removed`.<br>[DB]: Như TC gốc. | Normal |
| [SỬA] TC A1/A2 (`excel/parse`, `excel/check`) | — | — | Cùng endpoint với P11/P12 Batch 2: áp dụng các dòng SỬA của Batch 2. | Normal |
| [THAM CHIẾU] TC mới cho sheet "NVL" ở A1/A2 | — | — | Dùng IT_B2_N+13 … N+21, không nhân bản. | — |
| IT_B3_N+01 | Token Accountant | `POST /api/v1/accountant/piece-rates` với body `SavePieceRateDto` cũ | [API]: 404/405 (không còn route).<br>[DB]: `PieceRate` không đổi. | Abnormal |
| IT_B3_N+02 | Token Accountant; có `PieceRate` id=PR1 | `PUT /api/v1/accountant/piece-rates/{PR1}` | [API]: 404/405.<br>[DB]: PR1 không đổi. | Abnormal |
| IT_B3_N+03 | Token Accountant; PR1 `DRAFT` | `POST .../accountant/piece-rates/submit-many` và `POST .../accountant/piece-rates/{PR1}/submit` | [API]: 404/405 cho cả hai.<br>[DB]: PR1 `Status='DRAFT'`, `SubmittedAt IS NULL`. | Abnormal |
| IT_B3_N+04 | Token Admin; PR1 chờ duyệt | `POST .../admin/piece-rates/{PR1}/approve`, `.../approve-many`, `.../{PR1}/reject` | [API]: 404/405 cho cả ba.<br>[DB]: PR1 `Status`, `ApprovedAt`, `DecisionNote` không đổi. | Abnormal |
| IT_B3_N+05 | SEED-OP; token Accountant | `POST /api/v1/accountant/operations/import/preview-data?productId=P1&effectiveDate=2027-01-01&totalPrice=11000`, body 3 dòng | [API]: 200; `rows[].convertedTime`=[30, 60, 20]; `rows[].rate`=[3000, 6000, 2000]; `totalConvertedTime=110`; `rateSum=11000`; `skillFactors` liệt kê hệ số; `rateProblem=null`.<br>[DB]: `Operation`, `PieceRate` không đổi. | Normal |
| IT_B3_N+06 | SEED-OP | Như N+05 nhưng không có `totalPrice` | [API]: 200; `convertedTime` vẫn tính; mọi `rate=null`; `rateSum=null`.<br>[DB]: Không đổi. | Normal |
| IT_B3_N+07 | P1; 3 dòng cùng bậc 2, TGCT 30s | `preview-data?...&totalPrice=100` | [API]: Mỗi `rate=33.33`; `rateSum=99.99` (tổng sau làm tròn từng dòng, không ép bằng 100 `[?]`).<br>[DB]: Không đổi. | Boundary |
| IT_B3_N+08 | SEED-OP nhưng dòng STT2 thiếu `standardTimeSec` (hoặc có `parseError`) | `preview-data?...&totalPrice=11000` | [API]: 200; `errorCount ≥ 1`; mọi `rate=null` (còn dòng lỗi); `rateProblem` khác null.<br>[DB]: Không đổi. | Abnormal |
| IT_B3_N+09 | SEED-OP; P1 đang có công đoạn `ACTIVE` OP-X (bậc 2, 40s) không có trong file | `preview-data?...&totalPrice=15000&replace=false` | [API]: `outsideFile` chứa OP-X; `totalConvertedTime=150` (gồm OP-X `[?]`); giá được chia cả cho OP-X.<br>[DB]: Không đổi. | Normal |
| IT_B3_N+10 | SEED-OP | `POST .../operations/import-data?productId=P1&effectiveDate=2027-01-01&totalPrice=11000&submitRates=false` | [API]: 200; `created=3`, `rateCreated=3`.<br>[DB]: INSERT 3 `Operation`; INSERT 3 `PieceRate` với `Status='DRAFT'`, `EffectiveDate=2027-01-01`, `Rate` = 3000 / 6000 / 2000, `SubmittedAt IS NULL`. | Normal |
| IT_B3_N+11 | SEED-OP | Như N+10 nhưng `submitRates=true` | [API]: 200.<br>[DB]: 3 `PieceRate` ở trạng thái chờ duyệt (giá trị DB `[?]`, vd `PENDING_APPROVAL`), `SubmittedAt IS NOT NULL`. | Normal |
| IT_B3_N+12 | Như N+09 | `import-data?...&totalPrice=15000&replace=false` | [API]: 200; `rateCreated=4`.<br>[DB]: OP-X cũng có `PieceRate` mới, `EffectiveDate=2027-01-01`. | Normal |
| IT_B3_N+13 | SEED-OP | `preview-data` và `import-data` với `totalPrice=0` | [API]: 400 hoặc `rateProblem` khác null `[?]`; không 500.<br>[DB]: Không INSERT `PieceRate`. | Boundary |
| IT_B3_N+14 | SEED-OP | `import-data` với `totalPrice=-1000` | [API]: 400 / `rateProblem` `[?]`; không 500.<br>[DB]: Không INSERT `PieceRate`. | Abnormal |
| IT_B3_N+15 | SEED-OP | `import-data?...&totalPrice=11000` nhưng không có `effectiveDate` | [API]: 400 hoặc `rateProblem` `[?]`.<br>[DB]: Không INSERT `PieceRate`; việc ghi `Operation` theo đặc tả `[?]`. | Abnormal |
| IT_B3_N+16 | SEED-OP đã import một lần (N+10) | Gọi lại `import-data` cùng `effectiveDate=2027-01-01`, `totalPrice=22000` | [API]: 200; `rateUpdated=3` (hoặc `rateProblem` theo đặc tả `[?]`); không 500 do `UQ_PieceRate`.<br>[DB]: Không có 2 dòng trùng (`OperationId`, `EffectiveDate`); `Rate` = 6000 / 12000 / 4000 nếu cập nhật. | Boundary |
| IT_B3_N+17 | SEED-OP nhưng STT3 `skillLevel=null` | `preview-data?...&totalPrice=11000` | [API]: Dòng STT3 `convertedTime=null` hoặc `rateProblem` khác null `[?]`; không 500.<br>[DB]: Không đổi. | Boundary |
| IT_B3_N+18 | SEED-OP dưới dạng file .xlsx | `POST .../operations/import?productId=P1&effectiveDate=2027-01-01&totalPrice=11000&submitRates=false` (multipart) | [API]: 200, kết quả như N+10.<br>[DB]: Như N+10. | Normal |
| IT_B3_N+19 | SEED-OP; dòng STT2 lỗi | `import-data?...&totalPrice=11000` | [API]: 400 / không nhập được.<br>[DB]: Rollback toàn bộ: không INSERT `Operation`, `OperationGroup`, `PieceRate`. | Abnormal |
| IT_B3_N+20 | Token Admin | `GET /api/v1/admin/skill-factors` | [API]: 200; `factors[]` gồm `skillLevel`, `factor`.<br>[DB]: Không đổi. | Normal |
| IT_B3_N+21 | Token Admin | `PUT /api/v1/admin/skill-factors` `{"factors":[{"skillLevel":3,"factor":1.5}]}` | [API]: 200; GET sau đó trả bậc 3 = 1.5.<br>[DB]: `SystemSetting` lưu hệ số được UPDATE/INSERT (key `[?]`); `AuditLog` `[?]`. | Normal |
| IT_B3_N+22 | Đã chạy N+21 (bậc 3 = 1.5); SEED-OP | `preview-data?...&totalPrice=11000` | [API]: STT2 `convertedTime=75`; `totalConvertedTime=125`; `rate` = 2640 / 6600 / 1760.<br>[DB]: Không đổi. | Normal |
| IT_B3_N+23 | Token Admin | `PUT .../skill-factors` với `factor=0` (lặp lại với `-1`) | [API]: 400 `[?]`; không 500.<br>[DB]: `SystemSetting` không đổi. | Abnormal |
| IT_B3_N+24 | Token Admin | `PUT .../skill-factors` `{"factors":[]}` | [API]: Theo đặc tả `[?]` (400, hoặc 200 giữ nguyên/xóa hết).<br>[DB]: Khớp kỳ vọng đã khóa. | Boundary |
| IT_B3_N+25 | Token Accountant | `GET` và `PUT /api/v1/admin/skill-factors` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B3_N+26 | Không có token | `GET /api/v1/admin/skill-factors` | [API]: 401.<br>[DB]: Không đổi. | Abnormal |

---

## Batch 4 — Đơn hàng khách & phân tổ / NVL đơn

Delta: cột `MaterialBudgetPercent`, `LaborBudgetPercent` (CHECK 0–100); `ProductOperations` trong response; `OrderMaterialDto.UsedQty`; trần nhập liệu (Batch 14); Excel bundle ở K2/K3.

Seed đơn (gọi tắt **SEED-ORD**): khách `ACTIVE`; mã hàng P1, P2, P3 có biến thể; trần nhập liệu `admin/order-limits` = 0 (không giới hạn).

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| [SỬA] TC hiện có A6/A7 (tạo/sửa đơn) | **Bổ sung**: trần nhập liệu (`admin/order-limits`) = 0/mặc định | Như TC gốc (không gửi 2 trường %) | [API]: Giữ kỳ vọng gốc.<br>[DB]: Bổ sung `MaterialBudgetPercent IS NULL`, `LaborBudgetPercent IS NULL`. | Normal |
| [SỬA] TC hiện có A5 kiểm shape `OrderDetailDto` | Như TC gốc | Như TC gốc | [API]: Bổ sung `materialBudgetPercent`, `laborBudgetPercent`, `productOperations[]`.<br>[DB]: Không đổi. | Normal |
| [SỬA] TC hiện có M2 kiểm GBR-02 (trường phải vắng) | Như TC gốc | Như TC gốc | [API]: Bổ sung assert **vắng** `materialBudgetPercent`, `laborBudgetPercent`; `productOperations` được phép có.<br>[DB]: Không đổi. | Normal |
| [SỬA] TC hiện có O1/O2 kiểm `OrderMaterialDto` | Như TC gốc | Như TC gốc | [API]: Bổ sung `usedQty` (=0 khi chưa cắt/xuất).<br>[DB]: Không đổi. | Normal |
| [SỬA] TC hiện có K2 `OrderMarkers/excel/parse` | Như TC gốc | Như TC gốc | [API]: Bổ sung `hasMaterials=false`, `materials=null`.<br>[DB]: Không đổi. | Normal |
| [SỬA] TC hiện có K3 `OrderMarkers/excel/check` | Như TC gốc | Như TC gốc | [API]: Bổ sung `materials=null`; `missingMaterials[]` có `suggestedWidthM`, `suggestedColor`, `fromSheet=false`.<br>[DB]: Không đổi. | Normal |
| [THAM CHIẾU] `FinalAmountSetAt`, `admin/order-limits` | — | — | `FinalAmountSetAt` ghi qua nghiệp vụ Kế toán (Batch 12); `order-limits` kiểm thử ở Batch 14. Không thêm TC ở Batch 4. | — |
| IT_B4_N+01 | SEED-ORD; token Admin | `POST /api/v1/admin/customer-orders`, body hợp lệ, `materialBudgetPercent: null`, `laborBudgetPercent: null` | [API]: 200, `OrderSaveResultDto`.<br>[DB]: `CustomerOrder` mới có 2 cột % `IS NULL`. | Normal |
| IT_B4_N+02 | SEED-ORD | Như N+01 với `materialBudgetPercent: 0`, `laborBudgetPercent: 0` | [API]: 200.<br>[DB]: 2 cột = 0.00. | Boundary |
| IT_B4_N+03 | SEED-ORD | Như N+01 với `100`, `100` | [API]: 200.<br>[DB]: 2 cột = 100.00. | Boundary |
| IT_B4_N+04 | SEED-ORD | Như N+01 với `materialBudgetPercent: -0.01` | [API]: 400, `Success=false`; không 500 (không để `CK_CustomerOrder_MaterialPct` bắn lỗi).<br>[DB]: Không INSERT `CustomerOrder`/`OrderLine` (không có `OrderCode` đã gửi). | Boundary |
| IT_B4_N+05 | SEED-ORD | Như N+01 với `materialBudgetPercent: 100.01` | [API]: 400; không 500.<br>[DB]: Không INSERT. | Boundary |
| IT_B4_N+06 | SEED-ORD | Như N+01 với `laborBudgetPercent: -0.01` | [API]: 400; không 500.<br>[DB]: Không INSERT. | Boundary |
| IT_B4_N+07 | SEED-ORD | Như N+01 với `laborBudgetPercent: 100.01` | [API]: 400; không 500.<br>[DB]: Không INSERT. | Boundary |
| IT_B4_N+08 | SEED-ORD | Như N+01 với `materialBudgetPercent: 12.345` (3 chữ số thập phân) | [API]: 400 hoặc 200 làm tròn `[?]`; không 500.<br>[DB]: Nếu 200 thì lưu 12.35 (`decimal(5,2)`); nếu 400 thì không INSERT. | Boundary |
| IT_B4_N+09 | Đơn O1 (`NEW`, 2 cột % null); `RowVer` hiện tại | `PUT /api/v1/admin/customer-orders/{O1}`, body như GET + `materialBudgetPercent: 15.5`, `laborBudgetPercent: 60`, `rowVer` | [API]: 200.<br>[DB]: `MaterialBudgetPercent=15.50`, `LaborBudgetPercent=60.00`; `RowVer` đổi; `UpdatedAt IS NOT NULL`. | Normal |
| IT_B4_N+10 | O1 sau N+09 | PUT với `materialBudgetPercent: null`, `rowVer` mới | [API]: 200.<br>[DB]: `MaterialBudgetPercent IS NULL` (null = không đặt; hay giữ nguyên `[?]`). | Boundary |
| IT_B4_N+11 | O1 sau N+09 | PUT với `materialBudgetPercent: 101` | [API]: 400; không 500.<br>[DB]: Giữ 15.50; `RowVer` không đổi. | Abnormal |
| IT_B4_N+12 | O1 sau N+09 | `GET /api/v1/admin/customer-orders/{O1}` | [API]: `materialBudgetPercent=15.5`, `laborBudgetPercent=60`.<br>[DB]: Không đổi. | Normal |
| IT_B4_N+13 | O1 sau N+09; token Manager | `GET /api/v1/manager/customer-orders/{O1}` | [API]: 200; JSON **không có** khóa `materialBudgetPercent`, `laborBudgetPercent`, `cmtUnitPrice`, `totalAmount`, `rowVer`, `history`.<br>[DB]: Không đổi. | Normal |
| IT_B4_N+14 | Đơn O2 có dòng P1; P1 không có `Operation` `ACTIVE` | `GET .../admin/customer-orders/{O2}` | [API]: `productOperations` có `{productId: P1, state: "None"}`.<br>[DB]: Không đổi. | Normal |
| IT_B4_N+15 | O2 có dòng P2; P2 có 2 công đoạn `ACTIVE`, 1 công đoạn chưa có đơn giá đã duyệt | Như N+14 | [API]: P2 `state="Unapproved"`.<br>[DB]: Không đổi. | Normal |
| IT_B4_N+16 | O2 có dòng P3; mọi công đoạn `ACTIVE` của P3 có `PieceRate` đã duyệt, `EffectiveDate ≤` hôm nay | Như N+14 | [API]: P3 `state="Approved"`.<br>[DB]: Không đổi. | Normal |
| IT_B4_N+17 | Như N+16 nhưng 1 đơn giá đã duyệt có `EffectiveDate` = ngày mai | Như N+14 | [API]: P3 `state="Unapproved"` (chưa hiệu lực).<br>[DB]: Không đổi. | Boundary |
| IT_B4_N+18 | Như N+16, thêm 1 công đoạn đã ngừng dùng, không có đơn giá | Như N+14 | [API]: P3 vẫn `state="Approved"` (chỉ xét công đoạn đang dùng).<br>[DB]: Không đổi. | Boundary |
| IT_B4_N+19 | Như N+14 … N+16; token Manager | `GET .../manager/customer-orders/{O2}` | [API]: `productOperations` giống A5 cho cùng đơn.<br>[DB]: Không đổi. | Normal |
| IT_B4_N+20 | O1 có `OrderMaterial` V-0001, chưa có bàn cắt/phiếu xuất | `GET /api/v1/manager/order-materials?orderId=O1` | [API]: V-0001 `usedQty=0`.<br>[DB]: Không đổi. | Normal |
| IT_B4_N+21 | O1: 2 bàn cắt dùng V-0001 120.5 m và 80 m; 1 bàn cắt của đơn khác dùng 50 m | Như N+20 | [API]: V-0001 `usedQty=200.5` (không tính đơn khác).<br>[DB]: Không đổi. | Normal |
| IT_B4_N+22 | O1 có phụ liệu PL-0001: phiếu cấp tổ **đã nhận** 500, phiếu chưa nhận 200 | Như N+20 | [API]: PL-0001 `usedQty=500`.<br>[DB]: Không đổi. | Boundary |
| IT_B4_N+23 | Như N+21; token WarehouseKeeper | `GET /api/v1/warehouse-keeper/order-materials?orderId=O1` | [API]: 200; có `usedQty` giống Manager.<br>[DB]: Không đổi. | Normal |
| IT_B4_N+24 | Token Manager; file có sheet "NVL" hợp lệ | `POST /api/v1/manager/order-markers/excel/parse` | [API]: 200; `hasMaterials=true`; `materials[]` đúng số dòng.<br>[DB]: Không đổi. | Normal |
| IT_B4_N+25 | Token Manager; NEW-02 chưa có | `POST .../order-markers/excel/check`, `orderMaterials` dùng NEW-02, `pendingMaterials=[NEW-02]` | [API]: 200; NEW-02 không có trong `missingMaterials`.<br>[DB]: Không INSERT `Material`, `OrderMaterial`. | Normal |
| IT_B4_N+26 | Token Manager; V-0001 đã có | `excel/check`, `bundle.materials=[V-0001 khác tên]` | [API]: V-0001 `action=Error`.<br>[DB]: Không đổi. | Abnormal |

---

## Batch 5 — Mua hàng

Delta: endpoint mới E23 (sửa PO), E24 (budget-check), E25 (giá trị thực tế), E26 (thuộc Batch 2); xóa `ConfirmPaymentDto.ActualAmount`; cột `ActualAmountSetAt`; CHECK `CK_PO_ActualAmount`; trường mới trong `PurchaseOrderDto`, `PurchaseOrderPermissionsDto`, `PurchaseOrderFlowDto`.

Seed (gọi tắt):
- **SEED-PO-X**: PO X do Manager tạo, `CreatedAt = fn_VnNow() − 1 giờ`, `GoodsStatus` đã đặt (`ORDERED`), `PaymentStatus='UNPAID'`, chưa có phiếu nhập; dòng L1 (Qty 100, giá 10 000), L2 (Qty 50, giá 20 000); `ExpectedDeliveryCount=1`, 1 dòng `DeliveryScheduleDate`.
- **SEED-BUDGET**: đơn O có tổng tiền gia công Σ(`OrderedQty × CmtUnitPrice`) = 10 000 000, `MaterialBudgetPercent=10` → ngưỡng 1 000 000; đã có PO của O (không hủy) tổng 600 000.
- **SEED-PO-Y**: PO Y ở trạng thái **Chốt không bù** (giá trị DB `[?]`), `ActualAmount IS NULL`, `ActualAmountSetAt IS NULL`, `PaymentStatus='UNPAID'`.

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| [XÓA] TC E13 kiểm biên `actualAmount` trong body (0, âm, null, lớn) | — | — | `ConfirmPaymentDto.ActualAmount` đã xóa. Biên giá trị thực tế chuyển sang E25 (IT_B5_N+33 … N+44). | — |
| [XÓA] Dòng assert `PurchaseOrder.ActualAmount = body.actualAmount` trong `B5PaymentTests` | — | — | Xóa dòng assert này; thay bằng assert ở dòng SỬA bên dưới. | — |
| [SỬA] Helper body E13 trong `B5TestBase`, `B5ConcurrentTestBase` | Như hiện tại | Bỏ `actualAmount` khỏi body `ConfirmPaymentDto` (`paymentDate`, `paidAmount`, `paymentMethod`, `paymentNote`, `rowVer`) | [API]: Giữ kỳ vọng gốc của các TC dùng helper.<br>[DB]: Giữ kỳ vọng gốc. | Normal |
| [SỬA] `B5PaymentTests`: assert sau E13 | Như TC gốc | Như TC gốc | [API]: Giữ kỳ vọng gốc.<br>[DB]: `PurchaseOrder.ActualAmount` **không đổi** so với trước E13 (NULL nếu chưa nhập qua E25); vẫn assert INSERT `PurchasePayment` và cột flat `PaidAmount`/`PaymentDate`… | Normal |
| [SỬA] TC E13 hiện có trên PO **Chốt không bù** | **Bổ sung**: gọi E25 (hoặc seed `ActualAmount`, `ActualAmountSetAt`) trước khi xác nhận thanh toán | Như TC gốc | [API]: Giữ 200 như gốc (nay bắt buộc có giá trị thực tế trước).<br>[DB]: Giữ kỳ vọng gốc. | Normal |
| [SỬA] TC E02/E05 kiểm shape `PurchaseOrderDto` | Như TC gốc | Như TC gốc | [API]: Bổ sung `canEdit` (mặc định false), `orderDate`, `expectedDeliveryDates`.<br>[DB]: Không đổi. | Normal |
| [SỬA] TC E07/E12 kiểm shape `PurchaseOrderFlowDto` | Như TC gốc | Như TC gốc | [API]: Bổ sung `actualAmountSetAt`; `permissions` có `canSetActualAmount` (mặc định false), `canEditOrder` (mặc định false).<br>[DB]: Không đổi. | Normal |
| [SỬA] Mọi TC Batch 5 đang gọi URL PascalCase (`/PurchaseOrders`, `/PurchaseOrderTracking`, `/PurchasePayments`, `/Suppliers`) | — | Đổi sang kebab-case: `purchase-orders`, `purchase-order-tracking` `[?]`, `purchase-payments`, `suppliers` | [API]: Kỳ vọng gốc; URL PascalCase cũ trả 404.<br>[DB]: — | Normal |
| [THAM CHIẾU] E26 `GET admin/suppliers/{id}/purchase-orders` | — | — | Kiểm thử ở Batch 2: IT_B2_N+01 … N+12. | — |
| IT_B5_N+01 | SEED-PO-X; token Manager | `PUT /api/v1/manager/purchase-orders/{X}`<br>`{orderDate: "2026-12-08", expectedDeliveryCount: 2, expectedDeliveryDates: ["2026-12-15","2026-12-20"], note: "Sửa SL", lines: [{purchaseOrderLineId: L1, orderedQty: 120, unitPrice: 10000}, {purchaseOrderLineId: L2, orderedQty: 50, unitPrice: 19000}], reason: "NCC báo đổi giá"}` | [API]: 200, `Success=true`.<br>[DB]: PO X: `OrderDate=2026-12-08`, `ExpectedDeliveryCount=2`, `ExpectedDeliveryDate=2026-12-15`, `ExpectedDeliveryDateTo=2026-12-20`, `Note` đổi, `RowVer` đổi; L1 `OrderedQty=120`; L2 `UnitPrice=19000` (`Amount`=950 000); `DeliveryScheduleDate` của X còn đúng 2 dòng `SeqNo` 1, 2; `SupplierId`, `MaterialId` các dòng không đổi; `AuditLog` có lý do `[?]`. | Normal |
| IT_B5_N+02 | SEED-PO-X; token Admin | Như N+01 | [API]: 200.<br>[DB]: Như N+01. | Normal |
| IT_B5_N+03 | SEED-PO-X với `CreatedAt = fn_VnNow() − 23 giờ 59 phút` | Như N+01 | [API]: 200 (còn trong 24 giờ).<br>[DB]: Cập nhật như N+01. | Boundary |
| IT_B5_N+04 | SEED-PO-X với `CreatedAt = fn_VnNow() − 24 giờ 01 phút` | Như N+01 | [API]: 4xx (400/409 `[?]`), `Success=false`.<br>[DB]: PO X, L1, L2, `DeliveryScheduleDate` không đổi; `RowVer` không đổi. | Boundary |
| IT_B5_N+05 | SEED-PO-X; có phiếu nhập NCC tham chiếu X đã **xác nhận** | Như N+01 | [API]: 4xx `[?]`.<br>[DB]: Không đổi. | Abnormal |
| IT_B5_N+06 | SEED-PO-X; có phiếu nhập tham chiếu X ở trạng thái `PENDING` (chưa xác nhận) | Như N+01 | [API]: Theo đặc tả `[?]` ("chưa nhận hàng" tính từ phiếu đã xác nhận hay mọi phiếu); không 500.<br>[DB]: Khớp kỳ vọng đã khóa. | Boundary |
| IT_B5_N+07 | SEED-PO-X; X đã có `PurchasePayment` (`PaymentStatus` đã thanh toán) | Như N+01 | [API]: 4xx `[?]`.<br>[DB]: Không đổi. | Abnormal |
| IT_B5_N+08 | SEED-PO-X | Như N+01 nhưng `reason: ""` (lặp lại với thiếu `reason`) | [API]: 400.<br>[DB]: Không đổi. | Abnormal |
| IT_B5_N+09 | SEED-PO-X | Như N+01 với `reason` dài 500 ký tự | [API]: 200.<br>[DB]: Cập nhật; lý do lưu đủ 500 ký tự `[?]`. | Boundary |
| IT_B5_N+10 | SEED-PO-X | Như N+01 với `reason` dài 501 ký tự | [API]: 400; không 500.<br>[DB]: Không đổi. | Boundary |
| IT_B5_N+11 | SEED-PO-X; NCC khác S2 `ACTIVE` | Như N+01, thêm `supplierId: S2` vào body | [API]: 200 (trường thừa bị bỏ qua) hoặc 400 `[?]`.<br>[DB]: `SupplierId` của X **không đổi**. | Boundary |
| IT_B5_N+12 | SEED-PO-X; PO Z khác có dòng LZ | `lines` chứa `purchaseOrderLineId: LZ` | [API]: 400/404 `[?]`.<br>[DB]: Cả X và Z không đổi. | Abnormal |
| IT_B5_N+13 | SEED-PO-X | `lines` chỉ có L1 (thiếu L2) | [API]: Theo đặc tả `[?]` (400, hoặc 200 giữ L2).<br>[DB]: L2 **không bị xóa**; không đổi NVL của dòng. | Boundary |
| IT_B5_N+14 | SEED-PO-X | `expectedDeliveryCount: 2`, `expectedDeliveryDates` chỉ 1 ngày | [API]: 400 (DEV-ALL-113).<br>[DB]: Không đổi. | Abnormal |
| IT_B5_N+15 | SEED-PO-X | L1 `orderedQty: 0` (lặp lại với `-1`, và `unitPrice: -1`) | [API]: 400; không 500.<br>[DB]: Không đổi. | Abnormal |
| IT_B5_N+16 | SEED-PO-X; lấy `RowVer` R0 của X qua E07 | 1) E23 như N+01 (200) → 2) E10 `reprice` với `rowVer=R0` | [API]: Bước 2 trả 409 (E23 đã đổi `RowVer`; DTO E23 không có `RowVer`).<br>[DB]: Giá trị sau bước 1 được giữ; bước 2 không ghi. | Abnormal |
| IT_B5_N+17 | SEED-PO-X; token Accountant (lặp lại với WarehouseKeeper) | `PUT /api/v1/manager/purchase-orders/{X}`, body như N+01 | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B5_N+18 | Không có token | Như N+17 | [API]: 401.<br>[DB]: Không đổi. | Abnormal |
| IT_B5_N+19 | Không có PO id 999999 | `PUT .../purchase-orders/999999`, body hợp lệ | [API]: 404 `[?]`.<br>[DB]: Không đổi. | Abnormal |
| IT_B5_N+20 | SEED-PO-X | `GET /api/v1/manager/purchase-orders/{X}` và `GET /api/v1/manager/purchase-order-tracking/{X}` | [API]: E02 `canEdit=true`, `orderDate`, `expectedDeliveryDates` khớp DB; E07 `permissions.canEditOrder=true`.<br>[DB]: Không đổi. | Normal |
| IT_B5_N+21 | SEED-PO-X nhưng `CreatedAt` quá 24 giờ (lặp lại với X đã thanh toán) | Như N+20 | [API]: `canEdit=false`, `permissions.canEditOrder=false`.<br>[DB]: Không đổi. | Boundary |
| IT_B5_N+22 | SEED-BUDGET; token Manager | `GET /api/v1/manager/purchase-orders/budget-check?orderId=O&amount=300000` | [API]: 200; `Data` chỉ có **một** khóa `isOverBudget=false`; không lộ tiền gia công, ngưỡng hay tổng đã mua.<br>[DB]: Không đổi. | Normal |
| IT_B5_N+23 | SEED-BUDGET | `...?orderId=O&amount=500000` | [API]: `isOverBudget=true` (600k + 500k > 1 000k; cộng dồn PO đã có `[?]`).<br>[DB]: Không đổi. | Normal |
| IT_B5_N+24 | SEED-BUDGET | `...?orderId=O&amount=400000` (đúng bằng ngưỡng) | [API]: `isOverBudget=false` (vượt = lớn hơn ngưỡng `[?]`).<br>[DB]: Không đổi. | Boundary |
| IT_B5_N+25 | SEED-BUDGET | `...?orderId=O&amount=400000.01` | [API]: `isOverBudget=true`.<br>[DB]: Không đổi. | Boundary |
| IT_B5_N+26 | SEED-BUDGET nhưng `MaterialBudgetPercent IS NULL` | `...?orderId=O&amount=99999999` | [API]: `isOverBudget=false` (không đặt ngưỡng `[?]`).<br>[DB]: Không đổi. | Boundary |
| IT_B5_N+27 | SEED-BUDGET, thêm 1 PO của O đã **hủy** trị giá 500 000 | `...?orderId=O&amount=300000` | [API]: `isOverBudget=false` (PO hủy không tính `[?]`).<br>[DB]: Không đổi. | Boundary |
| IT_B5_N+28 | SEED-BUDGET với `MaterialBudgetPercent=0` | `...?orderId=O&amount=1` | [API]: `isOverBudget=true` `[?]`.<br>[DB]: Không đổi. | Boundary |
| IT_B5_N+29 | Không có đơn 999999 | `...?orderId=999999&amount=1000` | [API]: 404 `[?]`; không 500.<br>[DB]: Không đổi. | Abnormal |
| IT_B5_N+30 | — | Thiếu `orderId` (lặp lại với `amount=abc`) | [API]: 400.<br>[DB]: Không đổi. | Abnormal |
| IT_B5_N+31 | SEED-BUDGET | `...?orderId=O&amount=0` (lặp lại với `amount=-1`) | [API]: 400 hoặc `isOverBudget=false` `[?]`; không 500.<br>[DB]: Không đổi. | Boundary |
| IT_B5_N+32 | SEED-BUDGET; token Accountant | `GET /api/v1/manager/purchase-orders/budget-check?orderId=O&amount=1` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B5_N+33 | SEED-PO-Y; token Accountant; `RowVer` hiện tại | `PUT /api/v1/accountant/purchase-payments/{Y}/actual-amount` `{amount: 850000, rowVer}` | [API]: 200 (lần đầu không cần `reason`).<br>[DB]: `ActualAmount=850000.00`; `ActualAmountSetAt` ≈ `fn_VnNow()` (±1 phút); `RowVer` đổi; `AuditLog` `[?]`. | Normal |
| IT_B5_N+34 | Y sau N+33 (`ActualAmountSetAt = now − 2 giờ`) | `{amount: 900000, reason: "Hóa đơn điều chỉnh", rowVer}` | [API]: 200.<br>[DB]: `ActualAmount=900000.00`; `ActualAmountSetAt` **không đổi** (chỉ đặt lần đầu). | Normal |
| IT_B5_N+35 | Như N+34 | `{amount: 900000, rowVer}` (không có `reason`) | [API]: 400.<br>[DB]: `ActualAmount` giữ 850000. | Abnormal |
| IT_B5_N+36 | Y với `ActualAmountSetAt = now − 23 giờ 59 phút` | Như N+34 | [API]: 200.<br>[DB]: `ActualAmount=900000.00`. | Boundary |
| IT_B5_N+37 | Y với `ActualAmountSetAt = now − 24 giờ 01 phút` | Như N+34 | [API]: 4xx `[?]`.<br>[DB]: `ActualAmount` không đổi. | Boundary |
| IT_B5_N+38 | SEED-PO-Y | `{amount: 0, rowVer}` | [API]: 400; không 500 (không để `CK_PO_ActualAmount` bắn lỗi).<br>[DB]: `ActualAmount IS NULL`, `ActualAmountSetAt IS NULL`. | Boundary |
| IT_B5_N+39 | SEED-PO-Y | `{amount: -1, rowVer}` | [API]: 400; không 500.<br>[DB]: Không đổi. | Abnormal |
| IT_B5_N+40 | SEED-PO-Y | `{amount: 0.01, rowVer}` | [API]: 200.<br>[DB]: `ActualAmount=0.01`. | Boundary |
| IT_B5_N+41 | Y sau N+33 | `{amount: 900000, reason: <501 ký tự>, rowVer}` | [API]: 400.<br>[DB]: Không đổi. | Boundary |
| IT_B5_N+42 | PO W ở trạng thái thường (`ORDERED`), không phải Chốt không bù | `PUT .../purchase-payments/{W}/actual-amount` `{amount: 100000, rowVer}` | [API]: 4xx `[?]`.<br>[DB]: `ActualAmount`, `ActualAmountSetAt` của W vẫn NULL. | Abnormal |
| IT_B5_N+43 | SEED-PO-Y; `RowVer` cũ (PO đã bị sửa sau khi đọc) | `{amount: 850000, rowVer: <cũ>}` | [API]: 409.<br>[DB]: Không đổi. | Abnormal |
| IT_B5_N+44 | SEED-PO-Y; token Admin (lặp lại với Manager) | Như N+33 | [API]: 403 (prefix `accountant` không gồm Admin).<br>[DB]: Không đổi. | Abnormal |
| IT_B5_N+45 | Không có PO 999999 | `PUT .../purchase-payments/999999/actual-amount` | [API]: 404 `[?]`.<br>[DB]: Không đổi. | Abnormal |
| IT_B5_N+46 | SEED-PO-Y; PO W thường | `GET /api/v1/accountant/purchase-payments/{Y}` trước và sau N+33; `GET .../{W}` | [API]: Y trước: `permissions.canSetActualAmount=true`, `actualAmountSetAt=null`; Y sau: `actualAmountSetAt` khác null; W: `canSetActualAmount=false`.<br>[DB]: Không đổi. | Normal |
| IT_B5_N+47 | SEED-PO-Y (`ActualAmount IS NULL`) | `POST /api/v1/accountant/purchase-payments/{Y}/confirm` `{paymentDate, paidAmount: 850000, paymentMethod: "BankTransfer", rowVer}` | [API]: 4xx `[?]` (phải có giá trị thực tế trước khi thanh toán).<br>[DB]: Không INSERT `PurchasePayment`; `PaymentStatus` vẫn `UNPAID`; `PaidAmount` không đổi. | Abnormal |
| IT_B5_N+48 | Y sau N+33 | Như N+47 với `rowVer` mới | [API]: 200.<br>[DB]: INSERT 1 `PurchasePayment` (`Amount=850000`); `PaymentStatus` đổi; `ActualAmount` vẫn 850000. | Normal |
| IT_B5_N+49 | Y sau N+33 | Như N+48, thêm `actualAmount: 1` vào body | [API]: 200 (trường thừa bị bỏ qua `[?]`).<br>[DB]: `ActualAmount` vẫn 850000 (không bị ghi đè thành 1). | Boundary |
| IT_B5_N+50 | PO W thường, `ActualAmount IS NULL` | `POST .../purchase-payments/{W}/confirm` body hợp lệ | [API]: 200 (đơn thường không cần giá trị thực tế).<br>[DB]: INSERT `PurchasePayment`; `ActualAmount IS NULL`. | Normal |
| IT_B5_N+51 | Kết nối DB trực tiếp; PO bất kỳ | `UPDATE PurchaseOrder SET ActualAmount = 0 WHERE PurchaseOrderId = <id>` | [API]: —<br>[DB]: SQL Server từ chối do vi phạm `CK_PO_ActualAmount`; giá trị cũ giữ nguyên (`ActualAmount = NULL` thì hợp lệ). | Abnormal |

---

## Batch 6 — Nhập kho NVL & thiếu giao

Delta: `ShortDeliveryListItemDto.NoReplenishReason` (`string?`) trong `GET manager/short-deliveries` và `GET warehouse-keeper/short-deliveries`.

Seed (gọi tắt **SEED-SD**): phiếu nhập NCC R1 đã xác nhận, nhập thiếu → yêu cầu thiếu giao SD1 (`SHORT_DELIVERY`) chưa xử lý; tương tự R2 → SD2.

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| [SỬA] TC hiện có kiểm shape danh sách `short-deliveries` (Manager và WarehouseKeeper) | Như TC gốc | Như TC gốc | [API]: Bổ sung trường `noReplenishReason` (null với phiếu chưa xử lý hoặc `REPLENISH`).<br>[DB]: Không đổi. | Normal |
| IT_B6_N+01 | SEED-SD; token Manager | 1) `POST /api/v1/manager/short-deliveries/{SD1}/resolve` `{resolution: "NO_REPLENISH", note: "NCC hết hàng, không giao bù"}` → 2) `GET /api/v1/manager/short-deliveries` | [API]: Phần tử SD1 có `resolution="NO_REPLENISH"`, `noReplenishReason="NCC hết hàng, không giao bù"`.<br>[DB]: `Request.ShortageResolution='NO_REPLENISH'`; ghi chú lưu ở `ResultNote`/`DecisionNote` `[?]`. | Normal |
| IT_B6_N+02 | Đã chạy N+01; token WarehouseKeeper | `GET /api/v1/warehouse-keeper/short-deliveries` | [API]: SD1 có cùng `noReplenishReason` (controller ép `ResolvedOnly=true`).<br>[DB]: Không đổi. | Normal |
| IT_B6_N+03 | SEED-SD; token Manager | Resolve SD2 `{resolution: "REPLENISH", note: "Giao bù đợt 2", lines: [...], expectedDeliveryCount: 1, expectedDeliveryDates: ["2026-12-20"]}` → GET danh sách | [API]: SD2 `noReplenishReason=null`.<br>[DB]: `ShortageResolution='REPLENISH'`. | Normal |
| IT_B6_N+04 | SEED-SD (SD1 chưa xử lý); token Manager | `GET /api/v1/manager/short-deliveries` | [API]: SD1 `resolution=null`, `noReplenishReason=null`.<br>[DB]: Không đổi. | Normal |
| IT_B6_N+05 | SEED-SD | Resolve SD1 `{resolution: "NO_REPLENISH"}` (không có `note`) → GET danh sách | [API]: SD1 `noReplenishReason=null` (không phải chuỗi rỗng `[?]`).<br>[DB]: `ShortageResolution='NO_REPLENISH'`. | Boundary |
| IT_B6_N+06 | SEED-SD | Resolve SD1 NO_REPLENISH với `note: "Hàng lỗi 30% – NCC \"Phú Thịnh\" & đối tác <A>"` → GET danh sách | [API]: `noReplenishReason` trả nguyên văn (dấu tiếng Việt, ký tự đặc biệt).<br>[DB]: Lưu nguyên văn (cột `nvarchar`). | Boundary |
| IT_B6_N+07 | SEED-SD | Resolve SD1 NO_REPLENISH với `note` dài 1000 ký tự → GET danh sách | [API]: 200; `noReplenishReason` đủ 1000 ký tự.<br>[DB]: Lưu đủ (`nvarchar(1000)`). | Boundary |
| IT_B6_N+08 | SEED-SD | Resolve SD1 NO_REPLENISH với `note` dài 1001 ký tự | [API]: 400 `[?]`; không 500 do cắt chuỗi.<br>[DB]: `Request` SD1 không đổi (`Status`, `ShortageResolution` vẫn chưa xử lý). | Boundary |
| IT_B6_N+09 | Đã chạy N+01 | `GET /api/v1/manager/short-deliveries/{SD1}` | [API]: `resultNote` khớp `noReplenishReason` ở danh sách `[?]`.<br>[DB]: Không đổi. | Normal |
