# ST Module 3 — Round 1: các ca Failed

Kết quả: **28 ca, 20 Passed, 8 Failed**. Log: `ST_M1_5_Round3.trx`.

| Ca | Thông báo lỗi |
|---|---|
| 001 | Expected value to be 201, but found 200 (difference of -1). |
| 002 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for Locator(".ant-message-notice").Filter(n… |
| 011 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for GetByRole(AriaRole.Dialog, new() { Name… |
| 013 | Expected string "{"productId":45,"operationName":"ST_AUTO_ cong doan ST_AUTO_CD48173","operationCode":"ST_AUTO_CD48173","stationSequence":1,"skillLevel":3,"standardTimeSec":125,"teamType":"Sewing","i… |
| 014 | System.InvalidOperationException : SAI: CD#1 không báo lỗi pattern (ô tự bỏ ký tự #) \| Thứ tự='0' không báo lỗi \| Thứ tự='32768' không báo lỗi \| Bậc (1-9)='0' không báo lỗi \| Bậc (1-9)='10' không báo… |
| 015 | System.InvalidOperationException : SAI: giá nhập 0.01 không được lưu/hiển thị là 0,01 |
| 016 | System.InvalidOperationException : SAI: không có thông báo công đoạn cuối hiện tại sẽ chuyển |
| 018 | System.InvalidOperationException : SAI: không hiện gợi ý ngày hiệu lực đã qua (pastDateHint) |
