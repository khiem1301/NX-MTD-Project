# ST Module 9 — Round 1: các ca Failed

Kết quả: **20 ca, 14 Passed, 6 Failed**. Log: `ST_M9_Round1_fix.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 002 | System.InvalidOperationException : SAI: 0 không báo 'Số hàng đạt phải lớn hơn 0.' \| 0: nút Lưu không disabled |
| 006 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByRole(AriaRole.Row).Filter(new() { HasText = "ST_AUTO_DH28289" }).First.GetByRole(AriaRole.Button, new() { Name = "Sử… |
| 009 | System.InvalidOperationException : SAI: thiếu nút 'Lập phiếu bàn giao' (giao diện chỉ có 'Bàn giao toàn bộ') |
| 010 | System.InvalidOperationException : SAI: thiếu nút 'Lập phiếu bàn giao' \| thiếu ô 'Giao lần này' theo dòng |
| 015 | System.InvalidOperationException : SAI: thiếu nút 'Lập phiếu bàn giao' để lập phiếu ở 2 tab \| tab 2 giao lần nữa không nhận lỗi BE rõ ràng |
| 017 | System.InvalidOperationException : SAI: FE không hiện nút Sửa/Xóa cho đợt này \| sửa đợt QcLoss: không phản hồi rõ ràng |
