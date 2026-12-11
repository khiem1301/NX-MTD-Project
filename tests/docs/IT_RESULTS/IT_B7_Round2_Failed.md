# IT Batch 7 — Round 2: các ca Failed

Kết quả: **133 ca, 123 Passed, 10 Failed**. Log: `IT_B7_Round2.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 027 | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":{"workOrderId":5083,"workOrderCode":"LC-20261124-001","orderId":55650,"orderCode":"DH-B7-02","productId":36516,"productCode"… |
| 033 | Expected created to contain only items matching (w.DueDate.Year > 1), but the collection is empty. |
| 038 | Expected r.Code to be one of {400} because 200 {"success":true,"data":{"workOrderId":5270,"workOrderCode":"LC-20261124-001","orderId":55855,"orderCode":"DH-0001","productId":36606,"productCode":"SP00… |
| 042 | Expected results.Count(IsSuccess) to be 1 because đúng 1 request thắng. 200 {"success":true,"data":{"workOrderId":4421,"workOrderCode":"LC-20261124-002","orderId":54919,"orderCode":"DH-C7-075912ed53"… |
| 066 | Expected item.ValueKind not to be JsonValueKind.Undefined {value: 0} because vải MA1 phải có nhu cầu theo màu Đen / size M, but it is. |
| 070 | Expected asc.Items().Select(i => B1Json.Int(i, "workOrderId")).Reverse() to be equal to {5406, 5405, 5404, 5403, 5402, 5401, 8, 7, 6, 5, 4, 3, 2, 1}, but {1, 2, 3, 4, 5, 6, 7, 8, 5401, 5402, 5403, 54… |
| 078 | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":{"cuttingLayId":2150,"workOrderId":4722,"workOrderCode":"LC-B7-02","workDate":"2026-11-24","shiftCode":"MORNING","laySequenc… |
| 110 | Expected B1Json.Str(r.Data, "confirmedByName") to be "Thủ Kho Một", but found <null>. |
| 127 | Expected (ViewAsync(K.Wol3.WorkOrderLineId)) to be equal to { Item1 = 40, Item2 = 40 }, but found { Item1 = 40, Item2 = 10 }. |
| 133 | Expected results.Count(IsSuccess) to be 1 because đúng 1 request thắng. 200 {"success":true,"data":{"workOrderId":4526,"workOrderCode":"LC-20261124-002","orderId":55005,"orderCode":"DH-C7-758d428d20"… |
