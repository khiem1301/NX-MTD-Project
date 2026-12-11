# IT Batch 8 — Round 1: các ca Failed

Kết quả: **136 ca, 132 Passed, 4 Failed**. Log: `IT_B8_Round1.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 040 | Expected (Q(db => db.Requests.AsNoTracking().SingleAsync(x => x.RequestId == rq.RequestId))).Status not to be "COMPLETED" because [?] R1 mở lại. |
| 069 | Expected Qty(K.M1.MaterialId) to be 100M because {"success":true,"data":[],"message":null}, but found <null>. |
| 096 | Expected m1 not to be empty because {"success":true,"data":[],"message":null}. |
| 124 | Ca trước Passed nhầm (request bị chặn vì thiếu lý do lệch): app cho sửa phiếu đang chờ duyệt, trả 200 (kỳ vọng 409/400). |
