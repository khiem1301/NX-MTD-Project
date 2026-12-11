<!-- SYNCED_V2 -->
# ST_CONTRACT — Module 16: Thông số hệ thống (trần nhập liệu, giờ chốt suất ăn, hệ số TGQĐ)

> Nguồn: `fe/src/app/{SystemSettingsPage.tsx,systemSettings.ts,featureSlots.ts}`, `features/orders/pages/OrderLimitsPage`, `features/meal/pages/MealSettingsPage`, `features/production/pages/SkillFactorsPage` (+ `hooks/useSkillFactorDraft`), `constants/{routes,apiEndpoints,messages}.ts`. Không đọc Backend.

## 1. Routes & Phân quyền

| Route URL | Màn hình | Role hợp lệ | Luồng điều hướng trước/sau |
| :--- | :--- | :--- | :--- |
| `/admin/system-settings` | SystemSettingsPage "Thông số hệ thống": 3 thẻ cạnh nhau (xs 24 / lg 12 / xxl 8 cột): "Trần nhập liệu đơn hàng", giờ chốt suất ăn, "Hệ số quy đổi TGQĐ theo bậc" | Admin | Menu "Thông số hệ thống" → mỗi thẻ có form và nút Lưu riêng, lưu độc lập |

- Role khác Admin → redirect `/`. Route cũ `/admin/meal-settings`, `/admin/order-limits`, `/admin/skill-factors` (nếu có) không còn trong router/menu. Mỗi thẻ tải lazy (Skeleton trong lúc tải; lỗi tải → `QueryError` có nút thử lại).

## 2. Form, Bảng & Selector

| Field/Nút | Loại & Rule FE | Playwright Locator ưu tiên |
| :--- | :--- | :--- |
| Tiêu đề trang | Heading "Thông số hệ thống" | `GetByRole(Heading, "Thông số hệ thống")` |
| Số lượng tối đa mỗi size | InputNumber ≥ 0, nguyên (precision 0), hiển thị dấu phẩy nghìn; trống = không giới hạn ("Để trống nếu không giới hạn."); 0 ở server hiện ô trống | `GetByLabel("Số lượng tối đa mỗi size")` |
| Đơn giá tối đa của mã hàng (đ) | InputNumber ≥ 0, 2 số lẻ, dấu phẩy nghìn; trống = không giới hạn | `GetByLabel("Đơn giá tối đa của mã hàng (đ)")` |
| Lưu (Trần nhập liệu) | Button primary "Lưu" (trong thẻ "Trần nhập liệu đơn hàng"); ô trống gửi 0; toast "Đã lưu trần nhập liệu." | `GetByRole(Button, "Lưu")` giới hạn trong thẻ (dùng `Locator` theo heading của thẻ) |
| Giờ nhắc xác nhận | TimePicker `HH:mm`, bước 5 phút, required ("Vui lòng chọn giờ."), không xóa được; hint "…Mặc định 08:15." | `GetByLabel("Giờ nhắc xác nhận")` |
| Giờ chốt suất ăn | TimePicker `HH:mm`, bước 5 phút, required; phải trong 05:00–11:00 ("Giờ chốt phải từ 05:00 đến 11:00."); phải muộn hơn giờ nhắc ("Giờ nhắc phải sớm hơn giờ chốt."); hint "Từ 05:00 đến 11:00. Mặc định 08:30." | `GetByLabel("Giờ chốt suất ăn")` |
| Lưu (Giờ chốt) | Button "Lưu"; toast "Đã lưu giờ chốt suất ăn." | `GetByRole(Button, "Lưu")` trong thẻ |
| Hệ số theo bậc | Mỗi bậc một InputNumber (nhãn "Bậc {n}", `id=skill-factor-…`), 0 < hệ số ≤ `MAX_SKILL_FACTOR` (10), bước 0,01, tối đa 4 số lẻ, dấu phẩy thập phân `,`; hệ số 0 → ô viền đỏ; có placeholder "Nhập hệ số" | `GetByLabel("Bậc 1")`, `GetByPlaceholder("Nhập hệ số")` |
| Thêm bậc | Button dashed "Thêm bậc"; disable khi đã đủ `MAX_SKILL_LEVEL` (9) bậc | `GetByRole(Button, "Thêm bậc")` |
| Xóa bậc | Nút icon `aria-label="Xóa bậc {n}"`; disable khi chỉ còn 1 bậc (`!canRemove`); xóa → các bậc sau đánh số lại + Alert warning "Các bậc phía sau đã được đánh số lại. …" | `GetByRole(Button, "Xóa bậc 2")` |
| Lưu hệ số | Button primary "Lưu hệ số"; disable khi có hệ số rỗng/0/>10 hoặc không còn bậc (`!canSave`); toast "Đã lưu." | `GetByRole(Button, "Lưu hệ số")` |
| Bỏ các chỗ đã sửa | Button "Bỏ các chỗ đã sửa" chỉ hiện khi form đã sửa (`isDirty`); khôi phục dữ liệu server | `GetByRole(Button, "Bỏ các chỗ đã sửa")` |

## 3. API Mapping

| Hành động UI | Method + Endpoint | Payload | Phản hồi UI kỳ vọng |
| :--- | :--- | :--- | :--- |
| Tải trần nhập liệu | `GET /api/v1/admin/order-limits` | — | Điền 2 ô (0 → ô trống) |
| Lưu trần nhập liệu | `PUT /api/v1/admin/order-limits` | `{maxQtyPerSize, maxUnitPrice}` (trống = 0) | Toast "Đã lưu trần nhập liệu."; form tạo/sửa đơn (Module 4) và nhập đơn giá công đoạn (Module 3) áp trần mới |
| Tải giờ chốt | `GET /api/v1/admin/meal-settings` | — | Điền 2 TimePicker |
| Lưu giờ chốt | `PUT /api/v1/admin/meal-settings` | `{reminderTime:"HH:mm", cutoffTime:"HH:mm"}` | Toast "Đã lưu giờ chốt suất ăn." |
| Tải hệ số TGQĐ | `GET /api/v1/admin/skill-factors` | — | Các dòng "Bậc n" |
| Lưu hệ số TGQĐ | `PUT /api/v1/admin/skill-factors` | `{factors:[number,…]}` (theo thứ tự bậc 1..n) | Toast "Đã lưu."; nháp được reset theo dữ liệu mới |

> Verb `PUT`/`POST` của 3 endpoint lưu chưa đọc từ FE `api/*.ts` (chỉ xác nhận URL qua `constants/apiEndpoints.ts`); khi viết test, đối chiếu bằng `WaitForResponseAsync` theo URL, không khóa verb.

## 4. Điểm nghi vấn lệch pha FE-BE

- **SSE / `BlockRealtime`**: màn này không cần `BlockRealtime => false` cho các case lưu/validate thông thường. Chỉ override `false` nếu test "Admin A đổi thông số → Admin B (context khác) thấy giá trị mới không reload".
- Ba thẻ dùng chung URL nhưng `Lưu` giống nhau ("Lưu" ×2, "Lưu hệ số") → Locator phải giới hạn trong thẻ (theo heading thẻ), tránh `GetByRole(Button, "Lưu")` toàn trang gây strict-mode violation.
- Trần nhập liệu: trống và 0 đều nghĩa "không giới hạn" (FE gửi 0); FE không chặn số âm ngoài `min=0`, không có trần trên → trần quá lớn hợp lệ. Tác động thật nằm ở form đơn hàng/đơn giá (Module 3, 4): cảnh báo giá "ngay lúc nhập" lấy từ `useOrderLimits` (cache) → test chéo module phải reload sau khi lưu.
- Giờ chốt: khung 05:00–11:00 và mặc định 08:15/08:30 là hằng số FE ("khớp BE MealSettingsService") → nguy cơ lệch nếu BE đổi; FE chỉ validate khi submit/đổi giờ, nút Lưu không dùng `useFormErrors` (không bị disable khi lỗi) → case lỗi assert thông báo inline + không có toast, không assert nút disabled.
- Hệ số TGQĐ: xóa bậc làm đánh số lại, FE chỉ cảnh báo; công đoạn đang ghi số bậc cũ sẽ tính theo hệ số mới (BE) — FE không chặn. `MAX_SKILL_LEVEL = 9`, `MAX_SKILL_FACTOR = 10` hardcode.
- Hệ số 0 hiển thị lỗi (status error) nhưng không có chữ thông báo → chỉ nút Lưu disabled là tín hiệu duy nhất; dùng `Expect(...).ToBeDisabledAsync()`.
- Trên điện thoại 3 thẻ xếp dọc; thứ tự DOM cố định (Trần → Giờ chốt → Hệ số) nhưng không dùng chỉ số thứ tự để locate.
- Dữ liệu test phải khôi phục giá trị gốc của 3 thông số sau mỗi case (qua chính giao diện) vì đây là cấu hình dùng chung toàn hệ thống; không dùng tiền tố `ST_AUTO_` được (không có trường văn bản).
