# IT Batch 1 — Round 2: các ca Failed

Kết quả: **220 ca, 217 Passed, 3 Failed**. Log: `IT_B1_Round2.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 075 | Expected rows to contain 1 item(s) because AuditLogs +1, but found 2: { NX_MTD.Domain.Entities.AuditLog { Action = "UPDATE", AuditLogId = 14721L, ChangedAt = <2026-12-08 12:36:18>, ChangedBy = 187777… |
| 089 | Expected (account is null \|\| account.Value.ValueKind == System.Text.Json.JsonValueKind.Null) to be True because Manager nhận Account = null. Body: {"success":true,"data":{"employeeId":186860,"employe… |
| 208 | Expected history.GetArrayLength() to be 4 because History[] gồm 4 mục mới, but found 1. |
