# ST Module 11 — Round 2: các ca Failed

Kết quả: **18 ca, 10 Passed, 8 Failed**. Log: `ST_GIO4_B.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 002 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for GetByRole(AriaRole.Dialog).Filter(new()… |
| 003 | System.InvalidOperationException : SAI: 0,09 không bị báo lỗi / Lưu không disabled \| 9999,1 không bị báo lỗi / Lưu không disabled |
| 006 | System.InvalidOperationException : SAI: thiếu toast 'Đã ghi chuyến, chờ kết thúc chuyến.' |
| 008 | System.InvalidOperationException : SAI: Admin không thấy xe 'Rảnh' |
| 009 | System.InvalidOperationException : SAI: ảnh thứ 6 không bị chặn |
| 012 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for Locator(".ant-message-notice, .ant-noti… |
| 013 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByRole(AriaRole.Dialog).Filter(new() { HasText = "Ghi chuyến mới" }).Last.GetByLabel("Ngày") - - locator resolved to <… |
| 018 | System.InvalidOperationException : SAI: Admin không thấy xe 'Rảnh' không reload |
