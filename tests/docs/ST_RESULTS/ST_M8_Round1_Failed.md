# ST Module 8 — Round 1: các ca Failed

Kết quả: **28 ca, 15 Passed, 13 Failed**. Log: `ST_M8_Round1_fix5.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 003 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for Locator(".ant-select-dropdown:visible .ant-select-item-option").Filter(new() { HasText = "ST_AUTO_DH27485" }).First |
| 008 | System.InvalidOperationException : SAI: dòng đơn không phân công không báo 'Chưa có phân công nào cho dòng đơn này' |
| 013 | System.InvalidOperationException : SAI: số lượng 0 không báo 'Số lượng phải lớn hơn 0.' \| số lượng 0: nút Lưu không disabled |
| 014 | System.InvalidOperationException : SAI: Nhập sai sản lượng không ghi chú: không báo bắt buộc + Lưu không disabled \| Lý do 'Khác' không ghi chú: không báo 'Lý do "Khác" bắt buộc ghi chú.' |
| 015 | System.InvalidOperationException : SAI: thiếu dòng 'Tối đa 50' |
| 016 | System.InvalidOperationException : SAI: sau hủy không hiện 'Phiếu đã hủy' |
| 017 | System.InvalidOperationException : SAI: thiếu lý do: không báo 'Quản đốc sửa phiếu phải nhập lý do.' / Lưu không disabled \| Ngày/Dòng đơn sửa được |
| 019 | System.InvalidOperationException : SAI: thiếu toast 'Đã gửi đơn cắt bù cho Quản đốc duyệt.' |
| 020 | System.InvalidOperationException : SAI: không chọn chi tiết: không báo 'Chọn chi tiết cần cắt bù.' |
| 021 | System.InvalidOperationException : SAI: không có phiếu mà không hiện 'Bạn chưa có phiếu nào.' (tài khoản Worker đã có phiếu từ dữ liệu khác) |
| 023 | System.InvalidOperationException : SAI: thiếu công đoạn cố định 'Kiểm hoàn thiện (QA/QC)' \| thiếu 'Vui lòng ghi rõ làm mất thế nào.' + Lưu disabled |
| 024 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for Locator(".ant-select-dropdown:visible .ant-select-item-option").First - - locator resolved to <div aria-selected="true" t… |
| 028 | System.InvalidOperationException : SAI: phiếu không chuyển 'Phiếu đã hủy' |
