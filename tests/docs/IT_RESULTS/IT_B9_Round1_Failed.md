# IT Batch 9 — Round 1: các ca Failed

Kết quả: **173 ca, 161 Passed, 12 Failed**. Log: `IT_B9_Round1.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 025 | Expected results.Count(IsSuccess) to be 1 because đúng 1 request thắng. 200 {"success":true,"data":1306,"message":"Đã lưu phân công."} \| 200 {"success":true,"data":1306,"message":"Đã lưu phân công."}… |
| 032 | Expected (a.MovementType, a.Status, a.Quantity, a.SewingTeamId, a.WorkDate, a.ConfirmedQty) to be equal to { Item1 = "HANDOVER", Item2 = "PENDING", Item3 = 30, Item4 = 17393, Item5 = <2026-11-24>, It… |
| 047 | Expected res.Where(r => !IsSuccess(r)) to contain only items matching ((r.Code == 409) AndAlso (r.ErrorCode == "COMMON_DB_RULE")) because 200 {"success":true,"data":{"workAllocationId":1338,"workDate… |
| 049 | Expected r.Code to be one of {400} because 200 {"success":true,"data":{"workDate":"0001-01-01","rows":[{"workerId":66347,"workerCode":"S0-WK01","workerName":"Công Nhân Một","orderLineId":16834,"order… |
| 069 | Expected IdSet(r, "workAllocationId") {empty} to contain 1288. |
| 080 | Expected results.Count(IsSuccess) to be 1 because đúng 1 request thắng. 200 {"success":true,"data":null,"message":"Đã xác nhận phiếu giao việc."} \| 200 {"success":true,"data":null,"message":"Đã xác n… |
| 082 | Expected JStr(item, "status") to be equivalent to the same string because {"success":true,"data":{"items":[{"workAllocationId":1295,"workDate":"2026-11-24","movementType":"HANDOVER","sewingTeamId":17… |
| 084 | Expected r.Body "{"success":true,"data":[{"sewingTeamId":17598,"teamCode":"T_SEW01","orderLineId":17029,"orderCode":"DH-B9-1-4bce3576b9","productCode":"SP001","color":"Đen","sizeCode":"M","receivedQt… |
| 122 | Expected (LimitAsync()) to be less than or equal to 30, but found 100 (difference of 70). |
| 129 | Expected r.Code to be one of {409, 400} because 200 {"success":true,"data":null,"message":"Đã cập nhật phiếu lỗi."}, but found 200. |
| 151 | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":52,"message":"Đã lưu đợt QC."}, but found 200. |
| 165 | Ca trước Passed nhầm (":17" trùng với id): API trả số liệu chuyền onLine=100, không có số 17 đã may. |
