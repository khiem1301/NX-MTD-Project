# IT Batch 3 — Round 1: các ca Failed

> **Cập nhật sau chốt triage:** các ca Giỏ 2 trong bảng dưới đã chuyển Passed trong file `.json` và Excel (trừ ca còn Failed ở đó). Bảng giữ làm lịch sử lần chạy gốc.

Kết quả: **156 ca, 116 Passed, 40 Failed**. Log: `IT_B3_Round1.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 015 | Expected r.Code to be 200 because 404 , but found 404 (difference of 204). |
| 021 | Expected big.Code to be 200 because 400 {"success":false,"errorCode":"COMMON_VALIDATION","message":"Dữ liệu không hợp lệ.","errors":{"pageSize":["Số dòng mỗi trang phải từ 1 đến 100."]}}, but found 4… |
| 022 | Expected a to be in ascending order, but found {6912, 6911, 6910, 5, 4, 3, 2, 1} where item at index 0 is in wrong order. |
| 026 | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"PRODUCT_SPEC_INVALID","message":"Nhóm bìa 1, màu Đen: các chi tiết dùng vải khác nhau. Một bìa chỉ trải trên một vải: chuyển màu Đe… |
| 028 | Expected r.Code to be one of {200, 409}, but found 400. |
| 035 | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"PRODUCT_SPEC_INVALID","message":"Chi tiết cắt \"Thân trước\" màu Đen khai hơn một vải. Mỗi chi tiết cắt chỉ một vải: tách vải lót, … |
| 045 | Did not expect r.Body "{"success":false,"errorCode":"COMMON_DB_RULE","message":"it-b3 fault injection"}" to contain any of the strings: {"it-b3 fault"}. |
| 049 | Expected B1Json.Str(FindBy(r.Data, "productCode", "SP400")!.Value, "action") to be one of {"New", "Pending"}, but found "Error". |
| 050 | Expected B1Json.Str(FindBy(r.Data, "materialCode", "V-9999", skip: B1Json.Prop(r.Data, "missingMaterials")!.Value)!.Value, "action") to be the same string, but they differ at index 0: ↓ (actual) "New… |
| 052 | Expected B1Json.Str(B1Json.Prop(r.Data, "orderMarkers")!.Value.EnumerateArray().Single(), "action") to be "New" with a length of 3, but "Error" has a length of 5, differs near "Err" (index 0). |
| 053 | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"SPEC_IMPORT_INVALID","message":"File không có thay đổi nào hợp lệ để nhập."}, but found 400 (difference of 200). |
| 057 | Expected r.Code to be one of {400} because 200 {"success":true,"data":{"components":0,"norms":0,"markerGroups":0,"orderMarkers":1,"removed":0},"message":"Đã nhập: 0 thành phần, 0 dòng định mức, 0 nhó… |
| 058 | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":{"components":0,"norms":0,"markerGroups":0,"orderMarkers":1,"removed":0},"message":"Đã nhập: 0 thành phần, 0 dòng định mức, … |
| 059 | Expected r.Code to be one of {400, 404} because 409 {"success":false,"errorCode":"ORDER_MARKER_INVALID","message":"Mã hàng không có trong đơn hàng."}, but found 409. |
| 060 | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"SPEC_IMPORT_INVALID","message":"File không có thay đổi nào hợp lệ để nhập."}, but found 400 (difference of 200). |
| 061 | Expected r.Code to be 400 because 200 {"success":true,"data":{"components":0,"norms":0,"markerGroups":0,"orderMarkers":1,"removed":0},"message":"Đã nhập: 0 thành phần, 0 dòng định mức, 0 nhóm bìa, 1 … |
| 062 | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"SPEC_IMPORT_INVALID","message":"Màu Đen: chi tiết cắt \"Cổ\" chưa nằm trong nhóm bìa nào của màu này."}, but found 400 (difference … |
| 063 | Expected B1Json.Int(r.Data, "removed") to be 2, but found 1. |
| 064 | Expected r.Code to be one of {400} because 200 {"success":true,"data":{"components":1,"norms":0,"markerGroups":0,"orderMarkers":0,"removed":0},"message":"Đã nhập: 1 thành phần, 0 dòng định mức, 0 nhó… |
| 074 | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":4429,"message":"Đã lưu."}, but found 200. |
| 075 | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":null,"message":"Đã lưu."}, but found 200. |
| 077 | Expected off.Code to be 200 because 409 {"success":false,"errorCode":"OPERATION_FINAL_STEP_REQUIRED","message":"Không ngừng dùng được: đây là công đoạn may cuối đang dùng duy nhất của mã hàng. Hãy ch… |
| 084 | Expected Code to be less than 500 because mọi lỗi phải xử lý êm, không được 5xx. Body: {"success":false,"errorCode":"COMMON_INTERNAL_ERROR","message":"Lỗi hệ thống. Vui lòng thử lại."}, but found 500. |
| 087 | Expected r.Code to be one of {400} because 409 {"success":false,"errorCode":"PRODUCT_NOT_ACTIVE","message":"Mã hàng SP003 đã ngừng sản xuất."}, but found 409. |
| 089 | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"OPERATION_INVALID","message":"Công đoạn chỉ gắn chi tiết vải (PANEL) của đúng mã hàng; phụ liệu không gắn công đoạn."}, but found 4… |
| 092 | Expected r.Code to be one of {400, 404} because 409 {"success":false,"errorCode":"OPERATION_IMPORT_ONLY_FIELDS","message":"Mã công đoạn, thứ tự, bậc và thời gian chuẩn chỉ đổi được bằng nhập Excel."}… |
| 094 | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":null,"message":"Đã lưu."}, but found 200. |
| 098 | Expected r.Code to be one of {400} because 404 {"success":false,"errorCode":"COMMON_NOT_FOUND","message":"Không tìm thấy dữ liệu hoặc bạn không có quyền xem."}, but found 404. |
| 106 | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"OPERATION_INVALID","message":"Nhập giá tổng của toàn bộ công đoạn."}, but found 400 (difference of 200). |
| 107 | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"OPERATION_INVALID","message":"Nhập giá tổng của toàn bộ công đoạn."}, but found 400 (difference of 200). |
| 108 | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"OPERATION_INVALID","message":"Nhập giá tổng của toàn bộ công đoạn."}, but found 400 (difference of 200). |
| 115 | Did not expect r.Body "{"success":false,"errorCode":"COMMON_DB_RULE","message":"it-b3 fault injection"}" to contain any of the strings: {"it-b3 fault"}. |
| 130 | Expected r.Code to be one of {400, 404} because 409 {"success":false,"errorCode":"OPERATION_INVALID","message":"Công đoạn và nhóm phải cùng mã hàng."}, but found 409. |
| 131 | Expected dup.Code to be 200 because 400 {"success":false,"errorCode":"COMMON_VALIDATION","message":"Dữ liệu không hợp lệ.","errors":{"operationIds":["Công đoạn bị chọn trùng."]}}, but found 400 (diff… |
| 165 | Expected pending.Items().Select(i => B1Json.Int(i, "pieceRateId")!.Value) to be a collection with 2 item(s), but {4081, 4078, 11, 10} contains 2 item(s) more than {4078, 4081}. With configuration: - … |
| 167 | Expected op2.GetRawText() "{"operationId":3859,"productId":6572,"productCode":"SP001","operationCode":"CD02","operationName":"Công đoạn CD02","stationSequence":2,"skillLevel":null,"standardTimeSec":n… |
| 169 | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":{"components":0,"norms":0,"markerGroups":0,"orderMarkers":1,"removed":0},"message":"Đã nhập: 0 thành phần, 0 dòng định mức, … |
| 179 | Expected HasProblem(r) to be True because {"success":true,"data":{"sheetName":"May","sheetNames":["May"],"productText":null,"newCount":2,"updateCount":0,"unchangedCount":0,"errorCount":1,"productHasF… |
| 186 | Expected r.Code to be 400 because 200 {"success":true,"data":{"created":3,"updated":0,"unchanged":0,"rateCreated":3,"rateUpdated":0,"rateUnchanged":0,"rateSkipped":0,"removed":0},"message":"Đã nhập c… |
| 192 | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"COMMON_VALIDATION","message":"Dữ liệu không hợp lệ.","errors":{"factors":["Bậc phải đánh số liên tiếp từ 1, mỗi bậc một hệ số."]}},… |
