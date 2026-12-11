# ST Module 14 — Round 2: các ca Failed

Kết quả: **22 ca, 15 Passed, 7 Failed**. Log: `ST_GIO4_B.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 003 | System.InvalidOperationException : SAI: không có tháng nào hiện thẻ 'Tháng đã khóa' (không dựng được tháng đã khóa) [Locator expected to be visible] |
| 011 | System.InvalidOperationException : SAI: Accountant: không thấy đơn đã giao trong bảng doanh thu \| Admin: không thấy đơn đã giao trong bảng doanh thu \| số liệu Accountant và Admin không khớp |
| 012 | System.InvalidOperationException : SAI: tháng hiện tại không đủ 3 mục đầu vào để 'Tính ngay' (không dựng được chi phí tháng + lương duyệt) |
| 014 | System.InvalidOperationException : SAI: không tải được Excel tổng hợp chi phí [Timeout 10000ms exceeded while waiting for event "Download"] \| không có thẻ 'Tháng đã khóa' [Locator expected to be visi… |
| 019 | System.InvalidOperationException : SAI: không có kết quả hòa vốn có mã thặng dư âm/dương/0 (không dựng được dữ liệu đầu vào) |
| 020 | System.InvalidOperationException : SAI: không có lịch sử các lần tính để mở lần tính cũ |
| 022 | System.InvalidOperationException : SAI: doanh thu không tự cập nhật đơn vừa giao không reload |
