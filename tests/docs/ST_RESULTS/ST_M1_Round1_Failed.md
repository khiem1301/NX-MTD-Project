# ST Module 1 — Round 1: các ca Failed

Kết quả: **27 ca, 24 Passed, 3 Failed**. Log: `ST_M1_5_Round3.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 002 | System.TimeoutException : Timeout 30000ms exceeded while waiting for event "Response" ---- System.TimeoutException : Timeout 30000ms exceeded while waiting for event "Response" |
| 007 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for Locator(".ant-alert-error") |
| 027 | System.TimeoutException : Timeout 30000ms exceeded. =========================== logs =========================== waiting for navigation until "Load" ==================================================… |
