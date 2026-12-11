# ST Module 6 — Round 2: các ca Failed

Kết quả: **91 ca, 66 Passed, 25 Failed**. Log: `ST_GIO4_B.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 004 | System.InvalidOperationException : SAI: khổ 0: không báo lỗi FE / Lưu không disabled |
| 006 | System.InvalidOperationException : SAI: NVL ngừng dùng vẫn chọn được khi lập phiếu cấp [Locator expected to have count '0'] |
| 011 | System.InvalidOperationException : SAI: nút Lưu không disabled |
| 012 | System.InvalidOperationException : SAI: Số cần 100.000.001 không bị chặn ở FE |
| 014 | System.InvalidOperationException : SAI: không báo lỗi 'không trước lần trước' ở lần 2 \| nút lưu không disabled |
| 017 | System.InvalidOperationException : SAI: thiếu 'Đã lưu 2/5 dòng, dòng tiếp theo lỗi: …' \| sau lưu: dòng 1–2 đổi, dòng 3–5 giữ cũ — sai |
| 021 | System.InvalidOperationException : SAI: không hiện hộp 'Xác nhận tạo đơn mua?' \| thiếu toast 'Đã tạo đơn mua NVL.' \| WK không thấy NVL ST_AUTO_121158091 ở tab 'Mua nhà cung cấp' \| WK không thấy NVL S… |
| 022 | System.InvalidOperationException : SAI: không hiện hộp 'Xác nhận tạo đơn mua?' |
| 024 | System.InvalidOperationException : SAI: không hiện hộp 'Xác nhận tạo đơn mua?' |
| 026 | System.InvalidOperationException : SAI: phiếu không ở trạng thái 'Chờ xác nhận' / nguồn 'Khách cấp' / sai ngày |
| 031 | System.InvalidOperationException : SAI: số thiếu không phải 5 |
| 033 | System.InvalidOperationException : SAI: lệch pha: BE nhận số đạt 60 > còn phải nhận 50 |
| 045 | System.InvalidOperationException : SAI: WK không thấy dòng ở tab 'Giao bù' kèm ngày dự kiến |
| 051 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByRole(AriaRole.Row).Filter(new() { HasText = "YC261211-099" }).First.GetByRole(AriaRole.Button, new() { Name = "Xem" … |
| 054 | System.InvalidOperationException : SAI: phiếu bổ sung không xác nhận được: 'Xác nhận' disabled vì thiếu ảnh, không có chỗ thêm ảnh |
| 058 | System.InvalidOperationException : SAI: thiếu toast 'Đã lập phiếu cấp, số lượng đã được giữ chỗ.' \| sau F5 phiếu không 'Chờ tổ nhận' \| khả dụng = 500.000, kỳ vọng 449,5 |
| 059 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for Locator(".ant-select-dropdown:visible .ant-select-item-option").Filter(new() { HasText = "ST_AUTO_121199284" }).First |
| 062 | System.InvalidOperationException : SAI: Tổ nhận / Đơn hàng không tự điền và khóa \| 'Đề xuất số cấp' không thêm dòng vải \| không có toast thành công \| sau F5 phiếu không gắn lệnh cắt / tổ |
| 063 | System.InvalidOperationException : SAI: đơn xin chưa được xử lý (trạng thái Approved) [Expected string not to be "Approved".] |
| 065 | System.InvalidOperationException : SAI: thiếu thông báo yêu cầu nhập số cấp |
| 066 | System.InvalidOperationException : SAI: sau F5 phiếu không đủ 50 dòng |
| 069 | System.InvalidOperationException : SAI: thiếu 'Số nhận khác số cấp, vui lòng nhập lý do.' \| 51 > số cấp 50,5 không bị chặn |
| 077 | System.InvalidOperationException : SAI: không điền sẵn 10,5 \| chi tiết không đủ 2 dòng đúng số |
| 083 | System.InvalidOperationException : SAI: thiếu 'Số đếm khác số trả, vui lòng nhập lý do.' \| 12 > số trả 10,5 không bị chặn |
| 090 | System.InvalidOperationException : SAI: không về đăng nhập / không báo hết phiên |
