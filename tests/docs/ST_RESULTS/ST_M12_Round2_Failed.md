# ST Module 12 — Round 2: các ca Failed

Kết quả: **28 ca, 13 Passed, 15 Failed**. Log: `ST_GIO4_B.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 002 | System.InvalidOperationException : SAI: đã nhập lượt quẹt mã 5678 nhưng không có danh sách mã chưa khớp / nút 'Gán mã chấm công' để gán [Locator expected to be visible] |
| 003 | System.InvalidOperationException : SAI: không có nút 'Gán mã chấm công' trên giao diện (danh sách mã chưa khớp không được hiển thị) [Timeout 4000ms exceeded.] |
| 004 | System.InvalidOperationException : SAI: công nhân không tạo được đơn 'Chấm công bù' trên giao diện (/requests không có loại này cho vai trò nào) [Locator expected to be visible] \| không lưu được chấm… |
| 007 | System.InvalidOperationException : SAI: file .csv không bị chặn |
| 009 | System.InvalidOperationException : SAI: không có tick ăn (Worker chưa quẹt vân tay hôm nay: không dựng được dữ liệu máy chấm công) [Locator expected to be visible] |
| 011 | System.InvalidOperationException : SAI: không có ô 'Số suất khách' \| bỏ trống không báo 'Vui lòng nhập số suất khách.' \| −1 không bị chặn \| 0 không lưu được \| ghi chú 301 không bị chặn \| Đơn giá nhập… |
| 013 | System.InvalidOperationException : SAI: không chọn được 'Người xử lý' WK \| thiếu toast 'Đã gửi đơn, đang chờ xử lý.' |
| 014 | System.InvalidOperationException : SAI: Tiêu đề 201 không bị chặn |
| 015 | System.InvalidOperationException : SAI: người tạo không thấy 'Bị từ chối' |
| 016 | System.InvalidOperationException : SAI: id không tồn tại: không có thông báo rõ ràng |
| 017 | System.InvalidOperationException : SAI: thiếu toast 'Đã hoàn thành đơn.' |
| 023 | System.InvalidOperationException : SAI: tiêu đề/nút của modal không phải 'Tạo hồ sơ …' |
| 024 | System.InvalidOperationException : SAI: tiêu đề/nút của modal không phải 'Tạo hồ sơ …' |
| 026 | System.InvalidOperationException : SAI: số lượng vượt còn xin được không báo lỗi inline / nút gửi không disabled |
| 027 | System.InvalidOperationException : SAI: màn người tạo không tự đổi trạng thái đơn không reload [Locator expected to be visible] \| không dựng được 'TL xác nhận rà soát suất ăn' để kiểm cập nhật suất ă… |
