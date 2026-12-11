<!-- SYNCED_V2 -->
# ST_CONTRACT — Module 6: Kho NVL — Nhập, Thiếu giao & Xuất

> Nguồn: `fe/src/features/warehouse/`, `features/material-return/`, component/constant dùng chung. Không đọc Backend. Cập nhật theo code Frontend ngày 09/12/2026.
> `WK` = WarehouseKeeper, `TL/TD` = TeamLeader/TeamDeputy. `{role}` = `warehouse-keeper` | `admin` | `manager` | `team-leader`.
> Tồn kho (`/warehouse/inventories`) thuộc Module 10; BTP tổ giữ (`/warehouse/piece-holdings`) thuộc Module 7.

## 1. Routes & Phân quyền

| Route URL | Màn hình (tiêu đề) | Role hợp lệ | Luồng điều hướng trước/sau |
| :--- | :--- | :--- | :--- |
| `/warehouse/materials` | "Danh mục NVL" | WK, Admin, Manager | Menu → modal Thêm/Sửa; Ngừng dùng / Dùng lại |
| `/warehouse/order-materials?orderId=` | Redirect | Admin, Manager | → `/admin/orders/:id?tab=materials` hoặc `/manager/orders/:id?tab=materials`; không có `orderId` → danh sách đơn |
| Tab NVL trong chi tiết đơn | OrderMaterialsTab | Admin, Manager | Lịch khách giao, thêm/sửa/xóa, sửa cả đơn, nhập Excel; đơn đã đóng chỉ xem |
| `/warehouse/incoming-materials` | "NVL chờ nhận", 4 tab: Khách cấp / Mua nhà cung cấp / Giao bù / Đã đóng thiếu | WK | "Lập phiếu nhập" (điền sẵn); tab Giao bù → "Lập phiếu bổ sung" |
| `/warehouse/material-receipts` | "Phiếu nhập NVL" | WK, Admin, Manager | WK lập/sửa → Admin/Manager Xác nhận / Trả lại; có thiếu → link "Xem yêu cầu thiếu NVL" |
| `/warehouse/short-deliveries` | "Thiếu NVL khi nhập" | Admin, Manager, WK (WK chỉ xem, **không có menu**) | Giao bù / Chốt không bù → WK nhận bù ở tab Giao bù |
| `/warehouse/material-issues` | "Phiếu cấp NVL / BTP" | WK, TL, TD | WK lập → TL/TD Xác nhận nhận / Từ chối. `?` tham số đơn xin (từ "Xử lý ngay") tự mở modal lập phiếu |
| `/warehouse/material-returns` | "Trả hàng về kho" | WK, TL, TD (**chỉ tổ cắt**) | TL/TD lập / Rút phiếu → WK Nhận vào kho / Từ chối |

- Role sai hoặc TL/TD sai loại tổ (`ProtectedRoute` theo `teamTypes` của menu) → bị chuyển hướng.

## 2. Form, Bảng & Selector

Quy ước chung:
- Nút tạo ở trang NVL / Phiếu nhập / Phiếu cấp đều là **"Thêm mới"**. Nút lưu modal "Lưu", hủy "Hủy".
- Nút icon có `aria-label`: "Xem", "Sửa", "Xóa", "Ngừng dùng", "Dùng lại", "Lập phiếu nhập", "Lập phiếu bổ sung".
- Hộp xác nhận: nút "Xác nhận" / "Hủy" (riêng lập phiếu trả dùng nhãn mặc định antd).
- Ô số: **dấu phẩy là phần lẻ**, dấu chấm ngăn nghìn (`Fill("1,5")`). Ngày `dd/mm/yyyy`.
- Gợi ý dưới ô nhập (`extra=` của Form.Item, vd "Không có xe nào đang rảnh…") chỉ hiện khi **rê chuột** vào ô: ca kiểm gợi ý phải `HoverAsync()` ô trước khi Assert.
- Ô tiền VND (`MoneyInput`) chỉ nhận **số nguyên**: dấu `.` `,` bị chặn, số nhỏ nhất là 1 đồng (gõ "0,01" thành "1").
- Lỗi required chung: "Vui lòng nhập thông tin này."; lý do: "Vui lòng nhập lý do."; vượt trần: "Không được vượt quá {n}."
- Nút Lưu/OK thường `disabled` khi form đang có lỗi.
- Ô tìm: `GetByPlaceholder("Tìm theo mã, tên...")`; luôn scope trong `GetByRole(Dialog)` khi mở modal.

| Field/Nút | Loại & Rule FE | Playwright Locator ưu tiên |
| :--- | :--- | :--- |
| **NVL**: Mã NVL | chỉ khi thêm; không bắt buộc, max 30, tự viết hoa | `GetByLabel("Mã NVL")` |
| Tên NVL | required, whitespace, max 200 | `GetByLabel("Tên NVL")` |
| Loại | required: Vải / Phụ liệu / Phế phẩm | `GetByLabel("Loại")` |
| Đơn vị tính | required, max 20; Vải = `m`, khóa | `GetByLabel("Đơn vị tính")` |
| Khổ vải (m) | chỉ Vải, required; min 0,01; >3,5 **chỉ cảnh báo** | `GetByLabel("Khổ vải (m)")` |
| Màu NVL | max 50 | `GetByLabel("Màu NVL")` |
| **NVL của đơn**: nút | "Thêm theo mã hàng", "Thêm NVL ngoài", "Sửa cả đơn", "Nhập từ Excel", "Khai lịch giao" | `GetByRole(Button, ...)` |
| **NVL của đơn**: nút lưu khi Sửa cả đơn | tên động "Lưu (N dòng đổi)" (N = số dòng đã sửa) | `GetByRole(Button, NameRegex "^Lưu( \(\d+ dòng đổi\))?$")` |
| Số cần / Khách cấp | 0–100.000.000, ≤3 số lẻ; ít nhất một >0 ("Phải nhập số cần hoặc số khách cấp lớn hơn 0.") | `GetByLabel("Số cần")`, `GetByLabel("Khách cấp")` |
| Ghi chú NVL đơn | ≤500 ("Ghi chú tối đa 500 ký tự.") | `GetByLabel("Ghi chú")` |
| Lịch khách giao | Số lần min max(1, đã nhận), max 99; mỗi lần 1 ngày required, không trước lần trước | `GetByLabel("Số lần khách giao")`, `GetByLabel("Ngày khách dự kiến giao")` |
| **Tạo đơn mua** (Admin/Manager, nút "Tạo đơn mua" ở Phiếu nhập) | NCC required; Đơn hàng tùy chọn; Ngày đặt ≤ hôm nay; Số lần 1–99; ngày giao required; Số mua required (min 0,001); Đơn giá ≥0,01 ("Nhập đơn giá lớn hơn 0."); NVL mới cần Đơn vị tính; Ghi chú ≤1000 | `GetByLabel("Nhà cung cấp")`, `GetByLabel("Đơn hàng")`, `GetByLabel("Ngày đặt hàng")`, `GetByTestId("purchase-order-total")` |
| **Phiếu nhập**: Nguồn | radio button "Khách cấp" / "Mua NCC", khóa khi sửa | `GetByRole(Radio, "Mua NCC")` (click theo text) |
| Đơn mua / Đơn hàng, Ngày nhập | required; chọn xong tự điền dòng còn phải nhận | `GetByLabel("Đơn mua")`, `GetByLabel("Đơn hàng")`, `GetByLabel("Ngày nhập")` |
| Dòng nhập | NVL/Dòng đơn mua required (hết nhận hoặc đủ lần giao → disabled); Số đạt required ≥0; nút xóa disabled khi còn 1 dòng | option theo mã NVL; thêm dòng: Select "Thêm NVL còn phải nhận chưa có trong phiếu" |
| Ảnh chứng từ | tối đa 5, ≤5 MB ("Ảnh vượt quá 5 MB."), không bắt buộc khi lưu | `Locator("input[type=file]")` trong dialog; nút "Thêm ảnh" |
| Chi tiết phiếu | "In / xuất Excel"; WK "Sửa" (phiếu NEW chờ/bị trả); Admin/Manager "Trả lại", "Xác nhận" (disabled khi thiếu ảnh, có Alert "Phiếu chưa có ảnh chứng từ giao hàng…") | `GetByRole(Button, ...)`; Trả lại → `GetByLabel("Lý do")` (≤500) |
| **Thiếu giao** (Manager) | Giao bù từng dòng (≤ còn thiếu, vượt → nút disabled); Số lần 1–99; ngày required ("Vui lòng chọn ngày dự kiến giao bù.") | nút "Giao bù"; `GetByLabel("Số lần giao bù dự kiến")`, `GetByLabel("Ngày dự kiến giao bù")` |
| Chốt không bù | modal lý do required ≤500 | nút "Chốt không bù"; `GetByLabel("Lý do không bù")` |
| Phiếu bổ sung (WK) | Số đạt ≤ còn phải bù (mặc định đủ); Ngày nhập required; Ghi chú ≤1000 | nút "Lập phiếu bổ sung"; `GetByLabel("Ngày nhập")` |
| **Phiếu cấp** | toggle "Cấp NVL" / "Cấp BTP"; Tổ nhận, Đơn hàng, Ngày cấp required; Đơn xin / Lệnh cắt tùy chọn (chọn thì khóa Tổ, Đơn) | `GetByLabel("Tổ nhận")`, `GetByLabel("Đơn hàng")`, `GetByLabel("Ngày cấp")`, `GetByLabel("Lệnh cắt (nếu có)")` |
| Dòng cấp | "Thêm NVL" / "Thêm BTP" (max 50); Vải ≤2 số lẻ, khác số nguyên; vượt "Khả dụng" chỉ cảnh báo; BTP vượt đơn xin → lỗi chặn; trùng "NVL này đã có ở dòng khác." | `GetByRole(Row)` theo mã NVL → `GetByRole(Spinbutton)` |
| Đề xuất | "Đề xuất số cấp" (theo lệnh cắt), "Thêm dòng đề xuất" (BTP) | `GetByRole(Button, ...)` |
| Nhận phiếu cấp (TL/TD) | Số thực nhận required ≤ số cấp; lệch → "Số nhận khác số cấp, vui lòng nhập lý do." | nút "Xác nhận nhận", "Từ chối" |
| **Lập phiếu trả** (TL/TD) | Lệnh cắt để xem vải (điền sẵn vải còn lại); Trả lần này ≤ còn trả được, ≤3 số lẻ; Phế phẩm: NVL + số required; Ghi chú ≤500 | nút "Lập phiếu trả", "Thêm phế phẩm"; placeholder "Chọn lệnh cắt", "Chọn NVL phế phẩm"; OK "Xác nhận" |
| Nhận phiếu trả (WK) | Số kho đếm required ≤ số trả; lệch → "Số đếm khác số trả, vui lòng nhập lý do." | nút "Nhận vào kho", "Từ chối"; TL/TD: "Rút phiếu" |
| Trạng thái | Nhập: Chờ xác nhận / Đã xác nhận / Bị trả lại. Thiếu: Chờ xử lý / Hoàn thành / Đã hủy; cách: Giao bù / Không bù / Chưa xử lý. Cấp: Chờ tổ nhận / Đã nhận / Bị từ chối. Trả: Chờ kho nhận / Kho đã nhận / Bị từ chối / Đã rút | `GetByRole(Row)` theo mã phiếu → `GetByText(...)` |

## 3. API Mapping

Tiền tố `/api/v1`. Lỗi API của mutation → `message.error(<message BE>)`; thành công → invalidate/reload tại chỗ, đóng modal, không đổi URL.
Phiếu nhập, thiếu giao, đơn mua: Admin gọi bằng `manager/…`.

| Hành động UI | Method + Endpoint | Payload | Phản hồi UI kỳ vọng (toast) |
| :--- | :--- | :--- | :--- |
| DS / thêm / sửa NVL | `GET/POST {role}/materials`, `PUT …/{id}` | `{materialCode?, materialName, materialType, unit, widthM, color}` | "Đã lưu NVL."; lỗi field gắn vào form |
| Đổi trạng thái NVL | `PATCH {role}/materials/{id}/status` | `{status: ACTIVE\|DISCONTINUED}` | "Đã cập nhật trạng thái NVL." |
| NVL của đơn | `GET {role}/order-materials[/paged\|/product-materials]`; `POST`, `POST /batch`, `PUT /{id}`, `DELETE /{id}` | `{orderId, materialId, requiredQty, customerQty, note?}` / `{orderId, lines}` | "Đã lưu NVL của đơn." / "Đã xóa NVL của đơn." |
| Lịch khách giao | `GET/PUT {role}/order-materials/customer-delivery/{orderId}` | `{deliveryCount, deliveryDates[]}` | "Đã lưu lịch khách giao NVL của đơn." |
| NVL chờ nhận | `GET warehouse-keeper/incoming-materials` | — | 3 tab (tab Giao bù gọi short-deliveries) |
| Tạo đơn mua | `GET manager/purchase-orders/budget-check`; `POST manager/purchase-orders` | `{orderId?, supplierId, orderDate, expectedDeliveryCount, expectedDeliveryDates[], note?, lines[{materialId \| newMaterialName/Unit/Color, orderedQty, unitPrice}]}` | Confirm "Xác nhận tạo đơn mua?" → "Đã tạo đơn mua NVL." Vượt ngưỡng: Alert "Cảnh báo giá: vượt mức chi mua NVL của đơn hàng" |
| Lập / sửa phiếu nhập | `POST {role}/material-receipts`, `PUT …/{id}`, rồi upload attachment | `{source, orderId? \| purchaseOrderId?, receiptDate, note?, lines[{orderMaterialId? \| purchaseOrderLineId?, acceptedQty}]}` | "Đã gửi phiếu nhập. …"; ảnh lỗi: warning "Đã lưu phiếu nhưng {n} ảnh chưa tải được…" |
| Xác nhận / trả phiếu | `POST …/material-receipts/{id}/confirm`, `…/return` | — / `{reason}` | "Đã xác nhận phiếu nhập." / "Đã trả phiếu nhập cho Thủ kho." |
| Excel | `GET …/material-receipts/{id}/excel`, `…/material-issues/{id}/excel` | — | Download `PhieuNhap_<mã>.xlsx` / `PhieuCap_<mã>.xlsx` |
| Xử lý thiếu | `POST {role}/short-deliveries/{id}/resolve` | `{resolution: REPLENISH, lines[{requestLineId, replenishQty}], expectedDeliveryCount, expectedDeliveryDates}` / `{resolution: NO_REPLENISH, note}` | "Đã ghi nhận cách xử lý hàng thiếu." |
| Phiếu bổ sung | `POST {role}/material-receipts/supplementary` | `{shortageRequestId, receiptDate, note?, lines[{requestLineId, acceptedQty}]}` | "Đã gửi phiếu bổ sung cho Quản đốc xác nhận." |
| Lập phiếu cấp | `POST warehouse-keeper/material-issues` | `{warehouseType, workOrderId?, orderId, receivingTeamId, requestId?, issueDate, lines}` | "Đã lập phiếu cấp, số lượng đã được giữ chỗ." |
| Nhận / từ chối cấp | `POST team-leader/material-issues/{id}/confirm`, `…/reject` | `{lines[{materialIssueLineId, confirmedQty, discrepancyReason?}]}` / `{reason}` | "Đã xác nhận nhận hàng." / "Đã từ chối phiếu cấp." |
| Lập / rút phiếu trả | `GET team-leader/material-returns/returnable`; `POST team-leader/material-returns`; `POST …/{id}/cancel` | `{warehouseType, workOrderId?, orderId?, note?, lines[{materialId?, orderLineId?, returnedQty}]}` | "Đã lập phiếu trả, chờ Thủ kho nhận." / "Đã rút phiếu trả." |
| Nhận / từ chối trả | `POST warehouse-keeper/material-returns/{id}/confirm`, `…/reject` | `{lines[{materialReturnLineId, confirmedQty, discrepancyReason?}]}` / `{reason}` | "Đã nhận hàng trả vào kho." / "Đã từ chối phiếu trả." |

## 4. Điểm nghi vấn lệch pha

- Khổ vải >3,5 m, số vượt trần của nhiều ô `QtyInput` chỉ hiện cảnh báo, không chặn Lưu (trông vào BE).
- Phiếu cấp BTP không nhập dòng nào → toast "Nhập số cấp cho ít nhất một loại **vải**." (sai ngữ cảnh BTP).
- Phiếu nhập: cho lưu toàn bộ Số đạt = 0; không chặn vượt "Còn phải nhận" (trái chú thích trong code); Ngày nhập / Ngày cấp không chặn tương lai.
- Giao bù toàn 0, hoặc phiếu bổ sung toàn 0 (`lines: []`) vẫn gửi được.
- Toast sau lưu phiếu nhập bảo "mở chi tiết và đính kèm ảnh", nhưng màn chi tiết `canEdit=false`; chỉ thêm ảnh được qua "Sửa". Phiếu bổ sung không có "Sửa" và form lập không có ô ảnh → nguy cơ không bao giờ xác nhận được.
- Nút "Xác nhận" phiếu nhập còn bật trong lúc danh sách ảnh chưa tải xong → chờ response attachments trước khi assert.
- Sửa cả đơn lưu tuần tự từng dòng, không rollback: "Đã lưu {k}/{n} dòng, dòng tiếp theo lỗi: …".
- Form trả hàng có nhánh tổ may (BTP) nhưng route chỉ cho tổ cắt → nhánh không tới được.
- Phiếu trả: hộp xác nhận "Lập phiếu trả hàng về kho?" hiện trước khi validate; không nhập gì → warning "Nhập số lượng trả ít nhất một dòng." Hộp này dùng `Modal.confirm` thô, nhãn nút khác các màn còn lại.
- `/warehouse/short-deliveries`: WK không có menu nhưng vẫn vào được bằng URL/link.
- Nút xóa dòng ở phiếu nhập và đơn mua chỉ có icon, **không có aria-label** → cần bổ sung hoặc scope theo dòng.
- Trùng nhãn dễ nhầm locator: "Giao bù" (tab, nút, tag), "Xác nhận" (nút phiếu và hộp confirm), "Bị từ chối" (cấp/trả), tiêu đề modal lập phiếu nhập trùng tiêu đề trang.
- SSE: không màn nào bắt buộc để chạy luồng thường. Chỉ đặt `BlockRealtime => false` cho ca kiểm tự cập nhật giữa 2 role không reload: phiếu nhập (WK ↔ Manager), thiếu giao, phiếu cấp (WK ↔ TL), phiếu trả (TL ↔ WK).
