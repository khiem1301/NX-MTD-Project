using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Playwright;

namespace System.Tests;

/// <summary>Nền System Test E2E: cấu hình, cache phiên theo Role, helper chuẩn, chụp ảnh khi Failed.</summary>
public abstract class BaseSystemTest : IAsyncLifetime
{
    // Một Playwright + một Browser cho cả tiến trình test; mỗi ca chỉ tạo BrowserContext mới.
    // Không dùng PageTest vì nó đóng/mở lại browser sau mỗi ca Failed.
    private static readonly SemaphoreSlim BrowserLock = new(1, 1);
    private static IPlaywright? _playwright;
    private static IBrowser? _browser;

    public IPlaywright Playwright { get; private set; } = null!;
    public IBrowser Browser { get; private set; } = null!;
    public IBrowserContext Context { get; private set; } = null!;
    public IPage Page { get; private set; } = null!;

    public static ILocatorAssertions Expect(ILocator locator) => Assertions.Expect(locator);
    public static IPageAssertions Expect(IPage page) => Assertions.Expect(page);
    public static IAPIResponseAssertions Expect(IAPIResponse response) => Assertions.Expect(response);

    private static async Task<(IPlaywright, IBrowser)> SharedBrowserAsync()
    {
        await BrowserLock.WaitAsync();
        try
        {
            _playwright ??= await Microsoft.Playwright.Playwright.CreateAsync();
            if (_browser is not { IsConnected: true })
            {
                var headed = Environment.GetEnvironmentVariable("HEADED") == "1";
                var name = Environment.GetEnvironmentVariable("BROWSER");
                _browser = await _playwright[string.IsNullOrEmpty(name) ? "chromium" : name.ToLowerInvariant()]
                    .LaunchAsync(new() { Headless = !headed });
            }
            return (_playwright, _browser);
        }
        finally { BrowserLock.Release(); }
    }

    /// <summary>Chặn ảnh/font/media để tải trang nhanh hơn. Lớp đo hiệu năng ghi đè thành false.</summary>
    protected virtual bool BlockAssets => true;

    /// <summary>Ca kiểm tra hiển thị ảnh bật true ở đầu ca.</summary>
    protected bool AllowImages { get; set; }

    private static readonly IConfiguration Config = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.SystemTest.json", optional: false)
        .AddJsonFile("appsettings.SystemTest.local.json", optional: true)
        .AddEnvironmentVariables()
        .Build();

    public static readonly string BaseUrl =
        (Environment.GetEnvironmentVariable("ST_BASE_URL") ?? Config["BaseUrl"] ?? "http://localhost:5000").TrimEnd('/');

    // Server dùng chung phản hồi chậm hơn máy dev: nới thời gian chờ mặc định của Expect (không đổi giá trị kỳ vọng)
    static BaseSystemTest() => Assertions.SetDefaultExpectTimeout(10_000);

    private static readonly string AuthDir = Path.Combine(AppContext.BaseDirectory, ".auth");
    private static readonly SemaphoreSlim LoginLock = new(1, 1);

    /// <summary>Mã ca (ST_M1_001...) để đặt tên ảnh lỗi; lấy từ tên hàm test nếu không gán thủ công.</summary>
    protected string CaseId { get; set; } = "";

    // xUnit v2 không lộ kết quả test cho Dispose: ghi nhận lỗi Assert/Playwright bằng FirstChanceException (theo luồng async của ca).
    private sealed class FailureFlag { public volatile bool Failed; }
    private static readonly AsyncLocal<FailureFlag?> Flag = new();
    private static bool _hooked;

    protected BaseSystemTest()
    {
        var flag = new FailureFlag();
        Flag.Value = flag;
        if (_hooked) return;
        _hooked = true;
        AppDomain.CurrentDomain.FirstChanceException += (_, e) =>
        {
            var n = e.Exception.GetType().Name;
            if (e.Exception is PlaywrightException || e.Exception is TimeoutException || e.Exception.Message.StartsWith("SAI: ") || n.Contains("Assert") || n.EndsWith("XunitException") || n.EndsWith("EqualException") || n.EndsWith("TrueException"))
            {
                var f = Flag.Value;
                if (f is not null) f.Failed = true;
            }
        };
    }

    private string MethodName => GetType().GetMethods().FirstOrDefault(m => m.GetCustomAttributes(typeof(FactAttribute), true).Length > 0)?.Name ?? "unknown";

    public virtual BrowserNewContextOptions ContextOptions() => new()
    {
        ReducedMotion = ReducedMotion.Reduce,
        BaseURL = BaseUrl,
        IgnoreHTTPSErrors = true,
        Locale = "vi-VN",
        ViewportSize = new ViewportSize { Width = 1366, Height = 768 },
    };

    public static (string Username, string Password) GetAccount(string role)
    {
        var sec = Config.GetSection($"Accounts:{role}");
        var u = sec["Username"]; var p = sec["Password"];
        if (string.IsNullOrEmpty(u) || string.IsNullOrEmpty(p))
            throw new InvalidOperationException($"Thiếu tài khoản Role '{role}' trong appsettings.SystemTest.json.");
        // Tài khoản bị buộc đổi mật khẩu tạm ở lần đăng nhập đầu: mật khẩu mới được lưu cạnh bin để các lần sau dùng lại
        var saved = Path.Combine(AppContext.BaseDirectory, ".auth-pw", role);
        if (File.Exists(saved)) p = File.ReadAllText(saved).Trim();
        return (u, p);
    }

    public static void InvalidateRole(string role)
    {
        try { File.Delete(StatePath(role)); } catch { }
    }

    private static string StatePath(string role) => Path.Combine(AuthDir, $"{role}.json");

    /// <summary>Luồng SSE của MainLayout giữ request mở mãi nên NetworkIdle không bao giờ đạt: mặc định trả 204. Ca kiểm tra cập nhật thời gian thực ghi đè thành false.</summary>
    protected virtual bool BlockRealtime => true;

    // Đếm XHR/fetch đang chạy trong trang (bỏ luồng SSE) để WaitForReadyAsync không phải chờ NetworkIdle
    private const string RequestTracker = """
        (() => {
          const s = window.__st = { pending: 0, last: performance.now() };
          const begin = () => { s.pending++; s.last = performance.now(); };
          const end = () => { s.pending--; s.last = performance.now(); };
          const send = XMLHttpRequest.prototype.send;
          XMLHttpRequest.prototype.send = function (...a) {
            begin(); this.addEventListener('loadend', end, { once: true }); return send.apply(this, a);
          };
          const f = window.fetch;
          window.fetch = (input, init) => {
            if (String(input?.url ?? input).includes('/realtime/')) return f(input, init);
            begin(); return f(input, init).finally(end);
          };
        })();
        """;

    private async Task<IBrowserContext> PrepareContextAsync(IBrowserContext ctx)
    {
        await ctx.AddInitScriptAsync(RequestTracker);
        if (BlockAssets)
        {
            // Đăng ký trước route SSE: route đăng ký sau được ưu tiên
            await ctx.RouteAsync("**/*", r => r.Request.ResourceType switch
            {
                "font" or "media" => r.AbortAsync(),
                "image" when !AllowImages => r.AbortAsync(),
                _ => r.FallbackAsync(),
            });
        }
        if (BlockRealtime)
            await ctx.RouteAsync("**/api/v1/common/realtime/stream", r => r.FulfillAsync(new() { Status = 204 }));
        return ctx;
    }

    public virtual async Task InitializeAsync()
    {
        (Playwright, Browser) = await SharedBrowserAsync();
        Context = await PrepareContextAsync(await Browser.NewContextAsync(ContextOptions()));
        Page = await Context.NewPageAsync();
    }

    /// <summary>Đăng nhập một lần cho mỗi Role, lưu StorageState vào .auth/ để dùng lại.</summary>
    private async Task EnsureStorageStateAsync(string role)
    {
        var path = StatePath(role);
        if (File.Exists(path)) return;
        await LoginLock.WaitAsync();
        try
        {
            if (File.Exists(path)) return;
            Directory.CreateDirectory(AuthDir);
            var (user, pass) = GetAccount(role);
            await using var ctx = await PrepareContextAsync(await Browser.NewContextAsync(ContextOptions()));
            var page = await ctx.NewPageAsync();
            await page.GotoAsync("/login");
            await page.GetByLabel("Tên đăng nhập").FillAsync(user);
            await page.GetByLabel("Mật khẩu").FillAsync(pass);
            await page.GetByRole(AriaRole.Button, new() { Name = "Đăng nhập" }).ClickAsync();
            await page.WaitForURLAsync(u => !u.Contains("/login"));
            await page.GotoAsync("/");   // tải lại để màn đổi mật khẩu (nếu bị buộc) dựng xong
            var newPw = page.GetByLabel("Mật khẩu mới", new() { Exact = true });
            try { await newPw.WaitForAsync(new() { Timeout = 4000 }); } catch (TimeoutException) { }
            if (await newPw.CountAsync() > 0)
            {   // mật khẩu tạm: đặt mật khẩu mới rồi ghi nhớ để lần sau đăng nhập lại được
                var changed = pass + "#St26";
                await newPw.FillAsync(changed);
                await page.GetByLabel("Nhập lại mật khẩu mới", new() { Exact = true }).FillAsync(changed);
                await page.GetByRole(AriaRole.Button, new() { Name = "Đổi mật khẩu" }).ClickAsync();
                await Assertions.Expect(newPw).ToHaveCountAsync(0);
                Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, ".auth-pw"));
                File.WriteAllText(Path.Combine(AppContext.BaseDirectory, ".auth-pw", role), changed);
            }
            // Ghi ra file tạm rồi đổi tên: lớp chạy song song không đọc phải file ghi dở
            await ctx.StorageStateAsync(new() { Path = path + ".tmp" });
            File.Move(path + ".tmp", path, overwrite: true);
        }
        finally { LoginLock.Release(); }
    }

    /// <summary>Mở trang mới đã đăng nhập sẵn bằng phiên Role đã cache.</summary>
    public async Task<IPage> NewPageAsRoleAsync(string role)
    {
        var opts = ContextOptions();
        // Lớp khác có thể InvalidateRole giữa lúc đăng nhập và lúc đọc: thử lại
        for (var attempt = 0; ; attempt++)
        {
            await EnsureStorageStateAsync(role);
            try { opts.StorageState = await File.ReadAllTextAsync(StatePath(role)); break; }
            catch (IOException) when (attempt < 2) { }
        }
        var ctx = await PrepareContextAsync(await Browser.NewContextAsync(opts));
        var page = await ctx.NewPageAsync();
        _pages.Add(page);
        return page;
    }

    private readonly List<IPage> _pages = new();

    public async Task<IPage> NewAnonymousPageAsync()
    {
        var ctx = await PrepareContextAsync(await Browser.NewContextAsync(ContextOptions()));
        var page = await ctx.NewPageAsync();
        _pages.Add(page);
        return page;
    }

    public static async Task FillLoginAsync(IPage page, string user, string pass)
    {
        await page.GetByLabel("Tên đăng nhập").FillAsync(user);
        await page.GetByLabel("Mật khẩu").FillAsync(pass);
        await page.GetByRole(AriaRole.Button, new() { Name = "Đăng nhập" }).ClickAsync();
    }

    public static async Task LoginUiAsync(IPage page, string user, string pass)
    {
        await page.GotoAsync("/login");
        await FillLoginAsync(page, user, pass);
        await page.WaitForURLAsync(u => !u.Contains("/login"));
    }

    // Kiểm hết các điểm của một ca rồi mới báo Failed, để Note ghi đủ mọi điểm lệch đặc tả
    private readonly List<string> _soft = new();

    protected async Task SoftAsync(string what, Func<Task> check)
    {
        try { await check(); }
        catch (Exception e)
        {   // kèm dòng đầu của lỗi gốc để phân biệt lỗi ứng dụng với lỗi locator/môi trường
            var why = e.Message.Split(Environment.NewLine.ToCharArray(), StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? "";
            var line = why.Length == 0 ? what : $"{what} [{(why.Length > 110 ? why[..110] : why)}]";
            if (KnownDeviations.IsKnown(CaseId, what))
            {   // lệch đặc tả đã xác nhận, không phải lỗi gây hỏng hệ thống: chỉ ghi lại
                var kdir = Path.Combine(ScreenshotDir(), "..", "soft");
                Directory.CreateDirectory(kdir);
                File.AppendAllText(Path.Combine(kdir, $"{CaseId}.known.txt"), line + Environment.NewLine);
                return;
            }
            _soft.Add(line);
        }
    }

    protected void SoftVerify()
    {
        if (_soft.Count == 0) return;
        // parse_trx cắt thông báo ở 200 ký tự: ghi đủ danh sách điểm sai ra file cạnh ảnh lỗi
        var dir = Path.Combine(ScreenshotDir(), "..", "soft");
        Directory.CreateDirectory(dir);
        File.WriteAllLines(Path.Combine(dir, $"{CaseId}.txt"), _soft);
        throw new InvalidOperationException("SAI: " + string.Join(" | ", _soft));
    }

    public static string PathOf(IPage page) => new Uri(page.Url).AbsolutePath;

    public static async Task GotoAndWaitAsync(IPage page, string relativeUrl)
    {
        await page.GotoAsync(relativeUrl.StartsWith('/') ? relativeUrl : "/" + relativeUrl,
            new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await WaitForReadyAsync(page);
    }

    /// <summary>Trang sẵn sàng: khung chính đã hiện, hết spinner/skeleton, không còn XHR/fetch trong 100 ms.</summary>
    public static async Task WaitForReadyAsync(IPage page)
    {
        // Sau đăng nhập là .app-page; trang ẩn danh (login) là nội dung đầu tiên của #root
        await Assertions.Expect(page.Locator(".app-page, #root:not(:has(.app-page)) > *").First)
            .ToBeVisibleAsync(new() { Timeout = 30_000 });
        var busy = page.Locator(".ant-spin-spinning:visible, .ant-skeleton-active:visible");
        await Assertions.Expect(busy).ToHaveCountAsync(0, new() { Timeout = 30_000 });
        await page.WaitForFunctionAsync(
            "() => !window.__st || (window.__st.pending <= 0 && performance.now() - window.__st.last > 100)",
            null, new() { Timeout = 30_000 });
        await Assertions.Expect(busy).ToHaveCountAsync(0, new() { Timeout = 30_000 });
    }

    /// <summary>Chờ toast (antd message/notification) chứa nội dung kỳ vọng.</summary>
    public static async Task AssertToastAsync(IPage page, string expectedText)
    {
        var toast = page.Locator(".ant-message-notice, .ant-notification-notice")
            .Filter(new() { HasTextRegex = new Regex(Regex.Escape(expectedText), RegexOptions.IgnoreCase) });
        await Assertions.Expect(toast.First).ToBeVisibleAsync();
    }

    /// <summary>Chụp ảnh các trang đang mở khi test lỗi, rồi đóng context.</summary>
    public virtual async Task DisposeAsync()
    {
        var failed = Flag.Value?.Failed == true;
        if (failed)
        {
            var id = !string.IsNullOrEmpty(CaseId) ? CaseId : MethodName;
            var m = Regex.Match(id, @"ST_M\d+_\d+");
            if (m.Success) id = m.Value;
            var dir = ScreenshotDir();
            Directory.CreateDirectory(dir);
            var all = _pages.Concat(new[] { Page }).Where(p => p is not null && !p.IsClosed).ToList();
            for (var i = 0; i < all.Count; i++)
            {
                try
                {
                    var file = Path.Combine(dir, i == 0 ? $"{id}.png" : $"{id}_{i}.png");
                    await all[i].ScreenshotAsync(new() { Path = file, FullPage = true });
                }
                catch { /* trang đã đóng: bỏ qua */ }
            }
        }
        foreach (var p in _pages) { try { await p.Context.CloseAsync(); } catch { } }
        try { await Context.CloseAsync(); } catch { }
    }

    private static string ScreenshotDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "tests", "docs"))) dir = dir.Parent;
        return Path.Combine(dir?.FullName ?? AppContext.BaseDirectory, "tests", "docs", "ST_RESULTS", "screenshots");
    }
}
