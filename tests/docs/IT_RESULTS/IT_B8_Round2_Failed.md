# IT Batch 8 — Round 2: các ca Failed

Kết quả: **136 ca, 132 Passed, 4 Failed**. Log: `IT_B8_Round2.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 040 | Expected (Q(db => db.Requests.AsNoTracking().SingleAsync(x => x.RequestId == rq.RequestId))).Status not to be "COMPLETED" because [?] R1 mở lại. |
| 069 | Expected Qty(K.M1.MaterialId) to be 100M because {"success":true,"data":[],"message":null}, but found <null>. |
| 096 | Expected m1 not to be empty because {"success":true,"data":[],"message":null}. |
| 124 | Expected r.Code to be one of {409, 400} because 200 {"success":true,"data":{"stocktakeId":190,"stocktakeCode":"KK-B8-0179f83357","warehouseType":"MATERIAL","scope":"Kho vải","stocktakeDate":"2026-11-… |
