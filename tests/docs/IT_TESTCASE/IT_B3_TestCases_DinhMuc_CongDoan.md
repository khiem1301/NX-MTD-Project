# Integration Test Cases — Batch 3: Định mức mã hàng & Công đoạn (`IT_B3_xxx`)

Nguồn: `IT_CONTRACT — Batch 3`. Phân loại theo ISTQB: **Normal** · **Abnormal** · **Boundary**. Bộ này chỉ kiểm tra tương tác **API ↔ Auth ↔ DB**.

> **Phạm vi trùng với Batch 2:** các ca về ảnh phụ, upload ảnh mẫu, validate ProductCode/Description và CRUD chung của Product đã có ở `IT_B2_107`–`IT_B2_139`. Batch 3 chỉ nhắc lại các ca đại diện, và tập trung vào phần mới: **FK ghép theo ProductId**, **trigger** (`trg_ProductMarker_Check`, `trg_ProductMarkerRatio_Check`, `trg_PieceRate_Approved`), **`UX_Operation_FinalStep`**, **`UQ_PieceRate`**, luồng duyệt đơn giá, và nhập Excel công đoạn.

## 0. Quy ước chung

**HTTP kỳ vọng**
- `401` thiếu/hết hạn/sai chữ ký token. `403` sai role ở prefix. `404` không có tài nguyên, không có route, hoặc `{id:int}` không khớp. `405` có route nhưng sai method. `400` dữ liệu sai. `409` trùng UNIQUE hoặc xung đột trạng thái.
- **Bất kỳ `500` nào cũng là FAIL.** Body lỗi không được lộ tên constraint, tên trigger, `SqlException` hay stack trace. Lỗi do trigger chặn (`RAISERROR`/`THROW`) phải được map thành 400/409.
- `ToResponse` (cách map `Result` sang HTTP) chưa được đọc, nên các mã 400/404/409 trong bảng là kỳ vọng theo nghiệp vụ. Nếu khác thì ghi lại, nhưng `500` luôn là FAIL.

**Quy ước cho vế [DB]**
- Trạng thái lưu VIẾT HOA:
  - `Product`, `ProductComponent`, `ProductComponentMaterial`, `ProductMarker`, `Operation`: `ACTIVE`, giá trị ngừng dùng là `DISCONTINUED` `[?]`.
  - `Operation.TeamType`: `SEWING` / `CUTTING` `[?]`.
  - `PieceRate.Status`: `DRAFT`, `PENDING_APPROVAL` `[?]`, `APPROVED` `[?]`, `REJECTED` `[?]`.
  - Assert thêm rằng không có giá trị PascalCase (`Sewing`, `PendingApproval`) bị lưu nhầm.
- "DB không đổi" = snapshot các bảng liên quan trước và sau khi gọi trùng nhau (`COUNT(*)` và các cột nghiệp vụ, gồm cả `AuditLogs`).
- Với bảng có trigger: **assert trực tiếp trên DB**, không chỉ tin vào response.
- Các cột ngày (`EffectiveDate`, `SubmittedAt`, `ApprovedAt`, `CreatedAt`) không bao giờ được là `0001-01-01`.

**Viết tắt URL:** `A/` = `/api/v1/admin/`, `AC/` = `/api/v1/accountant/`. Tên controller: `products`, `operations`, `operationgroups`, `piecerates`.

**Dữ liệu nền S0** (seed bằng `TestDataSeeder`, reset trước mỗi test)

- **Token:** TK_ADM, TK_ACC, TK_MGR, TK_WK, TK_TL, TK_WRK, TK_EXP (hết hạn), TK_FORGED (sai chữ ký).
- **Material:** MA1 `V-0001` "Kaki" FABRIC, màu Đen; MA2 `V-0002` "Kaki" FABRIC, màu `''`; MA3 `PL-0001` TRIM; MA4 `V-0003` FABRIC, đã ngừng dùng `[?]`.

**PR1 `SP001`** (`ACTIVE`, đơn OD1, mã hàng chính dùng cho hầu hết các test)

- **Màu và biến thể:** `ProductColor` PC_DEN "Đen", PC_TRANG "Trắng". `ProductVariant` (Đen, M), (Đen, L), (Trắng, M), đều do đơn hàng tạo.
- **Components:** C1 "Thân trước" (PANEL, 1, đang được dùng); C2 "Túi" (PANEL, 2, chưa dùng); C3 "Nhãn" (TRIM, 1).
- **Định mức và bìa:**
  - Định mức: (C1, Đen, MA1).
  - Nhóm bìa 1 gồm chi tiết C1 và vải (1, Đen, MA1).
  - `ProductMarker` của OD1: `MarkerNo=1`, `MarkerCode="S1"`, `LengthM=5.20`, `WidthM=1.50`. Ratio: M:2, L:1.
- **Operation:**
  - OP1 `CD01`, seq 1, ACTIVE, thuộc OG1, chi tiết [C1].
  - OP2 `CD02`, seq 2, ACTIVE.
  - OP3 `CD99`, `IsFinalStep=1`, ACTIVE.
  - OP4 `CD98`, `IsFinalStep=1`, đã ngừng `[?]`.
  - OP5 `CD05`, đã ngừng `[?]`, thuộc OG1.
- **OperationGroup:** OG1 "Nhóm May" (gồm OP1, OP5, nên `OperationCount=2`); OG2 "Nhóm Rỗng" (0 công đoạn).
- **PieceRate:**
  - PR_D1: OP1, 2026-12-01, `DRAFT`, Rate 1500.
  - PR_P1: OP2, 2026-12-01, chờ duyệt `[?]`, 2000.
  - PR_A1: OP1, 2026-01-01, đã duyệt `[?]`, 1200.
  - PR_R1: OP2, 2026-11-01, bị từ chối `[?]`, `DecisionNote` = "Sai giá".

**PR2 `SP002`** (`ACTIVE`, đơn OD2, mã hàng khác, dùng làm mục tiêu cho các ca chéo mã hàng và IDOR)

- Màu PC2_XANH "Xanh", biến thể (Xanh, M), component C9 "Thân sau".
- OperationGroup OG9 "Nhóm B", Operation OP9 `CD01` (trùng mã với OP1 nhưng khác mã hàng).
- PieceRate PR_P9: OP9, chờ duyệt.

**PR3 `SP003`:** đã ngừng `[?]`, không có công đoạn.

**File mẫu:** `spec_ok.xlsx`, `spec_err.xlsx`; `ops_ok.xlsx` (2 sheet "May", "Cắt"; có cột ĐƠN GIÁ, NHÓM, CHI TIẾT); `ops_err.xlsx` (dòng thứ 3 có `ParseError`); `ops_2final.xlsx` (2 dòng `IsFinal`); `corrupt.xlsx`; `not_excel.pdf`; `big_6mb.xlsx` (khoảng 6 MB).

---

## 1. Ma trận phân quyền chéo Admin ↔ Accountant

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| IT_B3_001 | S0 | Không gửi token: `GET A/products`, `GET AC/operations?productId=<PR1>`, `GET A/piecerates`, `GET AC/operationgroups?productId=<PR1>` | [API]: 401 với cả 4.<br>[DB]: không đổi. | Abnormal |
| IT_B3_003 | TK_ADM | `GET AC/operations?productId=<PR1>`; `GET AC/piecerates`; `GET AC/products` | [API]: **403** với cả 3 (prefix accountant chỉ cho `Accountant`).<br>[DB]: không đổi. | Abnormal |
| IT_B3_004 | TK_ADM | `POST AC/operations {…}`; `POST AC/piecerates {OperationId:<OP2>, Rate:2500, EffectiveDate:"2027-01-01"}`; `POST AC/piecerates/<PR_D1>/submit` | [API]: **403** với cả 3.<br>[DB]: không có Operation/PieceRate mới; PR_D1 vẫn `DRAFT`.<br>Delta 07/12/2026: bỏ 2 request `piece-rates` (route đã xóa). | Abnormal |
| IT_B3_005 | TK_ADM | `POST A/operations {…}`; `PUT A/operations/<OP1> {…}`; `POST A/operations/<OP1>/discontinue`; `POST A/operations/import-data?productId=<PR1>` | [API]: 404/405 (route ghi của Admin đã bị gỡ, DEV-ALL-117).<br>[DB]: `Operation` không đổi. | Abnormal |
| IT_B3_006 | TK_ADM | `POST A/operationgroups {ProductId:<PR1>, GroupName:"X"}`; `PUT A/operationgroups/<OG1> {…}`; `DELETE A/operationgroups/<OG2>`; `PUT A/operationgroups/operations {…}` | [API]: 404/405.<br>[DB]: `OperationGroup` và `Operation.OperationGroupId` không đổi. | Abnormal |
| IT_B3_007 | TK_ADM | `POST A/piecerates {…}`; `PUT A/piecerates/<PR_D1> {…}`; `POST A/piecerates/submit-many {Ids:[<PR_D1>]}` | [API]: 404/405.<br>[DB]: `PieceRate` không đổi. | Abnormal |
| IT_B3_009 | TK_ACC | `POST AC/piecerates/<PR_P1>/approve`; `POST AC/piecerates/<PR_P1>/reject` | [API]: 404/405 (không có route ở prefix accountant).<br>[DB]: không đổi. | Abnormal |
| IT_B3_010 | TK_ACC | `GET A/products`; `PUT A/products/<PR1>/spec {…}`; `POST A/products/<PR1>/import-data {…}` | [API]: 403.<br>[DB]: spec của PR1 không đổi. | Abnormal |
| IT_B3_011 | TK_ACC | `GET AC/products/<PR1>` (chi tiết); `POST AC/products {…}`; `PUT AC/products/<PR1>/spec {…}`; `POST AC/products/<PR1>/discontinue` | [API]: 404/405 (Accountant chỉ có B1–B3).<br>[DB]: PR1 không đổi. | Abnormal |
| IT_B3_012 | TK_MGR, TK_WK, TK_TL, TK_WRK (lần lượt) | `GET A/products`; `GET AC/operations?productId=<PR1>`; `GET A/piecerates`; `POST AC/piecerates {…}` | [API]: 403 với mọi tổ hợp (không có Manager ở bất kỳ controller nào của batch này).<br>[DB]: không có PieceRate mới.<br>Delta 07/12/2026: bỏ request `POST AC/piece-rates` (route đã xóa). | Abnormal |
| IT_B3_013 | TK_MGR | `POST A/products/<PR1>/import-data` (comment nói "Admin / Quản đốc nhập Excel") | [API]: 403.<br>[DB]: không đổi. | Abnormal |
| IT_B3_014 | TK_ADM | `GET A/operations?productId=<PR1>`; `GET A/operationgroups?productId=<PR1>` | [API]: 200 (Admin chỉ được xem).<br>[DB]: không đổi. | Normal |
| IT_B3_015 | TK_ADM | `GET /api/v1/ADMIN/PieceRates`; `GET /api/v1/admin/piece-rates` | [API]: dạng chữ hoa → 200 (route không phân biệt hoa/thường); dạng kebab `piece-rates` → 200 hoặc 404 tùy route transformer `[?]`; ghi lại.<br>[DB]: không đổi. | Boundary |

## 2. Product — các ca đại diện (bổ sung cho Batch 2)

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| IT_B3_016 | TK_ADM | `POST A/products {ProductCode:"SP300", Description:"Quần tây"}` | [API]: 201.<br>[DB]: `Product(SP300, Status='ACTIVE')`, `CreatedAt` ≈ hiện tại (giờ VN); chưa có `ProductColor`/`ProductVariant`/`Operation` nào. | Normal |
| IT_B3_017 | SP001 tồn tại | POST `ProductCode:"SP001"`; gửi **đồng thời** 2 POST `"SP301"` | [API]: SP001 → 409; ca đồng thời → 1 request 201, 1 request 409; không 500.<br>[DB]: `COUNT(SP301) = 1`. | Abnormal |
| IT_B3_018 | TK_ADM | ProductCode dài 30 / 31 ký tự; `ProductCode:"SPĐẶC"` (Unicode trong cột varchar) | [API]: 30 → 201; 31 → 400; Unicode → 400 (không lưu thành `SP??C`); không 500.<br>[DB]: chỉ ca hợp lệ được lưu. | Boundary |
| IT_B3_019 | TK_ADM | POST SP302 với `ExtraImages` gồm 6 key | [API]: 400 (giới hạn 5 ảnh chỉ nằm ở comment, nên API phải tự chặn).<br>[DB]: **Rollback**: không có Product SP302; không có ảnh phụ mồ côi. | Abnormal |
| IT_B3_020 | TK_ADM | `GET A/products/<PR1>` | [API]: 200; `Colors` = ["Đen", "Trắng"] (lấy từ `ProductColor`); `IsUsed=true`; có `History[]`.<br>[DB]: `Colors` khớp `ProductColor WHERE ProductId=PR1`. | Normal |
| IT_B3_021 | TK_ACC | `GET AC/products?Status=Active&PageSize=500`; `?Page=-5` | [API]: PageSize ngoài 1–100 hoặc Page < 1 → 400.<br>[DB]: không đổi. | Boundary |
| IT_B3_022 | TK_ACC | `GET AC/products?SortDir=ASC`; `?SortDir=xyz` | [API]: `ASC` → tăng dần (không phân biệt hoa/thường); `xyz` → giảm dần.<br>[DB]: không đổi. | Boundary |
| IT_B3_023 | TK_ACC | `GET AC/products/sample-image?key=../../appsettings.json` | [API]: 400/404, không trả nội dung file hệ thống.<br>[DB]: không đổi. | Abnormal |
| IT_B3_024 | PR1 có Operation và PieceRate | `POST A/products/<PR1>/discontinue` | [API]: 200 hoặc 409 `[?]`; không 500.<br>[DB]: `Operation`, `PieceRate`, `ProductMarker` của PR1 không bị xóa và không bị đổi trạng thái theo (không cascade). | Abnormal |

## 3. Spec `PUT A/products/{id}/spec` — FK ghép cùng ProductId và toàn vẹn

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| IT_B3_025 | PR1 như S0 | `GET A/products/<PR1>/spec`; `GET AC/products/<PR1>/spec` | [API]: 200 với cả hai, dữ liệu giống nhau.<br>- `Variants[].Color` lấy qua join `ProductColor`.<br>- `Norms[]` có `MaterialCode`, `MaterialName`, `Unit`, `MaterialColor`.<br>- `MarkerFabrics[]` có dòng (1, Đen, MA1).<br>[DB]: dữ liệu trả về khớp các join `ProductVariant`–`ProductColor` và `ProductComponentMaterial`–`Material`. | Normal |
| IT_B3_026 | PR1 như S0 | PUT spec:<br>- Components = C1, C2, C3 (giữ `ProductComponentId`) + "Cổ" (PANEL, 1)<br>- Variants = 3 biến thể hiện có<br>- Norms = (Thân trước, Đen, MA1), (Cổ, Đen, MA2), (Thân trước, Trắng, MA2)<br>- MarkerComponents = (1, Thân trước), (1, Cổ)<br>- MarkerColors = (1, Đen), (1, Trắng) | [API]: 200 — nhóm bìa không còn bìa của đơn chưa xong; chi tiết cùng nhóm dùng chung vải trong một màu.<br>[DB]: thêm chi tiết, thay định mức, ProductVariant và màu không đổi. | Normal |
| IT_B3_027 | PR1 như S0 | PUT spec chỉ gửi Variants của màu **Đen** (bỏ biến thể màu Trắng) | [API]: 200.<br>[DB]: biến thể (Trắng, M) **không** bị xóa và không bị đổi `Status`; định mức của màu Trắng không bị động tới (chỉ thay định mức của các màu có trong danh sách). | Normal |
| IT_B3_028 | C2 "Túi" chưa dùng; C1 đang được dùng (OperationComponent, đơn OD1) | PUT spec bỏ cả C1 và C2 khỏi Components (kèm bỏ định mức/bìa liên quan) | [API]: 200/409 khi nhóm bìa không còn bìa của đơn chưa xong (còn thì 400).<br>[DB]: chi tiết chưa dùng bị xóa, chi tiết đang dùng chỉ ngừng. | Normal |
| IT_B3_029 | PR1 có màu Đen, Trắng | Norm `(Thân trước, "Xanh", MA1)` — màu "Xanh" chỉ có ở PR2 | [API]: 400.<br>[DB]: **Rollback toàn bộ**: Components/Norms/Markers của PR1 không đổi; **không 500** do vi phạm `FK_PCM_Color` (FK ghép ProductColorId + ProductId). | Abnormal |
| IT_B3_030 | C9 thuộc PR2 | PUT spec PR1 với Component `{ProductComponentId:<C9>, ComponentName:"Thân sau", …}` | [API]: 400/404 (chi tiết thuộc mã hàng khác, là IDOR chéo mã hàng).<br>[DB]: C9 của PR2 **không** bị đổi tên/loại; PR1 không đổi. | Abnormal |
| IT_B3_031 | Biến thể (Xanh, M) thuộc PR2 | PUT spec PR1 với Variant `{ProductVariantId:<PV của PR2>, Color:"Xanh", SizeCode:"M"}` | [API]: 400/404.<br>[DB]: `ProductVariant` của PR2 không đổi; PR1 không có màu Xanh. | Abnormal |
| IT_B3_032 | PR1 như S0 | Variant mới chưa tồn tại `(Đen, XL)` không có `ProductVariantId` | [API]: 400, hoặc 200 nhưng bỏ qua biến thể mới `[?]`.<br>[DB]: **không** có dòng `ProductVariant` (Đen, XL) (spec không được tạo biến thể). | Abnormal |
| IT_B3_033 | TK_ADM | Norm với `MaterialId:999999`; với `MaterialId:<MA4>` (đã ngừng) | [API]: 999999 → 400/404 (không 500 do `FK_PCM_Material`); MA4 → 400 `[?]`.<br>[DB]: Rollback, không đổi. | Abnormal |
| IT_B3_034 | TK_ADM | Hai Norm trùng `(Thân trước, Đen, MA1)` trong cùng request | [API]: 400 (hoặc gộp thành 1 `[?]`); không 500 do `UQ_PCM`.<br>[DB]: không có dòng trùng. | Abnormal |
| IT_B3_035 | TK_ADM | Hai Norm `(Thân trước, Đen, MA1)` và `(Thân trước, Đen, MA2)` | [API]: 400 (PRODUCT_SPEC_INVALID) — mỗi chi tiết cắt chỉ một vải trong một màu.<br>[DB]: không đổi. | Normal |
| IT_B3_036 | TK_ADM | Hai Component cùng tên "Túi"; tên chỉ khác hoa/thường `"túi"` so với "Túi" có sẵn | [API]: 400/409; ca hoa/thường ghi lại theo collation `[?]`; không 500 do `UQ_PC`.<br>[DB]: không đổi. | Abnormal |
| IT_B3_037 | TK_ADM | ComponentName dài 100 / 101 ký tự có dấu; SpecNote dài 200 / 201 ký tự | [API]: bằng ngưỡng → 200; vượt ngưỡng → 400.<br>[DB]: chỉ ca hợp lệ được lưu, đúng dấu. | Boundary |
| IT_B3_038 | TK_ADM | `ComponentType:"BUTTON"`; `"panel"`; `"PANELXXXXXX"` (11 ký tự); `""` | [API]: 400 (DB không có CHECK, nên API phải chặn); `panel` → 400 hoặc chuẩn hóa `[?]`; 11 ký tự → 400, không 500 (cột `varchar(10)`).<br>[DB]: không tồn tại `ComponentType` nào ngoài {`PANEL`, `TRIM`}. | Boundary |
| IT_B3_039 | TK_ADM | `PiecesPerGarment`: `0`; `-1`; `1`; `32767`; `32768` | [API]: 0 / −1 → 400; 1 → 200; 32767 → 200 hoặc 400 `[?]`; 32768 → 400 (tràn `short` khi bind), không 500.<br>[DB]: chỉ ca hợp lệ được lưu. | Boundary |
| IT_B3_040 | TK_ADM | MarkerComponents với `MarkerNo`: `0`; `255`; `256`; `-1` (DTO là int, DB là `tinyint`) | [API]: 255 → 200 (hoặc 400 theo giới hạn nghiệp vụ `[?]`); 256 / −1 → **400**, không 500 do tràn `tinyint`; 0 → 400 `[?]`.<br>[DB]: không tồn tại `MarkerNo` ngoài [0..255]. | Boundary |
| IT_B3_041 | TK_ADM | MarkerComponents trỏ tới `"Tay áo"` (không có trong Components); MarkerColors trỏ tới màu "Xanh" (không có ở PR1) | [API]: 400 (`MarkerNo` không có FK, nên Service phải chặn).<br>[DB]: không đổi. | Abnormal |
| IT_B3_042 | TK_ADM | MarkerColors (1, Đen) nhưng không có Norm vải nào cho màu Đen ở các chi tiết của nhóm 1 | [API]: 400 (backend không suy ra được vải) hoặc 200 không tạo `ProductMarkerFabric` `[?]`; không 500.<br>[DB]: không có dòng `ProductMarkerFabric` mà `MaterialId` NULL hoặc sai. | Abnormal |
| IT_B3_043 | Nhóm 1 có 2 chi tiết cùng màu Đen nhưng định mức vải khác nhau (MA1, MA2) | PUT spec như mô tả | [API]: 400 (một cặp nhóm bìa + màu chỉ có một vải) hoặc chọn theo quy tắc `[?]`; **không 500** do `UQ_PMF`.<br>[DB]: không có hai dòng `ProductMarkerFabric` trùng (ProductId, MarkerNo, ProductColorId). | Abnormal |
| IT_B3_044 | TK_ADM | Body thiếu một trong 5 mảng (ví dụ không có `MarkerColors`); hoặc mảng đó là `null` | [API]: 400 (cả 5 mảng đều non-nullable); không 500 / NullReference.<br>[DB]: không đổi. | Abnormal |
| IT_B3_045 | Fault-injection: trigger test-only `THROW` khi INSERT `ProductMarkerFabric` | PUT spec hợp lệ như IT_B3_026 | [API]: lỗi có kiểm soát (ghi lại mã).<br>[DB]: **Rollback sạch**: không có "Cổ"; định mức cũ còn nguyên (không bị DELETE trước khi INSERT thất bại). | Abnormal |
| IT_B3_046 | PR1 như S0 | Gửi **đồng thời** 2 PUT spec (A thêm "Cổ", B thêm "Vai") | [API]: cả hai 200, hoặc 1 request 409; không 500 (deadlock hay `UQ_PC` phải được xử lý).<br>[DB]: trạng thái cuối khớp đúng một request; không có dòng `ProductComponentMaterial`/`ProductMarkerComponent` mồ côi. | Boundary |
| IT_B3_047 | TK_ADM | `PUT A/products/999999/spec`; `PUT A/products/abc/spec`; PUT spec cho PR3 (đã ngừng) | [API]: 404; 404; PR3 → 400 hoặc 200 `[?]`.<br>[DB]: không đổi. | Abnormal |

## 4. Nhập Excel định mức và trigger `ProductMarker` / `ProductMarkerRatio`

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| IT_B3_048 | TK_ADM | `POST A/products/excel/parse` với file `spec_ok.xlsx`; rồi `POST A/products/excel/check` với `ExcelBundleCheckDto{ProductId:<PR1>, Bundle:<kết quả parse>}` | [API]: 200 với cả hai; check trả `Spec` (mỗi dòng có `Action`) và `MissingMaterials` (rỗng).<br>[DB]: **không đổi** (snapshot mọi bảng Product*/Material). | Normal |
| IT_B3_049 | TK_ADM | check với Products có `ProductCode:"SP001"` (đã có) và `"SP400"` (mới) | [API]: 200; SP001 → `Action="Exists"`; SP400 → `Action="New"` hoặc `"Pending"`.<br>[DB]: **không** có Product SP400 (check chỉ đọc). | Normal |
| IT_B3_050 | TK_ADM | check với OrderMaterials có `MaterialCode:"V-9999"`, `RequiredQty:-5`, kèm `MaterialName:"Vải mới"` | [API]: 200; dòng `V-9999` nằm trong `MissingMaterials` (có `SuggestedName`); dòng số lượng âm có `Action="Error"`.<br>[DB]: không có `Material` mới. | Abnormal |
| IT_B3_051 | TK_ADM | Gửi body `ExcelBundleCheckDto` sang **`import-data`**; hoặc gửi `SpecWorkbookDto` sang **`excel/check`** (nhầm kiểu body) | [API]: 400 (bind thất bại hoặc dữ liệu rỗng); không 500.<br>[DB]: không đổi. | Abnormal |
| IT_B3_052 | TK_ADM | `POST A/products/<PR1>/import/preview-data?orderId=<OD1>&parts=markers` với một OrderMarker hợp lệ mới (MarkerNo 2, "S2", LengthM 6.00, WidthM 1.50, Ratios M:1, L:1) | [API]: 200; dòng có `Action="New"`; `CanImport=true`; có `OrderSizes`.<br>[DB]: **không đổi** (preview không chạm `ProductMarker`). | Normal |
| IT_B3_053 | Như IT_B3_052 | `POST A/products/<PR1>/import-data?orderId=<OD1>&parts=markers` (cùng body) | [API]: 200; `OrderMarkers=1`.<br>[DB]: có `ProductMarker(OD1, PR1, 2, 'S2', 6.00, 1.50, 'ACTIVE')`; có 2 dòng `ProductMarkerRatio` (M:1, L:1); trigger chạy không báo lỗi. | Normal |
| IT_B3_054 | TK_ADM | OrderMarker với `WidthM`: `3.50`; `3.51`; `99.99`; `100.00` | [API]: 3.50 → 200; 3.51 → **400** (khổ tối đa 3,5 m: trigger chặn hoặc validator chặn `[?]`); 99.99 → 400; 100.00 → 400 (tràn `decimal(4,2)`); **không ca nào 500**.<br>[DB]: không tồn tại `ProductMarker` nào có `WidthM > 3.50`. | Boundary |
| IT_B3_055 | TK_ADM | OrderMarker với `LengthM`: `99999.99`; `100000.00`; `0`; `-1`; `null` | [API]: 99999.99 → 200 hoặc 400 theo giới hạn nghiệp vụ; 100000 → 400 (tràn `decimal(7,2)`); 0 / −1 / null → 400 (cột NOT NULL); không 500.<br>[DB]: chỉ ca hợp lệ được lưu. | Boundary |
| IT_B3_056 | TK_ADM | OrderMarker có `MarkerCode` dài 20 / 21 ký tự; trùng (OD1, PR1, 1, "S1") với bìa đã có | [API]: 20 → 200; 21 → 400; trùng → `Action="Update"` hoặc `"Unchanged"` (không INSERT trùng); không 500 do `UQ_PM`.<br>[DB]: `COUNT(UQ_PM key) ≤ 1`. | Boundary |
| IT_B3_057 | TK_ADM | Ratios gồm `SizeCode:"XXL"` (không có trong biến thể của OD1); Ratios có `M` xuất hiện 2 lần; `PiecesPerPly:0`; `PiecesPerPly:-1`; `PiecesPerPly:32768` | [API]: 400 với từng ca (trigger `trg_ProductMarkerRatio_Check` chặn hoặc validator chặn `[?]`); ca trùng `M` không được 500 do PK ghép.<br>[DB]: **Rollback**: không có `ProductMarker` "S2" và không có ratio mồ côi. | Abnormal |
| IT_B3_058 | TK_ADM | Một OrderMarker hợp lệ + một OrderMarker có `WidthM=4.00` (bị trigger chặn) trong cùng file | [API]: 400/409; liệt kê lỗi theo `RowNumber`; không 500.<br>[DB]: **Rollback toàn bộ** (1 giao dịch): bìa hợp lệ cũng **không** được ghi. | Abnormal |
| IT_B3_059 | OD2 thuộc PR2 | `POST A/products/<PR1>/import-data?orderId=<OD2>&parts=markers` | [API]: 409 (ORDER_MARKER_INVALID).<br>[DB]: không đổi. | Abnormal |
| IT_B3_060 | TK_ADM | import-data có `HasOrderMarkers=true` nhưng **không** truyền `orderId` | [API]: 200; `Notes` ghi rằng bảng bìa của đơn đã bị bỏ qua; `OrderMarkers=0`.<br>[DB]: `ProductMarker` không đổi. | Normal |
| IT_B3_061 | TK_ADM | OrderMarker có `Status:"Active"` (PascalCase); `"PAUSED"`; `""` | [API]: `""` → 200 và lưu `ACTIVE`; `"Active"` / `"PAUSED"` → 400 (Excel chỉ nhận `ACTIVE`/`DISCONTINUED` dạng HOA) `[?]`.<br>[DB]: `ProductMarker.Status` chỉ là `ACTIVE` hoặc `DISCONTINUED`. | Boundary |
| IT_B3_062 | TK_ADM | import-data `?parts=COMPONENTS,norms,,components` | [API]: 200 với màu chưa có nhóm bìa; parts không phân biệt hoa thường, bỏ rỗng/trùng.<br>[DB]: có chi tiết và định mức, không ghi sơ đồ. | Boundary |
| IT_B3_063 | C2 chưa dùng, C1 đang dùng; file không chứa C1 và C2 | import-data `?replace=true&parts=components` | [API]: 200; `Removed=2`.<br>[DB]: C2 bị DELETE; C1 chuyển `Status` sang ngừng dùng `[?]`; `OperationComponent` (OP1, C1) không mồ côi. | Normal |
| IT_B3_064 | TK_ADM | `POST A/products/<PR1>/import?replace=false` với file `spec_err.xlsx` | [API]: 400; liệt kê lỗi theo dòng.<br>[DB]: **Rollback**: không dòng hợp lệ nào được ghi. | Abnormal |
| IT_B3_065 | TK_ADM | `import` / `import/preview` không gửi `file` (IFormFile non-nullable); gửi `corrupt.xlsx`; gửi `not_excel.pdf` | [API]: 400 với cả 3; **không 500 / NullReference**.<br>[DB]: không đổi. | Abnormal |
| IT_B3_066 | TK_ADM | Gửi **đồng thời** 2 request import-data cùng OrderMarker mới "S3" vào OD1 | [API]: cả hai 200 (idempotent) hoặc 1 request 409; không 500.<br>[DB]: chỉ có 1 dòng `ProductMarker` "S3"; ratio không bị nhân đôi. | Boundary |

## 5. Operations — CRUD (`AC/operations`)

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| IT_B3_067 | TK_ACC | `POST AC/operations {ProductId:<PR1>, OperationCode:"CD03", OperationName:"May túi", StationSequence:3, SkillLevel:2, StandardTimeSec:45.50, TeamType:"Sewing", IsFinalStep:false, GroupName:null, ComponentIds:[<C2>]}` | [API]: 201; `OperationDto.TeamType` trả lại dạng Pascal hoặc HOA `[?]`, cần ghi lại.<br>[DB]: `Operation(CD03, TeamType='SEWING', Status='ACTIVE', IsFinalStep=0, OperationGroupId NULL)`; có 1 dòng `OperationComponent(CD03, C2, ProductId=PR1)`. | Normal |
| IT_B3_068 | PR1 đã có OP1–OP5 | Kiểm tra sau IT_B3_067: `GET AC/operations?productId=<PR1>&includeDiscontinued=false` | [API]: 200; có ≥ 3 công đoạn ACTIVE (OP1, OP2, OP3, CD03); không có OP4, OP5.<br>[DB]: chứng minh **nhiều** Operation trên một Product vẫn chạy được, dù EF cấu hình 1-1 (`HasOne…WithOne`). | Normal |
| IT_B3_069 | TK_ACC | `includeDiscontinued=true` | [API]: 200; có thêm OP4, OP5; `Status` của chúng phân biệt được với ACTIVE.<br>[DB]: không đổi. | Normal |
| IT_B3_070 | TK_ACC | `POST AC/operations` với `TeamType:"Cutting"`; không gửi `TeamType` | [API]: 201 với cả hai.<br>[DB]: lần lượt là `TeamType='CUTTING'` `[?]` và `'SEWING'` (giá trị mặc định); không lưu dạng PascalCase. | Normal |
| IT_B3_071 | TK_ACC | `TeamType:"Office"`; `"SEWINGXXXXX"` (11 ký tự) | [API]: 400; không 500 (cột `varchar(10)`).<br>[DB]: không có dòng mới. | Abnormal |
| IT_B3_072 | OP1 `CD01` thuộc PR1 | POST với `{ProductId:<PR1>, OperationCode:"CD01"}`; với `"cd01"` | [API]: 409 (`UQ_Operation`; ca chữ thường ghi lại theo collation `[?]`); không 500.<br>[DB]: không có dòng mới. | Abnormal |
| IT_B3_073 | OP9 `CD01` thuộc PR2 | Kiểm tra `CD01` đã tồn tại đồng thời ở PR1 và PR2 | [API]: GET mỗi mã hàng chỉ trả công đoạn của chính nó.<br>[DB]: (PR1, CD01) và (PR2, CD01) cùng tồn tại hợp lệ (UNIQUE tính theo mã hàng). | Normal |
| IT_B3_074 | PR1 đã có OP3 là công đoạn cuối ACTIVE | POST `{…, OperationCode:"CD100", IsFinalStep:true}` | [API]: **409/400**; **không 500** do `UX_Operation_FinalStep`.<br>[DB]: `COUNT(Operation WHERE ProductId=PR1 AND IsFinalStep=1 AND Status='ACTIVE') = 1`. | Abnormal |
| IT_B3_075 | OP3 là công đoạn cuối ACTIVE | `PUT AC/operations/<OP2>` với `IsFinalStep:true` | [API]: 409/400; không 500.<br>[DB]: OP2 vẫn `IsFinalStep=0`. | Abnormal |
| IT_B3_076 | OP3 ACTIVE là công đoạn cuối; OP4 là công đoạn cuối đã ngừng | `POST AC/operations/<OP4>/reactivate` | [API]: **409/400** (đã có công đoạn cuối ACTIVE khác); không 500.<br>[DB]: OP4 vẫn ở trạng thái ngừng. | Abnormal |
| IT_B3_077 | Như IT_B3_076 | Gọi tuần tự: discontinue OP3 rồi reactivate OP4 | [API]: ngừng công đoạn cuối duy nhất → 409; chuyển cờ cuối sang công đoạn khác rồi ngừng → 200.<br>[DB]: đúng 1 công đoạn cuối đang dùng. | Normal |
| IT_B3_078 | PR2 chưa có công đoạn cuối ACTIVE (giả định) | Gửi **đồng thời** 2 POST tạo công đoạn cuối (CD-F1, CD-F2) cho PR2 | [API]: 1 request 201, 1 request 409; **không 500** (race condition phải được bắt từ unique index).<br>[DB]: đúng 1 công đoạn cuối ACTIVE ở PR2. | Boundary |
| IT_B3_079 | C9 thuộc PR2 | POST công đoạn cho PR1 với `ComponentIds:[<C1>, <C9>]` | [API]: 400/404 (chi tiết thuộc mã hàng khác); không 500 do `FK_OC_Component` (FK ghép).<br>[DB]: **Rollback**: không có Operation mới, không có `OperationComponent` nào. | Abnormal |
| IT_B3_080 | TK_ACC | `ComponentIds:[999999]`; `ComponentIds:[<C1>, <C1>]`; `ComponentIds:[]` | [API]: 999999 → 400/404; trùng → 400 hoặc chỉ lưu 1 `[?]` (không 500 do PK ghép); `[]` → 201 không gắn chi tiết.<br>[DB]: không có dòng `OperationComponent` trùng. | Boundary |
| IT_B3_081 | TK_ACC | POST với `GroupName:"Nhóm Hoàn Thiện"` (nhóm chưa có) | [API]: 201; `GroupName` trả về đúng.<br>[DB]: có `OperationGroup(PR1, N'Nhóm Hoàn Thiện')` mới; `Operation.OperationGroupId` trỏ đúng nhóm đó; cả hai cùng `ProductId`. | Normal |
| IT_B3_082 | OG1 "Nhóm May" đã có ở PR1 | POST với `GroupName:"Nhóm May"`; với `"nhóm may"` | [API]: 201 với cả hai.<br>[DB]: **dùng lại** OG1, không tạo nhóm trùng (`UQ_OG_Name`); ca chữ thường ghi lại theo collation `[?]`; không 500. | Boundary |
| IT_B3_083 | OG9 "Nhóm B" thuộc PR2 | POST công đoạn cho **PR1** với `GroupName:"Nhóm B"` | [API]: 201.<br>[DB]: tạo nhóm "Nhóm B" **mới** thuộc PR1 (không trỏ sang OG9 của PR2); FK ghép `FK_Operation_Group` được thỏa. | Normal |
| IT_B3_084 | TK_ACC | OperationCode dài 30 / 31 ký tự; OperationName dài 200 / 201 ký tự có dấu; GroupName dài 200 / 201 ký tự | [API]: bằng ngưỡng → 201; vượt ngưỡng → 400.<br>[DB]: chỉ ca hợp lệ được lưu. | Boundary |
| IT_B3_085 | TK_ACC | `StationSequence`: `0`; `-1`; `32767`; `32768`. `SkillLevel`: `0`; `255`; `256`; `-1` | [API]: StationSequence 32768 và SkillLevel 256 / −1 → 400 (tràn `smallint`/`tinyint` khi bind), không 500; các giá trị nằm trong miền kiểu thì 201 hoặc 400 theo nghiệp vụ `[?]`.<br>[DB]: không có giá trị ngoài miền kiểu. | Boundary |
| IT_B3_086 | TK_ACC | `StandardTimeSec`: `9999999.99`; `10000000.00`; `45.555`; `0`; `-1`; `null` | [API]: 9999999.99 → 201; 10000000 → 400 (tràn `decimal(9,2)`); 45.555 → 400 hoặc làm tròn `[?]`; −1 → 400; null → 201 (cột cho phép NULL).<br>[DB]: giá trị lưu đúng; không 500. | Boundary |
| IT_B3_087 | TK_ACC | Thiếu `OperationCode`; thiếu `OperationName`; `ProductId:999999`; `ProductId:<PR3>` (đã ngừng) | [API]: thiếu mã/tên → 400; mã hàng không tồn tại → 400/404; mã hàng ngừng → 409.<br>[DB]: không đổi. | Abnormal |
| IT_B3_088 | S0 | Gửi **đồng thời** 2 POST cùng (PR1, `"CD200"`) | [API]: 1 request 201, 1 request 409; không 500.<br>[DB]: `COUNT = 1`; không có `OperationComponent`/`OperationGroup` thừa do request thua tạo ra. | Boundary |
| IT_B3_089 | OP2 thuộc PR1 | `PUT AC/operations/<OP2> {ProductId:<PR1>, OperationCode:"CD02", OperationName:"May cổ", StationSequence:2, …, ComponentIds:[<C1>, <C3>]}` | [API]: 200 — công đoạn chỉ gắn chi tiết vải (PANEL).<br>[DB]: thay danh sách chi tiết, có AuditLog. | Normal |
| IT_B3_090 | OP2 thuộc PR1 | `PUT AC/operations/<OP2>` với `ProductId:<PR2>` (thử chuyển công đoạn sang mã hàng khác) | [API]: 400/409; không 500 (OP2 đang có `OperationComponent`/`PieceRate`/nhóm theo FK ghép của PR1).<br>[DB]: OP2 vẫn thuộc PR1. | Abnormal |
| IT_B3_091 | OP1, OP2 thuộc PR1 | PUT OP2 với `OperationCode:"CD01"` | [API]: 409.<br>[DB]: OP2 không đổi. | Abnormal |
| IT_B3_092 | TK_ACC | `PUT AC/operations/999999 {…}`; `PUT AC/operations/abc {…}`; PUT OP9 (của PR2) với body ghi `ProductId:<PR1>` | [API]: không tồn tại → 404; công đoạn của mã hàng khác → 409.<br>[DB]: không đổi. | Abnormal |
| IT_B3_093 | OP2 ACTIVE, có đơn giá | `POST AC/operations/<OP2>/discontinue` | [API]: 200.<br>[DB]: `Status` chuyển sang ngừng dùng (HOA) `[?]`; `PieceRate` của OP2 không bị xóa; OG chứa OP2 vẫn tính `OperationCount` gồm cả OP2. | Normal |
| IT_B3_094 | OP5 đã ngừng; OP1 đang ACTIVE | discontinue OP5; reactivate OP1; reactivate 999999 | [API]: ngừng / mở lại trùng trạng thái → 200 (idempotent); không tồn tại → 404.<br>[DB]: không đổi. | Abnormal |

## 6. Operations — nhập Excel (D2–D5): toàn vẹn transaction

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| IT_B3_095 | TK_ACC | `POST AC/operations/import/preview?productId=<PR1>&sheetName=May` với file `ops_ok.xlsx` | [API]: 200; `SheetNames=["May","Cắt"]`; `NewCount` / `UpdateCount` / `UnchangedCount` khớp file; `ProductHasFinalStep=true`; mỗi dòng có `Action` ∈ {New, Update, Unchanged}, `RateAction` mặc định `"None"`.<br>[DB]: **không đổi** (`Operation`, `OperationGroup`, `OperationComponent`, `PieceRate`).<br>Delta 07/12/2026: [API]: có `skillFactors`, `totalConvertedTime`, `rateSum`, `outsideFile`, `rateProblem`, `rows[].convertedTime`; không còn `hasRateColumn`. | Normal |
| IT_B3_096 | TK_ACC | preview với `sheetName="KhongCo"`; không truyền `sheetName` | [API]: sheet không có → 400/404; không truyền → lấy sheet đầu tiên `[?]`.<br>[DB]: không đổi. | Abnormal |
| IT_B3_097 | TK_ACC | preview không gửi `file`; gửi `corrupt.xlsx`; gửi `not_excel.pdf`; gửi `big_6mb.xlsx` | [API]: 400 / 400 / 400 / 400 hoặc 413 (giới hạn 5 MB theo comment, hoặc giới hạn mặc định của Kestrel); **không 500 / NullReference**.<br>[DB]: không đổi. | Abnormal |
| IT_B3_098 | TK_ACC | preview không truyền `productId`; `productId=0`; `productId=999999` | [API]: thiếu productId, productId=0 hoặc không tồn tại → 404.<br>[DB]: không đổi. | Abnormal |
| IT_B3_102 | TK_ACC | `effectiveDate=0001-01-01`; `effectiveDate=9999-12-31`; `effectiveDate=2027-02-30` | [API]: 0001 → **400** (không được lưu ngày mặc định); 9999 → 400 `[?]`; ngày không tồn tại → 400 (bind lỗi); không 500.<br>[DB]: không có `PieceRate` nào với `EffectiveDate='0001-01-01'`. | Boundary |
| IT_B3_103 | TK_ACC | import-data với file `ops_err.xlsx` (dòng 1–2 hợp lệ, dòng 3 có `ParseError`) | [API]: 400; báo lỗi theo `RowNumber`.<br>[DB]: **Rollback toàn bộ**: dòng 1–2 **không** được ghi vào `Operation`/`PieceRate`/`OperationGroup`/`OperationComponent`. | Abnormal |
| IT_B3_104 | PR1 đã có OP3 là công đoạn cuối | import-data có một dòng `IsFinal=true` (công đoạn cuối mới) và không truyền `finalStt` | [API]: 400/409 (xung đột công đoạn cuối, có `Blocked` hoặc `Warning`), hoặc 200 với `finalStt` thay thế theo quy tắc `[?]`; **không 500** do `UX_Operation_FinalStep`.<br>[DB]: vẫn đúng 1 công đoạn cuối ACTIVE ở PR1. | Abnormal |
| IT_B3_105 | TK_ACC | import với file `ops_2final.xlsx` (2 dòng `IsFinal`); và `finalStt=999` (STT không có trong file) | [API]: 400 với cả hai; `FinalSttInFile` báo nhiều giá trị.<br>[DB]: Rollback, không đổi. | Abnormal |
| IT_B3_106 | TK_ACC | import-data có `finalStt=12` hợp lệ (STT 12 có trong file) và PR1 đã có OP3 là công đoạn cuối | [API]: 409 (OPERATION_FINAL_STEP_EXISTS) — mã hàng đã có công đoạn cuối thì finalStt không tự chuyển cờ.<br>[DB]: không đổi. | Normal |
| IT_B3_107 | File thiếu OP2 (OP2 có đơn giá) và thiếu công đoạn CD03 (chưa dùng) | import-data `replace=true` | [API]: 200 khi mọi công đoạn đủ bậc/TGCT và có totalPrice (đang Failed, xem DF_IT_024).<br>[DB]: công đoạn chưa dùng bị xóa, đang dùng chỉ ngừng. | Normal |
| IT_B3_108 | Như IT_B3_107 | Cùng body nhưng `replace=false` | [API]: thiếu totalPrice → 400; có totalPrice và effectiveDate → 200, removed=0.<br>[DB]: không xóa công đoạn, đơn giá chia từ totalPrice. | Normal |
| IT_B3_111 | TK_ACC | Rows có `ComponentNames:["Thân sau"]` (chi tiết của PR2) | [API]: 400 (dòng có `Action="Error"`).<br>[DB]: Rollback; không có `OperationComponent` trỏ chéo mã hàng. | Abnormal |
| IT_B3_113 | TK_ACC | Rows có `Stt` trùng nhau (2 dòng cùng STT 10); `Name` rỗng; `SkillLevel:300` | [API]: 400 (dòng `Error`); không 500.<br>[DB]: Rollback. | Abnormal |
| IT_B3_114 | TK_ACC | Gửi **đồng thời** 2 request import-data cùng body vào PR1 | [API]: cả hai 200 (request sau thành `Unchanged`) hoặc 1 request 409; không 500 (`UQ_Operation`, `UQ_OG_Name`, `UQ_PieceRate`).<br>[DB]: không có Operation, OperationGroup hay PieceRate trùng.<br>Delta 07/12/2026: đơn giá sinh từ `totalPrice=3000`; seed bậc + TGCT cho công đoạn sẵn có, gỡ đơn giá chờ duyệt. | Boundary |
| IT_B3_115 | Fault-injection: INSERT `PieceRate` lỗi khi import | import-data hợp lệ như IT_B3_099 | [API]: lỗi có kiểm soát.<br>[DB]: **Rollback**: không có `Operation`, `OperationGroup` hay `OperationComponent` mới (không lưu nửa vời).<br>Delta 07/12/2026: đơn giá sinh từ `totalPrice=3000`; seed bậc + TGCT cho công đoạn sẵn có, gỡ đơn giá chờ duyệt. | Abnormal |

## 7. OperationGroups (`AC/operationgroups`)

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| IT_B3_116 | TK_ACC / TK_ADM | `GET AC/operationgroups?productId=<PR1>`; `GET A/operationgroups?productId=<PR1>` | [API]: 200; OG1 có `OperationCount=2` (**tính cả OP5 đã ngừng**); OG2 có `OperationCount=0`; không có OG9 của PR2.<br>[DB]: `OperationCount` khớp `COUNT(Operation WHERE OperationGroupId=…)` (không lọc theo Status). | Normal |
| IT_B3_117 | TK_ACC | `GET AC/operationgroups` không truyền `productId`; `?productId=999999` | [API]: 400 hoặc danh sách rỗng `[?]` / 200 rỗng hoặc 404; không 500.<br>[DB]: không đổi. | Abnormal |
| IT_B3_118 | TK_ACC | `POST AC/operationgroups {ProductId:<PR1>, GroupName:"Nhóm Đóng Gói"}` | [API]: 201.<br>[DB]: có `OperationGroup(PR1, N'Nhóm Đóng Gói')`. | Normal |
| IT_B3_119 | OG1 có ở PR1 | POST `{PR1, "Nhóm May"}`; POST `{PR2, "Nhóm May"}` | [API]: PR1 → 409; PR2 → 201 (UNIQUE tính theo mã hàng).<br>[DB]: PR1 vẫn chỉ có 1 nhóm "Nhóm May". | Abnormal |
| IT_B3_120 | TK_ACC | GroupName dài 200 / 201 ký tự; `""`; chỉ khoảng trắng; `ProductId:999999` | [API]: 200 ký tự → 201; còn lại → 400 / 400 / 400 / 404; không 500.<br>[DB]: chỉ ca hợp lệ được lưu. | Boundary |
| IT_B3_121 | S0 | Gửi **đồng thời** 2 POST `{PR1, "Nhóm X"}` | [API]: 1 request 201, 1 request 409; không 500.<br>[DB]: `COUNT = 1`. | Boundary |
| IT_B3_122 | OG2 thuộc PR1 | `PUT AC/operationgroups/<OG2> {GroupName:"Nhóm Phụ"}`; PUT OG2 với `"Nhóm May"` | [API]: lần đầu 200; lần sau 409.<br>[DB]: OG2 mang tên "Nhóm Phụ". | Normal |
| IT_B3_123 | OG9 thuộc PR2 | PUT OG9 với `{GroupName:"Nhóm May"}` (trùng tên với nhóm của PR1) | [API]: 200 (UNIQUE tính theo mã hàng).<br>[DB]: OG9 đổi tên; OG1 không đổi. | Boundary |
| IT_B3_124 | OG2 không có công đoạn | `DELETE AC/operationgroups/<OG2>` | [API]: 200/204.<br>[DB]: OG2 bị xóa cứng (Entity không có cột Status). | Normal |
| IT_B3_125 | OG1 chứa OP1 (ACTIVE) và OP5 (đã ngừng) | DELETE OG1 | [API]: 409 (bị chặn vì còn công đoạn), hoặc 200 kèm set `Operation.OperationGroupId=NULL` `[?]`; **không 500** do `FK_Operation_Group` (FK không khai báo OnDelete).<br>[DB]: nếu 409 thì OG1 còn nguyên; nếu 200 thì OP1 và OP5 có `OperationGroupId IS NULL` (không còn trỏ vào id đã xóa). | Abnormal |
| IT_B3_126 | TK_ACC | DELETE 999999; DELETE `abc` | [API]: 404.<br>[DB]: không đổi. | Abnormal |
| IT_B3_127 | OP2 chưa có nhóm | `PUT AC/operationgroups/operations {ProductId:<PR1>, OperationIds:[<OP2>, <OP3>], OperationGroupId:<OG2>}` | [API]: 200.<br>[DB]: OP2 và OP3 có `OperationGroupId=OG2`. | Normal |
| IT_B3_128 | OP1 thuộc OG1 | `PUT …/operations {ProductId:<PR1>, OperationIds:[<OP1>], OperationGroupId:null}` | [API]: 200.<br>[DB]: OP1 có `OperationGroupId IS NULL`; số `OperationCount` của OG1 giảm đi 1. | Normal |
| IT_B3_129 | OG9 thuộc PR2 | `PUT …/operations {ProductId:<PR1>, OperationIds:[<OP1>], OperationGroupId:<OG9>}` | [API]: 400/404 (nhóm thuộc mã hàng khác); **không 500** do FK ghép `FK_Operation_Group`.<br>[DB]: OP1 vẫn thuộc OG1. | Abnormal |
| IT_B3_130 | OP9 thuộc PR2 | `PUT …/operations {ProductId:<PR1>, OperationIds:[<OP1>, <OP9>], OperationGroupId:<OG2>}` | [API]: 409.<br>[DB]: rollback toàn bộ. | Abnormal |
| IT_B3_131 | TK_ACC | `OperationIds:[]`; `OperationIds:[999999]`; `OperationIds:[<OP1>, <OP1>]` | [API]: rỗng → 200/400; id không tồn tại → 400/404; id trùng → 400.<br>[DB]: không đổi. | Boundary |

## 8. PieceRates — vòng đời đơn giá, `UQ_PieceRate`, trigger `trg_PieceRate_Approved`

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| IT_B3_164 | S0 có đủ các trạng thái | `GET A/piecerates`; `GET A/piecerates?Status=Draft` | [API]: 200; **không** có PR_D1 hay bản DRAFT nào (`includeDraft:false` cố định ở phía Admin), kể cả khi lọc `Status=Draft`.<br>[DB]: không đổi. | Abnormal |
| IT_B3_165 | S0 | `GET AC/piecerates`; `?Status=PendingApproval`; `?Status=PENDING_APPROVAL`; `?Status=Xyz` | [API]: Accountant thấy cả bản DRAFT `[?]`; `PendingApproval` → PR_P1, PR_P9; dạng HOA → 400 hoặc map được `[?]`; `Xyz` → 400 hoặc rỗng; không 500.<br>[DB]: không đổi. | Normal |
| IT_B3_166 | TK_ACC | `GET AC/piecerates?ProductId=<PR1>&OperationId=<OP9>` (OP9 không thuộc PR1) | [API]: 200 với danh sách rỗng; không lộ đơn giá của PR2.<br>[DB]: không đổi. | Abnormal |
| IT_B3_167 | PR_P1 đã duyệt (sau IT_B3_150); PR_R1 bị từ chối | `GET AC/operations?productId=<PR1>` | [API]: OP2 có `CurrentRate` / `NextRate` / `UpcomingRate` lấy từ đơn giá đã duyệt; `OperationRateDto.RejectReason` của PR_R1 = "Sai giá" (lấy từ `DecisionNote`).<br>[DB]: khớp `PieceRate.DecisionNote` theo Status.<br>Delta 07/12/2026: trạng thái APPROVED được seed thẳng vào DB (route duyệt đã xóa). | Normal |

## 9. Kiểm tra chéo: trạng thái và nhật ký

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| IT_B3_168 | Đã chạy các ca ở mục 3–8 | `SELECT DISTINCT` các cột `Status` (Product, ProductComponent, ProductComponentMaterial, ProductMarker, Operation, PieceRate), `TeamType`, `ComponentType` | [API]: —<br>[DB]: mọi giá trị đều VIẾT HOA (`ACTIVE`, `DISCONTINUED` `[?]`, `DRAFT`, `PENDING_APPROVAL` `[?]`, `APPROVED` `[?]`, `REJECTED` `[?]`, `SEWING`, `CUTTING`, `PANEL`, `TRIM`); không có PascalCase.<br>Delta 07/12/2026: bỏ bước tạo / duyệt đơn giá qua API; dùng đơn giá seed sẵn. | Normal |
| IT_B3_169 | Ghi `MAX(AuditLogs.Id)` trước khi chạy | Chạy các ca thất bại IT_B3_029, IT_B3_058, IT_B3_074, IT_B3_103, IT_B3_141 | [API]: 4xx đúng như từng ca.<br>[DB]: `MAX(AuditLogs.Id)` không đổi; không có dữ liệu nửa vời ở bất kỳ bảng nào.<br>Delta 07/12/2026: bỏ bước sửa đơn giá qua API. | Abnormal |
| IT_B3_171 | Trigger `trg_ProductMarker_Check`, `trg_ProductMarkerRatio_Check`, `trg_PieceRate_Approved` đều đang bật | Chạy lại IT_B3_054, IT_B3_057, IT_B3_141, IT_B3_161 trong 10 vòng liên tiếp | [API]: không vòng nào trả 500; body không chứa tên trigger hay `SqlException`.<br>[DB]: không có `WidthM > 3.50`; không có ratio mồ côi; không có đơn giá đã duyệt nào bị sửa.<br>Delta 07/12/2026: bỏ bước sửa / duyệt / từ chối đơn giá qua API. | Boundary |

## 11. Delta 07/12/2026

Seed import (gọi tắt **SEED-OP**): mã hàng P1 `ACTIVE`; hệ số bậc 2 = 1.0, bậc 3 = 1.2; body `OperationExcelSheetDto` 3 dòng: STT1 bậc 2, TGCT 30s · STT2 bậc 3, TGCT 50s · STT3 bậc 2, TGCT 20s → TGQĐ 30 / 60 / 20, tổng 110.

| Test Case ID | Pre-conditions | Input parameters | Expected Results | Type |
|---|---|---|---|---|
| IT_B3_172 | Token Accountant | `POST /api/v1/accountant/piece-rates` với body `SavePieceRateDto` cũ | [API]: 404/405 (không còn route).<br>[DB]: `PieceRate` không đổi. | Abnormal |
| IT_B3_173 | Token Accountant; có `PieceRate` id=PR1 | `PUT /api/v1/accountant/piece-rates/{PR1}` | [API]: 404/405.<br>[DB]: PR1 không đổi. | Abnormal |
| IT_B3_174 | Token Accountant; PR1 `DRAFT` | `POST .../accountant/piece-rates/submit-many` và `POST .../accountant/piece-rates/{PR1}/submit` | [API]: 404/405 cho cả hai.<br>[DB]: PR1 `Status='DRAFT'`, `SubmittedAt IS NULL`. | Abnormal |
| IT_B3_175 | Token Admin; PR1 chờ duyệt | `POST .../admin/piece-rates/{PR1}/approve`, `.../approve-many`, `.../{PR1}/reject` | [API]: 404/405 cho cả ba.<br>[DB]: PR1 `Status`, `ApprovedAt`, `DecisionNote` không đổi. | Abnormal |
| IT_B3_176 | SEED-OP; token Accountant | `POST /api/v1/accountant/operations/import/preview-data?productId=P1&effectiveDate=2027-01-01&totalPrice=11000`, body 3 dòng | [API]: 200; `rows[].convertedTime`=[30, 60, 20]; `rows[].rate`=[3000, 6000, 2000]; `totalConvertedTime=110`; `rateSum=11000`; `skillFactors` liệt kê hệ số; `rateProblem=null`.<br>[DB]: `Operation`, `PieceRate` không đổi. | Normal |
| IT_B3_177 | SEED-OP | Như IT_B3_176 nhưng không có `totalPrice` | [API]: 200; `convertedTime` vẫn tính; mọi `rate=null`; `rateSum=null`.<br>[DB]: Không đổi. | Normal |
| IT_B3_178 | P1; 3 dòng cùng bậc 2, TGCT 30s | `preview-data?...&totalPrice=100` | [API]: Mỗi `rate=33.33`; `rateSum=99.99` (tổng sau làm tròn từng dòng, không ép bằng 100 `[?]`).<br>[DB]: Không đổi. | Boundary |
| IT_B3_179 | SEED-OP nhưng dòng STT2 thiếu `standardTimeSec` (hoặc có `parseError`) | `preview-data?...&totalPrice=11000` | [API]: 200; `errorCount ≥ 1`; mọi `rate=null` (còn dòng lỗi); `rateProblem` khác null.<br>[DB]: Không đổi. | Abnormal |
| IT_B3_180 | SEED-OP; P1 đang có công đoạn `ACTIVE` OP-X (bậc 2, 40s) không có trong file | `preview-data?...&totalPrice=15000&replace=false` | [API]: `outsideFile` chứa OP-X; `totalConvertedTime=150` (gồm OP-X `[?]`); giá được chia cả cho OP-X.<br>[DB]: Không đổi. | Normal |
| IT_B3_181 | SEED-OP | `POST .../operations/import-data?productId=P1&effectiveDate=2027-01-01&totalPrice=11000&submitRates=false` | [API]: 200; `created=3`, `rateCreated=3`.<br>[DB]: INSERT 3 `Operation`; INSERT 3 `PieceRate` với `Status='DRAFT'`, `EffectiveDate=2027-01-01`, `Rate` = 3000 / 6000 / 2000, `SubmittedAt IS NULL`. | Normal |
| IT_B3_182 | SEED-OP | Như IT_B3_181 nhưng `submitRates=true` | [API]: 200.<br>[DB]: 3 `PieceRate` ở trạng thái chờ duyệt (giá trị DB `[?]`, vd `PENDING_APPROVAL`), `SubmittedAt IS NOT NULL`. | Normal |
| IT_B3_183 | Như IT_B3_180 | `import-data?...&totalPrice=15000&replace=false` | [API]: 200; `rateCreated=4`.<br>[DB]: OP-X cũng có `PieceRate` mới, `EffectiveDate=2027-01-01`. | Normal |
| IT_B3_184 | SEED-OP | `preview-data` và `import-data` với `totalPrice=0` | [API]: 400 hoặc `rateProblem` khác null `[?]`; không 500.<br>[DB]: Không INSERT `PieceRate`. | Boundary |
| IT_B3_185 | SEED-OP | `import-data` với `totalPrice=-1000` | [API]: 400 / `rateProblem` `[?]`; không 500.<br>[DB]: Không INSERT `PieceRate`. | Abnormal |
| IT_B3_186 | SEED-OP | `import-data?...&totalPrice=11000` nhưng không có `effectiveDate` | [API]: 400 hoặc `rateProblem` `[?]`.<br>[DB]: Không INSERT `PieceRate`; việc ghi `Operation` theo đặc tả `[?]`. | Abnormal |
| IT_B3_187 | SEED-OP đã import một lần (IT_B3_181) | Gọi lại `import-data` cùng `effectiveDate=2027-01-01`, `totalPrice=22000` | [API]: 200; `rateUpdated=3` (hoặc `rateProblem` theo đặc tả `[?]`); không 500 do `UQ_PieceRate`.<br>[DB]: Không có 2 dòng trùng (`OperationId`, `EffectiveDate`); `Rate` = 6000 / 12000 / 4000 nếu cập nhật. | Boundary |
| IT_B3_188 | SEED-OP nhưng STT3 `skillLevel=null` | `preview-data?...&totalPrice=11000` | [API]: Dòng STT3 `convertedTime=null` hoặc `rateProblem` khác null `[?]`; không 500.<br>[DB]: Không đổi. | Boundary |
| IT_B3_189 | SEED-OP dưới dạng file .xlsx | `POST .../operations/import?productId=P1&effectiveDate=2027-01-01&totalPrice=11000&submitRates=false` (multipart) | [API]: 200, kết quả như IT_B3_181.<br>[DB]: Như IT_B3_181. | Normal |
| IT_B3_190 | SEED-OP; dòng STT2 lỗi | `import-data?...&totalPrice=11000` | [API]: 400 / không nhập được.<br>[DB]: Rollback toàn bộ: không INSERT `Operation`, `OperationGroup`, `PieceRate`. | Abnormal |
| IT_B3_191 | Token Admin | `GET /api/v1/admin/skill-factors` | [API]: 200; `factors[]` gồm `skillLevel`, `factor`.<br>[DB]: Không đổi. | Normal |
| IT_B3_192 | Token Admin | `PUT /api/v1/admin/skill-factors` `{"factors":[{"skillLevel":3,"factor":1.5}]}` | [API]: 200 khi gửi đủ các bậc liên tiếp từ 1.<br>[DB]: hệ số bậc 3 = 1.5. | Normal |
| IT_B3_193 | Đã chạy IT_B3_192 (bậc 3 = 1.5); SEED-OP | `preview-data?...&totalPrice=11000` | [API]: STT2 `convertedTime=75`; `totalConvertedTime=125`; `rate` = 2640 / 6600 / 1760.<br>[DB]: Không đổi. | Normal |
| IT_B3_194 | Token Admin | `PUT .../skill-factors` với `factor=0` (lặp lại với `-1`) | [API]: 400 `[?]`; không 500.<br>[DB]: `SystemSetting` không đổi. | Abnormal |
| IT_B3_195 | Token Admin | `PUT .../skill-factors` `{"factors":[]}` | [API]: Theo đặc tả `[?]` (400, hoặc 200 giữ nguyên/xóa hết).<br>[DB]: Khớp kỳ vọng đã khóa. | Boundary |
| IT_B3_196 | Token Accountant | `GET` và `PUT /api/v1/admin/skill-factors` | [API]: 403.<br>[DB]: Không đổi. | Abnormal |
| IT_B3_197 | Không có token | `GET /api/v1/admin/skill-factors` | [API]: 401.<br>[DB]: Không đổi. | Abnormal |
