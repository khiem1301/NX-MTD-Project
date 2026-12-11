# ST Module 2 — Round 1: các ca Failed

Kết quả: **35 ca, 21 Passed, 14 Failed**. Log: `ST_M1_5_Round3_Unlock2.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 001 | Expected value to be 201, but found 200 (difference of -1). |
| 004 | Expected value to be less than or equal to 20, but found 21 (difference of 1). |
| 005 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for GetByRole(AriaRole.Dialog, new() { Name… |
| 010 | Microsoft.Playwright.PlaywrightException : Locator expected to have count '1' But was: '0' Call log: - - LocatorAssertions.ToHaveCountAsync with timeout 10000ms - - waiting for Locator(".ant-select-d… |
| 012 | Expected value to be between 400 and 499 because ngày nghỉ 10/12/2026 không hợp lệ, payload {"resignDate":"2026-12-10","reason":"ST_AUTO_ ngay khong hop le","rowVer":"AAAAAAABMuY="}, but found 200. |
| 020 | Expected value to be 20, but found 21 (difference of 1). |
| 023 | Expected value to be between 400 and 499 because payload gửi {"employeeIds":[203],"effectiveDate":"2026-01-01","reason":null}, but found 200. |
| 025 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for Locator(".ant-message-notice").Filter(n… |
| 027 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for GetByRole(AriaRole.Dialog, new() { Name… |
| 029 | Expected value to be between 200 and 299 because {"success":false,"errorCode":"GRADE_INVALID","message":"Hôm nay bạn đã đề xuất bậc cho công nhân này."}, but found 409. |
| 030 | Expected value to be between 200 and 299 because {"success":false,"errorCode":"GRADE_INVALID","message":"Hôm nay bạn đã đề xuất bậc cho công nhân này."}, but found 409. |
| 031 | Expected value to be between 200 and 299 because {"success":false,"errorCode":"GRADE_INVALID","message":"Hôm nay bạn đã đặt bậc cho công nhân này."}, but found 409. |
| 033 | System.TimeoutException : Timeout 15000ms exceeded. =========================== logs =========================== waiting for navigation until "Load" ==================================================… |
| 035 | Expected value to be 200 because tạo gợi ý AI: {"success":false,"errorCode":"GRADE_AI_UNAVAILABLE","message":"Chức năng AI gợi ý bậc chưa được cấu hình (thiếu khóa Gemini). Vui lòng liên hệ Admin."},… |
