# ST Module 6 — Round 1: các ca Failed

Kết quả: **91 ca, 55 Passed, 36 Failed**. Log: `ST_M6_Round1_rerun3.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 002 | System.InvalidOperationException : SAI: lỗi trùng không gắn vào ô Mã NVL |
| 004 | System.InvalidOperationException : SAI: khổ 0: không báo lỗi FE / Lưu không disabled |
| 006 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByRole(AriaRole.Dialog).Last.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Thêm\\ NVL$") }) - - locator re… |
| 007 | System.InvalidOperationException : SAI: lộ dữ liệu kho |
| 010 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByRole(AriaRole.Dialog).Last.GetByLabel("Số cần") |
| 011 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByRole(AriaRole.Dialog).Last.GetByLabel("Số cần") |
| 012 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByRole(AriaRole.Dialog).Last.GetByLabel("Số cần") |
| 014 | System.InvalidOperationException : SAI: không báo lỗi 'không trước lần trước' ở lần 2 \| nút lưu không disabled |
| 017 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Lưu$") }).Last |
| 021 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByRole(AriaRole.Dialog).Last.Locator("[id$='_material']").First |
| 022 | System.InvalidOperationException : SAI: không hiện hộp 'Xác nhận tạo đơn mua?' |
| 023 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByRole(AriaRole.Dialog).Last.Locator("[id$='_material']").First |
| 024 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByRole(AriaRole.Dialog).Last.Locator("[id$='_material']").First |
| 026 | System.InvalidOperationException : SAI: phiếu không ở trạng thái 'Chờ xác nhận' / nguồn 'Khách cấp' / sai ngày |
| 030 | Microsoft.Playwright.PlaywrightException : Error: Non-multiple file input can only accept single file Call log: - - waiting for GetByRole(AriaRole.Dialog).Last.Locator("input[type=file]") - - locator… |
| 031 | System.InvalidOperationException : SAI: số thiếu không phải 5 |
| 038 | System.InvalidOperationException : SAI: không tải được PhieuNhap_PN-20261210-050.xlsx |
| 043 | System.InvalidOperationException : SAI: lộ dữ liệu kho |
| 044 | System.InvalidOperationException : SAI: lộ dữ liệu kho |
| 045 | System.InvalidOperationException : SAI: WK không thấy dòng ở tab 'Giao bù' kèm ngày dự kiến |
| 051 | System.Threading.Tasks.TaskCanceledException : The request was canceled due to the configured HttpClient.Timeout of 60 seconds elapsing. ---- System.TimeoutException : The operation was canceled. ---… |
| 059 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for Locator(".ant-select-dropdown:visible .ant-select-item-option").Filter(new() { HasText = "ST_AUTO_121015412" }).First |
| 062 | System.InvalidOperationException : SAI: Tổ nhận / Đơn hàng không tự điền và khóa \| 'Đề xuất số cấp' không thêm dòng vải \| không có toast thành công \| sau F5 phiếu không gắn lệnh cắt / tổ |
| 063 | System.InvalidOperationException : Dữ liệu mồi POST /common/request-inbox/125/approve -> 404: {"success":false,"errorCode":"COMMON_NOT_FOUND","message":"Không tìm thấy dữ liệu hoặc bạn không có quyền… |
| 064 | System.InvalidOperationException : Dữ liệu mồi POST /common/requests -> 400: {"success":false,"errorCode":"REQUEST_LINES_INVALID","message":"Số xin vượt số khả dụng trong kho: ST_AUTO_SPBIA2 Trắng/M … |
| 065 | System.InvalidOperationException : SAI: thiếu thông báo yêu cầu nhập số cấp |
| 066 | System.InvalidOperationException : SAI: sau F5 phiếu không đủ 50 dòng |
| 069 | System.InvalidOperationException : SAI: thiếu 'Số nhận khác số cấp, vui lòng nhập lý do.' \| 51 > số cấp 50,5 không bị chặn |
| 071 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByPlaceholder("Tìm theo mã, tên...").First |
| 073 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByPlaceholder("Tìm theo mã, tên...").First |
| 075 | System.InvalidOperationException : SAI: không tải được PhieuCap_PC-20261210-069.xlsx |
| 076 | System.InvalidOperationException : SAI: lộ dữ liệu kho |
| 077 | System.InvalidOperationException : SAI: không điền sẵn 10,5 \| chi tiết không đủ 2 dòng đúng số |
| 083 | System.InvalidOperationException : SAI: thiếu 'Số đếm khác số trả, vui lòng nhập lý do.' \| 12 > số trả 10,5 không bị chặn |
| 086 | System.InvalidOperationException : SAI: lộ dữ liệu kho |
| 090 | System.InvalidOperationException : SAI: không về đăng nhập / không báo hết phiên |
