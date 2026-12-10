# IT Batch 12 — Round 1: các ca Failed

Kết quả: **134 ca, 125 Passed, 9 Failed**. Log: `IT_B12_Round1.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 016 | Expected Code to be less than 500 because mọi lỗi phải xử lý êm, không được 5xx. Body: {"success":false,"errorCode":"COMMON_INTERNAL_ERROR","message":"Lỗi hệ thống. Vui lòng thử lại."}, but found 500. |
| 017 | Thực tế 200 "Đã lưu giá trị chốt của đơn hàng."; kỳ vọng 400 \| 409 |
| 027 | Thực tế 200 "Đã ghi nhận lần thanh toán."; kỳ vọng 400 |
| 057 | Expected Code to be less than 500 because mọi lỗi phải xử lý êm, không được 5xx. Body: {"success":false,"errorCode":"COMMON_INTERNAL_ERROR","message":"Lỗi hệ thống. Vui lòng thử lại."}, but found 500. |
| 058 | Expected Code to be less than 500 because mọi lỗi phải xử lý êm, không được 5xx. Body: {"success":false,"errorCode":"COMMON_INTERNAL_ERROR","message":"Lỗi hệ thống. Vui lòng thử lại."}, but found 500. |
| 059 | Expected (Files("PAYROLL", id)).Select(f => f.IsCurrent).OrderBy(x => x) to be equal to {False, True}, but {True} contains 1 item(s) less. |
| 077 | Expected logs to contain 1 item(s) because vòng 0: đúng 1 dòng AuditLog approve, but found 2: { NX_MTD.Domain.Entities.AuditLog { Action = "APPROVE", AuditLogId = 12690L, ChangedAt = <2026-11-24 08:0… |
| 105 | Expected (Files("ACCOUNTING_PERIOD", period.PeriodId)) {empty} to have an item matching (x.Purpose == "IMPORT_FILE"). |
| 031 | Chập chờn: có lần 2×200, ghi trùng thanh toán (đã khóa Failed). |
