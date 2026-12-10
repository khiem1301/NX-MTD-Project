# IT Batch 11 — Round 1: các ca Failed

Kết quả: **170 ca, 156 Passed, 14 Failed**. Log: `IT_B11_Round1.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 019 | Thực tế 200 "Đã lưu."; kỳ vọng 400 \| 409:COMMON_DUPLICATE |
| 020 | Expected Code to be less than 500 because mọi lỗi phải xử lý êm, không được 5xx. Body: {"success":false,"errorCode":"COMMON_INTERNAL_ERROR","message":"Lỗi hệ thống. Vui lòng thử lại."}, but found 500. |
| 025 | Expected r.Items() to contain only items matching (Str(e, "status") == "SUCCEEDED"), but {{"syncSessionId":173,"source":"RjSync","startedAt":"2026-11-24T07:55:00+07:00","finishedAt":"2026-11-24T07:56… |
| 040 | Expected (ReqRow(r7.RequestId)).Status to be the same string, but they differ at index 0: ↓ (actual) "APPROVED" "COMPLETED" ↑ (expected). |
| 044 | Expected r.Code to be 200 because 500 {"success":false,"errorCode":"COMMON_INTERNAL_ERROR","message":"Lỗi hệ thống. Vui lòng thử lại."}, but found 500 (difference of 300). |
| 046 | Thực tế 200 "Đã lưu."; kỳ vọng 400 |
| 057 | Expected logs.Select(x => x.AttendanceCode) to be a collection with 2 item(s), but {1001, 1002, 1003} contains 1 item(s) more than {1001, 1003}. With configuration: - Use declared types and members -… |
| 065 | Không tạo được tiền đề tl_nt (tổ trưởng chưa gán tổ), DB chặn: Tổ trưởng / tổ phó phải thuộc một tổ cắt hoặc tổ may. |
| 087 | Expected members.Select(e => JInt(e, "employeeId")) {empty} to contain {92659, 92668}, but could not find {92659, 92668}. |
| 091 | Thực tế 200 "Đã lưu."; kỳ vọng 400 \| 409 |
| 096 | Không tạo được tiền đề tl_nt (tổ trưởng chưa gán tổ), DB chặn: Tổ trưởng / tổ phó phải thuộc một tổ cắt hoặc tổ may. |
| 101 | Expected res.Count(IsSuccess) to be greater than or equal to 1 because 400 {"success":false,"errorCode":"MEAL_NO_ATTENDANCE","message":"Chưa có chấm công hôm nay nên chưa có suất ăn. Chỉ người đã quẹ… |
| 109 | Expected (AuditedAfter(audit)) to be True, but found False. |
| 050 | Chập chờn khi chạy đồng thời (đã khóa Failed). |
