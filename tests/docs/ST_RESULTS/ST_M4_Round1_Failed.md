# ST Module 4 — Round 1: các ca Failed

Kết quả: **22 ca, 18 Passed, 4 Failed**. Log: `ST_M1_5_Round3_Unlock2.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 001 | System.InvalidOperationException : SAI: payload POST /admin/customer-orders không theo cấu trúc blocks[].lines[] (thực tế gửi lines[] ở cấp gốc) |
| 007 | System.InvalidOperationException : SAI: đơn giá nhập '-1' không bị chặn \| đơn giá nhập '100000000,01' không bị chặn \| đơn giá nhập '1500,555' không bị chặn \| SL nhập '1,5' không bị chặn |
| 008 | Expected value to be between 400 and 499, but found 200. |
| 012 | System.InvalidOperationException : SAI: nút bị disable nhưng không thấy hint 'Chưa nhận NVL nào…' |
