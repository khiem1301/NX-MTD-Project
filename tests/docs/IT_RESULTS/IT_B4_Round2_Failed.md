# IT Batch 4 — Round 2: các ca Failed

Kết quả: **198 ca, 187 Passed, 11 Failed**. Log: `IT_B4_Round2.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 017 | Expected code to match regex "^DH-\d+$", but "DH2611-002" does not match. |
| 034 | Expected r.Code to be one of {400, 404} because 409 {"success":false,"errorCode":"COMMON_NOT_FOUND","message":"Khách hàng không tồn tại."}, but found 409. |
| 040 | Expected r.Code to be one of {404, 400} because 409 {"success":false,"errorCode":"PRODUCT_NOT_ACTIVE","message":"Mã hàng #1038353 đã ngừng sản xuất."}, but found 409. |
| 067 | Expected ascIds to be in ascending order, but found {38292, 38291, 38290, 38289, 38288} where item at index 0 is in wrong order. |
| 071 | Expected ids {38192, 38193, 38195} to not contain {38192, 38194, 38195, 38196}, but found {38192, 38195}. |
| 123 | Expected B1Json.Bool(r.Data, "canImport") to be True, but found False. |
| 125 | Expected keep.Code to be 200 because 400 {"success":false,"errorCode":"SPEC_IMPORT_INVALID","message":"File không có thay đổi nào hợp lệ để nhập."}, but found 400 (difference of 200). |
| 150 | Expected (DsdAsync(D.Od1.OrderId)) to contain only items matching (Convert(x.SeqNo, Int32) >= 1), but the collection is empty. |
| 155 | Expected B1Json.Prop(r.Data, "rows")!.Value.EnumerateArray().Select(x => B1Json.Str(x, "action")) to contain only items matching B4OrderMaterialTests.Actions.Contains(a), but {"Error", "Error", "Erro… |
| 158 | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"ORDER_MATERIAL_IMPORT_INVALID","message":"File còn dòng lỗi nên chưa lưu gì. Dòng 4: Mã NVL \"V-KATE-TR\" không có trong danh mục N… |
| 162 | Expected B1Json.Prop(preview.Data, "blocked")!.Value.EnumerateArray().Select(x => x.GetString()) {empty} to contain "V-0001". |
