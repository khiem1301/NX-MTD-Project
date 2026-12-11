# IT Batch 10 — Round 1: các ca Failed

Kết quả: **152 ca, 149 Passed, 3 Failed**. Log: `IT_B10_Round1.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 020 | Expected r.Items() to be empty because không lộ số liệu của TS2, but found at least one item {{"orderLineId":19092,"productId":11123,"productCode":"SP002","color":"Xanh-58a8307bca","sizeCode":"M","qc… |
| 114 | Thực tế 200 "Đã ghi chuyến, chờ kết thúc chuyến."; kỳ vọng 400 \| 409:COMMON_CONSTRAINT_VIOLATION |
| 137 | Expected results.Count(IsSuccess) to be 1 because đúng 1 request thắng. 200 {"success":true,"data":{"vehicleTripId":8170,"vehicleId":14447,"plateNumber":"B10-89990072f8","tripDate":"2026-11-24","driv… |
