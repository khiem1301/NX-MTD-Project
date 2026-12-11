# ST_CONTRACT — Module 3: Danh mục Khách hàng, Mã hàng & Công đoạn

> Nguồn: `fe/src/features/orders/{pages/CustomersPage,pages/ProductsPage,components/CustomerFormModal,ProductFormModal,Spec*}`, `features/production/{pages/OperationsPage,components/Operation*,ProductRate*,PieceRate*,constants/operationText}`, `constants/apiEndpoints.ts`. Không đọc Backend.

## 1. Routes & Phân quyền

| Route URL | Màn hình | Role hợp lệ | Luồng điều hướng trước/sau |
| :--- | :--- | :--- | :--- |
| `/admin/customers` | CustomersPage | Admin | Menu → danh sách → Thêm/Sửa (modal) / Ngừng hợp tác / Hợp tác lại |
| `/admin/products` | ProductsPage (scope admin) | Admin | Danh sách mã hàng → Thêm/Sửa (modal) / Định mức (SpecEditor) / Ngừng / Dùng lại |
| `/accounting/products` | ProductsPage (scope accountant) | Accountant | Như trên, quyền hạn chế theo scope |
| `/operations` | OperationsPage ("Công đoạn và đơn giá") | Accountant (quản lý công đoạn, đặt giá, gửi duyệt), Admin (xem, duyệt/từ chối) | Màn đầu: bảng giá của mọi mã hàng (Admin không thấy bản Nháp; không hiện bản Bị từ chối) → nút mắt hoặc chọn mã hàng → công đoạn + khung "Đơn giá mã hàng" (5 bảng gần nhất) → "Quay lại danh sách mã hàng" |

- Role sai → redirect `/`. `/admin/piece-rates` đã bỏ (gộp vào `/operations`); URL không tồn tại cũng redirect `/`.

## 2. Form, Bảng & Selector

| Field/Nút | Loại & Rule FE | Playwright Locator ưu tiên |
| :--- | :--- | :--- |
| Tìm kiếm (KH/Mã hàng) | placeholder "Tìm theo mã, tên..." | `GetByPlaceholder("Tìm theo mã, tên...")` |
| Lọc trạng thái | Select ("Tất cả"/Đang hợp tác/Ngừng hợp tác) | `GetByRole(Combobox)` trong toolbar |
| Bảng KH | Tên khách hàng, Số điện thoại, Email, Địa chỉ, Trạng thái, Thao tác | `GetByRole(Row, new{Name=<tên KH>})` |
| Tên khách hàng | required, max 200 (`PARTNER_LIMITS.name`) | `GetByLabel("Tên khách hàng")` |
| Số điện thoại (KH) | `partnerRules.phone`, maxLength 12 | `GetByLabel("Số điện thoại")` |
| Email (KH) | `partnerRules.email`, max 100, regex email | `GetByLabel("Email")` |
| Địa chỉ (KH) | required, max 500 | `GetByLabel("Địa chỉ")` |
| Ngừng hợp tác / Hợp tác lại | IconAction; ngừng mở modal Lý do (không bắt buộc, max `REASON_MAX_LENGTH`) | `row.GetByRole(Button, "Ngừng hợp tác")`, `"Hợp tác lại"`, `GetByLabel("Lý do")` |
| Bảng Mã hàng | Mã hàng, Ảnh, Trạng thái, Đã dùng, Thao tác | `GetByRole(Row, new{Name=<mã hàng>})` |
| Mã hàng (form) | required; zod: trim, 1–30 ký tự, chỉ chữ không dấu/số và `. _ -`; tự viết hoa; kiểm tồn tại (`productCodeExists`); khóa khi mã đã dùng (tooltip `codeLockedHint`) | `GetByLabel("Mã hàng")` |
| Mô tả (form) | zod `productDescriptionSchema` | `GetByLabel("Mô tả")` (xác nhận `MESSAGES.orders.description`) |
| Ảnh mã hàng | upload `image/png,jpeg,webp`, tối đa `MAX_EXTRA_IMAGES` ảnh phụ | `Locator("input[type=file]")` |
| Ngừng / Dùng lại / Định mức | IconAction (Ngừng có Popconfirm) | `row.GetByRole(Button, "Ngừng")`, `"Dùng lại"`, nút Định mức theo `MESSAGES.orders.spec.button` |
| Chọn mã hàng (Công đoạn) | Select "Chọn mã hàng" | `GetByRole(Main).GetByRole(Combobox).First` |
| Thêm công đoạn / Nhóm công đoạn / Nhập từ Excel | Chỉ hiện cho Accountant khi đã chọn mã hàng; Admin: **ẩn** (không phải disabled), bảng không có checkbox | `GetByRole(Button, "Thêm công đoạn")`, `"Nhập từ Excel"`, `"Nhóm công đoạn"` |
| Mã công đoạn | required+whitespace, max 30, pattern `^[A-Za-z0-9._-]+$` ("Mã chỉ gồm chữ không dấu, số và các ký tự . _ -") | `GetByLabel("Mã công đoạn")` |
| Tên công đoạn | required+whitespace, max 200 | `GetByLabel("Tên công đoạn")` |
| Thứ tự | required, số 1–32767 | `GetByLabel("Thứ tự")` |
| Bậc (1-9) | required khi thêm, số 1–9; khi sửa chỉ đổi được bằng Excel | `GetByLabel("Bậc (1-9)")` |
| TG chuẩn (giây) | required khi thêm; khi sửa chỉ đổi được bằng Excel | `GetByLabel("TG chuẩn (giây)")` |
| Là công đoạn cuối | Checkbox (công đoạn cuối cũ chuyển sang) | `GetByLabel("Là công đoạn cuối (tính hàng hoàn thiện)")` |
| Nhóm công đoạn | Select/gõ tên mới, max 200 | `GetByLabel("Nhóm công đoạn")` |
| Chi tiết vải công đoạn làm trên | chọn chi tiết Panel theo định mức | `GetByLabel("Chi tiết vải công đoạn làm trên")` |
| Đặt giá mã hàng (Accountant) | Form công đoạn **không còn** ô đơn giá. Modal "Đặt giá mã hàng {mã}": "Giá tổng của toàn bộ công đoạn (đ)" required, ≤ 100.000.000; chia cho mọi công đoạn đang dùng theo TGQĐ; checkbox "Gửi Admin duyệt luôn (bỏ chọn thì lưu Nháp)" (mặc định bật) | `GetByRole(Button, "Đặt giá mã hàng")`, `GetByLabel("Giá tổng của toàn bộ công đoạn (đ)")`, `GetByRole(Button, "Lưu")` |
| Đơn giá hiệu lực từ | required, mặc định hôm nay | `GetByLabel("Đơn giá hiệu lực từ")` |
| Nhóm: thêm nhóm | input "Tên nhóm mới, vd May tay", max 200, nút "Thêm nhóm" | `GetByPlaceholder("Tên nhóm mới, vd May tay")`, `GetByRole(Button, "Thêm nhóm")` |
| Nhập công đoạn từ Excel | Upload `.xlsx`, bảng xem trước sửa được, nút Thêm dòng | `Locator("input[type=file]")`, `GetByRole(Button, "Thêm dòng")` |
| Bảng giá theo mã hàng | Cột: Mã hàng, Hiệu lực từ, Số công đoạn, Tổng đơn giá, Trạng thái, Ghi chú / lý do từ chối, Thao tác | `GetByRole(Row)` lọc theo mã hàng |
| Gửi duyệt (Accountant, dòng Nháp) | Popconfirm "Gửi bảng giá này cho Admin duyệt?" | `row.GetByRole(Button, "Gửi duyệt")` |
| Duyệt / Từ chối (Admin, dòng Chờ duyệt) | Cả bảng giá của mã hàng. Modal "Duyệt giá cả mã hàng" (Ghi chú không bắt buộc) / "Từ chối giá cả mã hàng" (Lý do bắt buộc). **Không còn** duyệt nhiều dòng | `row.GetByRole(Button, "Duyệt")`, `"Từ chối"`, nút `"Xác nhận"` |
| Xem đơn giá | Dòng bảng giá: đơn giá từng công đoạn; dòng công đoạn nút "Xem": "Lịch sử đơn giá" | `GetByRole(Button, "Xem đơn giá từng công đoạn")` |
| Trạng thái đơn giá | Nháp / Chờ duyệt / Đã duyệt / Bị từ chối | `GetByText("Chờ duyệt")` |

## 3. API Mapping

| Hành động UI | Method + Endpoint | Payload | Phản hồi UI kỳ vọng |
| :--- | :--- | :--- | :--- |
| Danh sách / thêm / sửa KH | `GET/POST /api/v1/admin/customers`; `PUT .../customers/{id}` | `{customerName, phone?, email?, address}` | Toast "Đã lưu."; reload bảng |
| Ngừng / Hợp tác lại KH | `POST .../customers/{id}/discontinue` `{reason?}`; `.../reactivate` | — | Trạng thái đổi |
| Danh sách / thêm / sửa mã hàng | `GET/POST /api/v1/{admin\|accountant}/products`; `PUT /api/v1/admin/products/{id}` | `{productCode (UPPER), description, ảnh}` | Toast "Đã lưu."; mã trùng → thông báo `productCodeExists` |
| Ảnh mẫu | `.../products/sample-image` | multipart | Hiện ảnh |
| Ngừng / Dùng lại mã hàng | `POST /api/v1/admin/products/{id}/discontinue`, `.../reactivate` | — | Trạng thái đổi |
| Định mức (xem/sửa) | `GET/PUT /api/v1/{scope}/products/{id}/spec` | spec (màu/size, chi tiết, NVL, bìa) | Toast lưu; lỗi hiển thị theo `specValidation` |
| Nhập Excel mã hàng/định mức | `POST /api/v1/admin/products/excel/parse`, `.../excel/check`, `.../products/{id}/import/preview`, `.../import`, `.../import/preview-data`, `.../import-data` | multipart / dữ liệu đã sửa | Bảng xem trước + tóm tắt; nhập xong reload |
| Danh sách công đoạn | `GET /api/v1/{accountant\|admin}/operations` | `productId, group, search` | Bảng công đoạn |
| Thêm / sửa công đoạn | `POST /api/v1/accountant/operations`; `PUT .../operations/{id}` | thông tin công đoạn, không kèm đơn giá | Toast "Đã lưu." |
| Ngừng / Dùng lại công đoạn | `POST .../operations/{id}/discontinue`, `.../reactivate` | — | Trạng thái đổi |
| Nhóm công đoạn | `GET/POST /api/v1/{role}/operation-groups`; `PUT/DELETE .../operation-groups/{id}`; `.../operation-groups/operations` | `{groupName}` | Cập nhật bảng nhóm |
| Nhập công đoạn Excel | `POST .../operations/import/preview`, `.../operations/import`, `.../import/preview-data`, `.../import-data` | multipart | Bảng xem trước, nhập xong reload |
| Lịch sử đơn giá công đoạn | `GET /api/v1/{role}/piece-rates?operationId` | — | Bảng lịch sử |
| Bảng giá mã hàng | `GET /api/v1/{role}/product-rates` (+ `/items`); `GET /api/v1/accountant/product-rates/budget-check`; `PUT /api/v1/accountant/product-rates` | `{productId, totalPrice, effectiveDate, submit}` | Toast "Đã lưu." |
| Gửi duyệt | `POST /api/v1/accountant/product-rates/submit` | `{productId, effectiveDate}` | Toast "Đã gửi duyệt bảng giá." |
| Duyệt / Từ chối (Admin) | `POST /api/v1/admin/product-rates/approve`, `.../reject` | `{productId, effectiveDate, note?}` / `{…, reason}` | Toast "Đã duyệt giá mã hàng." / "Đã từ chối giá mã hàng." |

## 4. Điểm nghi vấn lệch pha

- Khách hàng: Số điện thoại/Email không bắt buộc ở FE nhưng Địa chỉ bắt buộc; FE không kiểm trùng tên khách hàng (chỉ biết khi API lỗi).
- Mã hàng: FE tự viết hoa và kiểm tồn tại trước khi lưu (`productCodeExists`) — nếu API kiểm tra thất bại, FE chưa thấy fallback rõ ràng.
- Mô tả mã hàng chỉ kiểm qua schema zod riêng, chưa rõ giới hạn hiển thị cho người dùng.
- Công đoạn: `standardTimeSec` min 0.01 ở FE nhưng trường không bắt buộc → ô trống bằng "không giới hạn" nên có thể lưu NULL.
- "Công đoạn cuối" chuyển từ công đoạn khác sang (`isFinalMoves`): FE chỉ thông báo, không xác nhận trước khi chuyển.
- Nhập Excel mã hàng/định mức/công đoạn: chỉ kiểm phần mở rộng `.xlsx` ở FE; không kiểm kích thước.
- Nút Định mức chỉ có icon → nên thêm `data-testid`.
- Test case ST_M3_013, 022–026, 028 còn theo luồng cũ (đơn giá từng công đoạn, `/admin/piece-rates`, nút Admin disabled): QA cần cập nhật đặc tả.

## Thay đổi sau bảo vệ lần 1 (đã đối chiếu Frontend)

- Nút Lưu/Xác nhận của form modal bị `disabled` khi form đang có lỗi (`useFormErrors`): assert nút disabled + thông báo lỗi dưới ô, không chờ bấm được (`UiKit.SaveOrBlockedAsync`).
- Đơn giá đặt và duyệt theo cả mã hàng tại `/operations`; form công đoạn không còn ô đơn giá; Bậc và TG chuẩn bắt buộc khi thêm.
- (Đồng bộ BE) `POST /admin/customers` hiện trả HTTP 200, không phải 201.

- **Ô tiền VND:** `MoneyInput` chỉ nhận số nguyên (giá nhỏ nhất 1 đồng); dấu `.` `,` bị chặn.
