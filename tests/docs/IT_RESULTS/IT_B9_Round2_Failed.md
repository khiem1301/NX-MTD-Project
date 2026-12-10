# IT Batch 9 — Round 2: các ca Failed

Kết quả: **173 ca, 164 Passed, 9 Failed**. Log: `IT_B9_Round2.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 032 | Expected (a.MovementType, a.Status, a.Quantity, a.SewingTeamId, a.WorkDate, a.ConfirmedQty) to be equal to { Item1 = "HANDOVER", Item2 = "PENDING", Item3 = 30, Item4 = 66210, Item5 = <2026-11-24>, It… |
| 047 | Expected res.Where(r => !IsSuccess(r)) to contain only items matching ((r.Code == 409) AndAlso (r.ErrorCode == "COMMON_DB_RULE")) because 409 {"success":false,"errorCode":"ALLOCATION_EXCEEDS_REQUIRED… |
| 069 | Expected IdSet(r, "workAllocationId") {empty} to contain 1692. |
| 082 | Expected JStr(item, "status") to be equivalent to the same string because {"success":true,"data":{"items":[{"workAllocationId":1699,"workDate":"2026-11-24","movementType":"HANDOVER","sewingTeamId":66… |
| 084 | Expected r.Body "{"success":true,"data":[{"sewingTeamId":66415,"teamCode":"T_SEW01","orderLineId":64606,"orderCode":"DH-B9-1-159a9cb27e","productCode":"SP001","color":"Đen","sizeCode":"M","receivedQt… |
| 122 | Expected (LimitAsync()) to be less than or equal to 30, but found 100 (difference of 70). |
| 129 | Expected r.Code to be one of {409, 400} because 403 {"success":false,"errorCode":"PRODUCTION_EDIT_DEADLINE_PASSED","message":"Đã quá 24 giờ kể từ lúc lập phiếu, tổ trưởng không sửa / hủy được. Liên h… |
| 151 | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":2161,"message":"Đã lưu đợt QC."}, but found 200. |
| 165 | Expected r.Body "{"success":true,"data":{"sewingTeamId":66675,"orderLineId":64866,"received":100,"finished":0,"scrap":0,"onLine":100},"message":null}" to contain ":17". |
