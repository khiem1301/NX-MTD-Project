# ST Module 2 — Round 2: các ca Failed

Kết quả: **35 ca, 30 Passed, 5 Failed**. Log: `ST_GIO4_B.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 005 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for GetByRole(AriaRole.Dialog, new() { Name… |
| 023 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByRole(AriaRole.Dialog, new() { NameRegex = new Regex("^Chuyển\\ sang\\ tổ\\ khác") }).GetByRole(AriaRole.Button, new(… |
| 025 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for Locator(".ant-message-notice").Filter(n… |
| 027 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for GetByRole(AriaRole.Dialog, new() { Name… |
| 033 | System.TimeoutException : Timeout 15000ms exceeded. =========================== logs =========================== waiting for navigation until "Load" ==================================================… |
