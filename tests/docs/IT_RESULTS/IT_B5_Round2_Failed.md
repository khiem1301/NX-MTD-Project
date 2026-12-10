# IT Batch 5 — Round 2: các ca Failed

Kết quả: **173 ca, 168 Passed, 5 Failed**. Log: `IT_B5_Round2.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 013 | Expected upper.Code to be 200 because 404 , but found 404 (difference of 204). |
| 050 | Microsoft.EntityFrameworkCore.DbUpdateException : An error occurred while saving the entity changes. See the inner exception for details. ---- Microsoft.Data.SqlClient.SqlException : The INSERT state… |
| 057 | Expected codes to be in ascending order because xyz, but found {"PO-DEMO-007", "PO-DEMO-006", "PO-DEMO-005", "PO-DEMO-004", "PO-DEMO-003", "PO-DEMO-002", "PO-DEMO-001", "PO-B5-06", "PO-B5-05", "PO-B5… |
| 089 | Expected payments to contain 1 item(s), but found 0: {empty}. |
| 112 | Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException : The database operation was expected to affect 1 row(s), but actually affected 0 row(s); data may have been modified or deleted since entit… |
