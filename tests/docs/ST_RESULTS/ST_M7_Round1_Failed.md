# ST Module 7 — Round 1: các ca Failed

Kết quả: **28 ca, 17 Passed, 11 Failed**. Log: `ST_M7_Round1_fix4.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 002 | System.InvalidOperationException : SAI: 101: nút Lưu không bị disabled-khóa như đặc tả |
| 003 | System.InvalidOperationException : SAI: không khai được 2 chi tiết cắt lẻ trùng nhau (ô Chi tiết không có lựa chọn) \| thiếu toast duplicateExtra |
| 004 | System.InvalidOperationException : SAI: thiếu Alert 'Không đủ vải cho lệnh cắt' / 'Vải không đủ rộng để cắt' |
| 005 | System.InvalidOperationException : SAI: lệnh thứ 2 không hiện lỗi BE rõ ràng |
| 008 | System.InvalidOperationException : SAI: thiếu SL không báo 'Nhập số lượng sau cắt cho ít nhất một màu - size.' \| bỏ trống Ca không báo required |
| 015 | System.InvalidOperationException : SAI: trống: không báo required / OK không disabled \| thiếu toast 'Đã đóng lệnh cắt thiếu, lệnh cắt hoàn thành.' \| trạng thái không là 'Hoàn thành' sau F5 |
| 017 | System.InvalidOperationException : SAI: API POST /team-leader/work-orders không trả 403 |
| 020 | System.InvalidOperationException : SAI: không hiện hộp 'Xác nhận số được giao?' \| từ chối thiếu lý do: OK không disabled |
| 021 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for GetByText("Xác nhận 3 phiếu?").First - … |
| 022 | System.InvalidOperationException : SAI: thiếu lý do: OK không disabled |
| 025 | System.InvalidOperationException : SAI: thiếu cột 'Mét/SP (định mức)' \| thiếu cảnh báo 'cao hơn định mức' |
