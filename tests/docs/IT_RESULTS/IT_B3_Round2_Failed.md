# IT Batch 3 — Round 2: các ca Failed

Kết quả: **156 ca, 141 Passed, 15 Failed**. Log: `IT_B3_Round2.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 015 | Expected r.Code to be 200 because 404 , but found 404 (difference of 204). |
| 022 | Expected a to be in ascending order, but found {30680, 30679, 30678, 5, 4, 3, 2, 1} where item at index 0 is in wrong order. |
| 049 | Expected B1Json.Str(FindBy(r.Data, "productCode", "SP400")!.Value, "action") to be one of {"New", "Pending"}, but found "Error". |
| 050 | Expected B1Json.Str(FindBy(r.Data, "materialCode", "V-9999", skip: B1Json.Prop(r.Data, "missingMaterials")!.Value)!.Value, "action") to be the same string, but they differ at index 0: ↓ (actual) "New… |
| 052 | Expected B1Json.Str(B1Json.Prop(r.Data, "orderMarkers")!.Value.EnumerateArray().Single(), "action") to be "New" with a length of 3, but "Error" has a length of 5, differs near "Err" (index 0). |
| 053 | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"SPEC_IMPORT_INVALID","message":"File còn dòng lỗi nên chưa lưu gì. Dòng 1: Nhóm bìa 2 chưa khai ở mã hàng (bảng Nhóm bìa)."}, but f… |
| 060 | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"SPEC_IMPORT_INVALID","message":"File không có thay đổi nào hợp lệ để nhập."}, but found 400 (difference of 200). |
| 063 | Expected B1Json.Int(r.Data, "removed") to be 2, but found 1. |
| 074 | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":12773,"message":"Đã lưu."}, but found 200. |
| 075 | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":null,"message":"Đã lưu."}, but found 200. |
| 107 | Expected r.Code to be 200 because 500 {"success":false,"errorCode":"COMMON_INTERNAL_ERROR","message":"Lỗi hệ thống. Vui lòng thử lại."}, but found 500 (difference of 300). |
| 165 | Expected pending.Items().Select(i => B1Json.Int(i, "pieceRateId")!.Value) to be a collection with 2 item(s), but {11175, 11172, 11, 10} contains 2 item(s) more than {11172, 11175}. With configuration… |
| 167 | Expected op2.GetRawText() "{"operationId":13444,"productId":30849,"productCode":"SP001","operationCode":"CD02","operationName":"Công đoạn CD02","stationSequence":2,"skillLevel":null,"standardTimeSec"… |
| 169 | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":13468,"message":"Đã lưu."}, but found 200. |
| 179 | Expected HasProblem(r) to be True because {"success":true,"data":{"sheetName":"May","sheetNames":["May"],"productText":null,"newCount":2,"updateCount":0,"unchangedCount":0,"errorCount":1,"productHasF… |
