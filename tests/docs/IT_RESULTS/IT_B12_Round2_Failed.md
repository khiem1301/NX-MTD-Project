# IT Batch 12 — Round 2: các ca Failed

Kết quả: **134 ca, 131 Passed, 3 Failed**. Log: `IT_B12_Round2.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 017 | Thực tế 200 "Đã lưu giá trị chốt của đơn hàng."; kỳ vọng 400 \| 409 |
| 059 | Expected (Files("PAYROLL", id)).Select(f => f.IsCurrent).OrderBy(x => x) to be equal to {False, True}, but {True} contains 1 item(s) less. |
| 105 | Expected (Files("ACCOUNTING_PERIOD", period.PeriodId)) {empty} to have an item matching (x.Purpose == "IMPORT_FILE"). |
