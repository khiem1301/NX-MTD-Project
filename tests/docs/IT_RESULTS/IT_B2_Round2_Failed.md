# IT Batch 2 — Round 2: các ca Failed

Kết quả: **222 ca, 213 Passed, 9 Failed**. Log: `IT_B2_Round2.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 020 | Expected r.Data.ValueKind to be JsonValueKind.Object {value: 1}, but found JsonValueKind.Number {value: 4}. |
| 070 | Expected rows to contain 1 item(s) because AuditLogs +1, but found 0: {empty}. |
| 093 | Expected rows to contain 1 item(s) because AuditLogs +1, but found 0: {empty}. |
| 100 | Expected rows to contain 1 item(s) because AuditLogs +1, but found 0: {empty}. |
| 103 | Expected rows to contain 1 item(s) because AuditLogs +1, but found 0: {empty}. |
| 115 | Microsoft.EntityFrameworkCore.DbUpdateException : An error occurred while saving the entity changes. See the inner exception for details. ---- Microsoft.Data.SqlClient.SqlException : The INSERT state… |
| 167 | Expected B1Json.Int(r.Data, "removed") to be 2, but found 1. |
| 170 | Expected (notes is { ValueKind: JsonValueKind.Array } n && n.GetArrayLength() > 0 \|\| r.Body.Contains("bỏ qua", StringComparison.OrdinalIgnoreCase)) to be True because phải có ghi chú bảng bìa của đơn… |
| 205 | Expected PoIds(r) {31946, 31944, 31943} to not contain 31946. |
