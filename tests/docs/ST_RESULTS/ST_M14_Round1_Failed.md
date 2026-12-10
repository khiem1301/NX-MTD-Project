# ST Module 14 — Round 1: các ca Failed

Kết quả: **22 ca, 5 Passed, 17 Failed**. Log: `ST_M14_Round1_fix3.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 001 | System.InvalidOperationException : SAI: không có nút 'Xem trước' (giao diện xem trước tự động khi chọn file) \| file mẫu trống: xem trước không có Hợp lệ (cần điền dữ liệu chi phí vào file mẫu) \| khôn… |
| 003 | System.InvalidOperationException : SAI: không có tháng nào hiện thẻ 'Tháng đã khóa' (không dựng được tháng đã khóa) |
| 004 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for Locator(".ant-select-dropdown:visible .ant-select-item-option").Filter(new() { HasText = "ST_AUTO_DH31358" }).First |
| 005 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for Locator(".ant-select-dropdown:visible .ant-select-item-option").Filter(new() { HasText = "ST_AUTO_DH31359" }).First |
| 006 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for Locator(".ant-select-dropdown:visible .ant-select-item-option").Filter(new() { HasText = "ST_AUTO_DH31360" }).First |
| 007 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for Locator(".ant-select-dropdown:visible .ant-select-item-option").Filter(new() { HasText = "ST_AUTO_DH31361" }).First |
| 008 | System.InvalidOperationException : SAI: không có nút 'Lưu KPI theo ngày' / lịch KPI |
| 009 | System.InvalidOperationException : SAI: không có 'Kết thúc đơn của tổ' |
| 011 | System.InvalidOperationException : SAI: Accountant: không thấy đơn đã giao trong bảng doanh thu \| Admin: không thấy đơn đã giao trong bảng doanh thu \| số liệu Accountant và Admin không khớp |
| 012 | System.InvalidOperationException : SAI: tháng hiện tại không đủ 3 mục đầu vào để 'Tính ngay' (không dựng được chi phí tháng + lương duyệt) |
| 014 | System.InvalidOperationException : SAI: không tải được Excel tổng hợp chi phí \| không có thẻ 'Tháng đã khóa' |
| 017 | System.InvalidOperationException : SAI: không có nút 'Xem trước' (giao diện xem trước tự động khi chọn file) \| popup xem trước không có dòng Hợp lệ để thêm/xóa/hoàn tác (file mẫu trống) \| không có nú… |
| 018 | System.InvalidOperationException : SAI: không có nút 'Xem trước' (giao diện xem trước tự động khi chọn file) \| không dựng được dòng lỗi để thử 'Nhập chi phí tháng' |
| 019 | System.InvalidOperationException : SAI: không có kết quả hòa vốn có mã thặng dư âm/dương/0 (không dựng được dữ liệu đầu vào) |
| 020 | System.InvalidOperationException : SAI: không có lịch sử các lần tính để mở lần tính cũ |
| 021 | System.InvalidOperationException : SAI: không có dòng công nhân để mở bảng con (Công đoạn / Sản lượng / Đơn giá / Thành tiền) |
| 022 | System.InvalidOperationException : SAI: doanh thu không tự cập nhật đơn vừa giao không reload |
