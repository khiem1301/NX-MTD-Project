using System.Diagnostics;
using Microsoft.Playwright;

namespace System.Tests.NFR.Group1;

/// <summary>TC-PERF-001, 004: thời gian tải trang (Playwright). Chạy với ST_BASE_URL = URL UI (http://localhost:5173).</summary>
[Collection("NFR_G1")]
public sealed class G1UiTests : NfrBrowserTest
{
    private const int Runs = 3;

    /// <summary>1 lượt làm nóng + 3 lượt đo (không tính đăng nhập: phiên dùng lại từ storage state).</summary>
    private async Task<double[]> MeasureAsync(IPage page, string url, Func<Task> dataVisible)
    {
        await GotoAndWaitAsync(page, url); // warm-up
        await dataVisible();
        var t = new double[Runs];
        for (var i = 0; i < Runs; i++)
        {
            await page.GotoAsync("about:blank");
            var w = Stopwatch.StartNew();
            await page.GotoAsync(url, new() { WaitUntil = WaitUntilState.DOMContentLoaded });
            await WaitForReadyAsync(page);
            await dataVisible();
            t[i] = w.Elapsed.TotalMilliseconds;
        }
        return t;
    }

    private static string Fmt(double[] t) => $"{t.Average() / 1000:0.00} s (avg {t.Length} runs; {string.Join(", ", t.Select(x => (x / 1000).ToString("0.00")))})";

    [Fact]
    public async Task NFR_G1_001_HomePages()
    {
        const string tc = "TC-PERF-001";
        var parts = new List<string>(); var notes = new List<string>(); var pass = true;
        foreach (var (role, label) in new[] { ("Admin", "Admin"), ("Manager", "Manager"), ("Worker", "Worker") })
        {
            var page = await NewPageAsRoleAsync(role);
            page.SetDefaultTimeout(30000);
            var t = await MeasureAsync(page, "/", () => Assertions.Expect(page.Locator(".app-page").First).ToBeVisibleAsync());
            var avg = t.Average();
            pass &= avg < 2000;
            parts.Add($"{label} {Fmt(t)[..Fmt(t).IndexOf(" (")]}");
            notes.Add($"{label}: {Fmt(t)}");
        }
        Nfr.WriteMetric(new NfrMetric("NFR_G1_001", 1, 0, 0, 0, 0, 0, 3, 0, string.Join(" | ", notes)));
        G1Rec.Write(tc, string.Join("; ", parts) + " (avg 3 runs)", pass,
            $"Đo từ goto đến khi khung trang hiện, hết spinner/skeleton và mạng yên 100 ms; 1 lượt warm-up + 3 lượt, lấy trung bình; không tính login. {string.Join(" | ", notes)}. Viewport 1366×768, môi trường theo ST_BASE_URL.",
            "Trang chủ tải ≥ 2 s");
        Assert.True(pass, string.Join(" | ", notes));
    }

    [Fact]
    public async Task NFR_G1_004_LargeListScreens()
    {
        const string tc = "TC-PERF-004";
        (string Role, string Label, string Url)[] screens =
        [
            ("Manager", "Đơn hàng", "/manager/orders"),
            ("Accountant", "Bảng công", "/attendance"),
            ("WarehouseKeeper", "Kho NVL", "/warehouse/inventories"),
        ];
        var parts = new List<string>(); var notes = new List<string>(); var pass = true;
        foreach (var (role, label, url) in screens)
        {
            var page = await NewPageAsRoleAsync(role);
            page.SetDefaultTimeout(30000);
            var dataRow = page.GetByRole(AriaRole.Row).Filter(new() { Has = page.GetByRole(AriaRole.Cell) }).First;
            var t = await MeasureAsync(page, url, async () => await Assertions.Expect(dataRow).ToBeVisibleAsync());
            var rows = await page.GetByRole(AriaRole.Row).Filter(new() { Has = page.GetByRole(AriaRole.Cell) }).CountAsync();
            var avg = t.Average();
            pass &= avg < 2000;
            var next = page.GetByTitle("2", new() { Exact = true });
            var p2 = "chỉ có 1 trang (dữ liệu < 20 dòng) — không đo được chuyển trang 2";
            if (await next.CountAsync() > 0)
            {
                var w = Stopwatch.StartNew();
                await next.First.ClickAsync();
                await WaitForReadyAsync(page);
                await Assertions.Expect(dataRow).ToBeVisibleAsync();
                p2 = $"chuyển trang 2 = {w.Elapsed.TotalSeconds:0.00} s";
            }
            parts.Add($"{label} {avg / 1000:0.00} s");
            notes.Add($"{label} ({url}, {rows} dòng hiển thị): {Fmt(t)}; {p2}");
        }
        Nfr.WriteMetric(new NfrMetric("NFR_G1_004", 1, 0, 0, 0, 0, 0, 3, 0, string.Join(" | ", notes)));
        G1Rec.Write(tc, string.Join("; ", parts) + " (avg 3 runs)", pass,
            $"{string.Join(" | ", notes)}. Dữ liệu hiện có ít hơn spec (≥ 1.000 bản ghi/màn): kết quả chỉ phản ánh khối lượng thực tế trên môi trường đo.",
            "Màn danh sách tải ≥ 2 s");
        Assert.True(pass, string.Join(" | ", notes));
    }
}

internal static class G1Rec
{
    public static void Write(string tc, string actual, bool pass, string notes, string defect) =>
        PerfLog.Write(new PerfRow(tc, actual, pass ? "Pass" : "Fail", notes, pass ? "" : defect));
}
