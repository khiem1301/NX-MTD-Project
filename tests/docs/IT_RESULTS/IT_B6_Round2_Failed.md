# IT Batch 6 — Round 2: các ca Failed

Kết quả: **134 ca, 127 Passed, 7 Failed**. Log: `IT_B6_Round2.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 045 | Expected a value. |
| 073 | Expected sd.ResultNote to be "NCC giao bù", but found <null>. |
| 087 | Expected a <Microsoft.EntityFrameworkCore.DbUpdateException> to be thrown because UX_Request_Receipt: mỗi phiếu nhập gốc tối đa 1 yêu cầu thiếu giao, but no exception was thrown. |
| 088 | System.InvalidOperationException : Sequence contains no matching element |
| 109 | Expected old.IsCurrent to be False, but found True. |
| 119 | Expected rows.Count(a => a.IsCurrent) to be 1 because vòng 0: đúng 1 ảnh hiện hành, but found 3. |
| 125 | Expected (CurrentAttAsync(up.MaterialReceiptId)).Count(a => a.IsCurrent) to be 1, but found 3. |
