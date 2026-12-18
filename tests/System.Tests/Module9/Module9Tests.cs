using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright;
using static System.Tests.UiKit;

namespace System.Tests.Module9;

[TestCaseOrderer("System.Tests.AlphabeticalOrderer", "System.Tests")]
[Collection("SequentialState")]
public class Module9Tests : BaseSystemTest
{
    private const string Qc = "/qc-batches";
    private const string ManagerQc = "/manager/qc-batches";
    private const string Fg = "/warehouse/fg-handovers";

    private static bool _realtime;
    private static Task GoAsync(IPage p, string url) => _realtime ? p.GotoAsync(url.StartsWith('/') ? url : "/" + url) : GotoAndWaitAsync(p, url);

    private async Task<IPage> AsAsync(string role, string url = "/")
    {
        for (var attempt = 0; ; attempt++)
        {
            var page = await NewPageAsRoleAsync(role);
            page.SetDefaultTimeout(15000);
            page.SetDefaultNavigationTimeout(30000);
            try { await GoAsync(page, url); }
            catch (TimeoutException) when (attempt == 0) { InvalidateRole(role); continue; }
            if (PathOf(page) == "/login" && attempt == 0) { InvalidateRole(role); continue; }
            return page;
        }
    }

    private static ILocator Modal(IPage page, string title) => Dialog(page, title);
    private static ILocator AddBtn(IPage page, string text) => page.GetByRole(AriaRole.Button, new() { NameRegex = new Regex(Regex.Escape(text) + "$") });
    private static ILocator FormCombo(ILocator scope, IPage page, string label) =>
        scope.Locator(".ant-form-item").Filter(new() { Has = page.GetByText(label, new() { Exact = true }) }).GetByRole(AriaRole.Combobox).First;

    private static async Task PickAsync(IPage page, ILocator select, string text)
    {
        try { await select.ClickAsync(new() { Timeout = 3000 }); }
        catch (TimeoutException) { await select.FocusAsync(); await select.PressAsync("ArrowDown"); }
        await Options(page).Filter(new() { HasText = text }).First.ClickAsync();
    }

    private static async Task TypeAsync(ILocator input, string value)
    {
        await input.ClickAsync();
        await input.PressAsync("Control+a");
        await input.PressAsync("Delete");
        if (value.Length > 0) await input.PressSequentiallyAsync(value);
        await input.PressAsync("Tab");
    }

    private async Task<ILocator> OpenAddQcAsync(IPage qa, SeedSewing.Sew s, string qty)
    {
        await GoAsync(qa, Qc);
        await AddBtn(qa, "Thêm đợt kiểm").ClickAsync();
        var dlg = Modal(qa, "Thêm đợt kiểm hoàn thiện");
        await PickAsync(qa, FormCombo(dlg, qa, "Chọn đơn hàng"), s.OrderCode);
        await PickAsync(qa, FormCombo(dlg, qa, "Dòng đơn"), "Trắng - M");
        if (qty.Length > 0) await TypeAsync(dlg.GetByLabel("Số hàng đạt"), qty);
        return dlg;
    }

    private static async Task<ILocator> QcRowAsync(IPage page, string path, string orderCode)
    {
        await GoAsync(page, path);
        var row = page.GetByRole(AriaRole.Row).Filter(new() { HasText = orderCode }).First;
        return row;
    }

    private static async Task CleanAsync() => await SeedKit.StopAutoOrdersAsync();

    // ---------------------------------------------------------------- Đợt QC

    [Fact]
    public async Task ST_M9_001()
    {
        CaseId = "ST_M9_001";
        var s = await SeedSewing.NewWithOutputAsync(30);
        try
        {
            var qa = await AsAsync("QaQc");
            var dlg = await OpenAddQcAsync(qa, s, "");
            await SoftAsync("thiếu dòng 'Hàng trên chuyền'", () => Expect(dlg.GetByText(new Regex("^Hàng trên chuyền"))).ToBeVisibleAsync());
            await TypeAsync(dlg.GetByLabel("Số hàng đạt"), "20");
            var resp = await qa.RunAndWaitForResponseAsync(() => Button(dlg, "Lưu").ClickAsync(),
                r => r.Url.Contains("/qa-qc/qc-batches") && r.Request.Method == "POST");
            resp.Status.Should().BeInRange(200, 299, await resp.TextAsync());
            await SoftAsync("thiếu toast 'Đã thêm đợt kiểm.'", () => AssertToastAsync(qa, "Đã thêm đợt kiểm."));
            await qa.ReloadAsync();
            await SoftAsync("đợt không có trong bảng sau F5", async () => await Expect(await QcRowAsync(qa, Qc, s.OrderCode)).ToBeVisibleAsync());
            await AddBtn(qa, "Thêm đợt kiểm").ClickAsync();
            var again = Modal(qa, "Thêm đợt kiểm hoàn thiện");
            await PickAsync(qa, FormCombo(again, qa, "Chọn đơn hàng"), s.OrderCode);
            await PickAsync(qa, FormCombo(again, qa, "Dòng đơn"), "Trắng - M");
            await SoftAsync("'Hàng trên chuyền' không giảm 20 (còn 10)", () => Expect(again.GetByText(new Regex("còn 10\\)"))).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M9_002()
    {
        CaseId = "ST_M9_002";
        var s = await SeedSewing.NewWithOutputAsync(10);
        try
        {
            var qa = await AsAsync("QaQc");
            var dlg = await OpenAddQcAsync(qa, s, "0");
            // App tự nâng 0 lên 1 (min=1) khi rời ô nên không có lỗi; đã đo trên server
            await SoftAsync("gõ 0 phải được nâng thành 1", () => Expect(dlg.GetByLabel("Số hàng đạt")).ToHaveValueAsync("1"));
            await SoftAsync("sau khi nâng thành 1 nút Lưu phải mở", () => Expect(Button(dlg, "Lưu")).ToBeEnabledAsync());
            await TypeAsync(dlg.GetByLabel("Số hàng đạt"), "1");
            await SoftAsync("1 vẫn bị báo lỗi", () => Expect(dlg.GetByText("Số hàng đạt phải lớn hơn 0.")).ToHaveCountAsync(0));
            await TypeAsync(dlg.GetByLabel("Số hàng đạt"), "1000001");
            await SoftAsync("1.000.001 không báo 'Số hàng đạt tối đa 1.000.000.'", () => Expect(dlg.GetByText("Số hàng đạt tối đa 1.000.000.")).ToBeVisibleAsync());
            await SoftAsync("bỏ trống Giờ kiểm không báo required", async () =>
            {
                var time = dlg.GetByLabel("Giờ kiểm");
                await time.ClickAsync();
                await time.PressAsync("Control+a");
                await time.PressAsync("Delete");
                await time.PressAsync("Tab");
                await Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
            });
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M9_003()
    {
        CaseId = "ST_M9_003";
        var s = await SeedSewing.NewWithOutputAsync(30);
        try
        {
            var qa = await AsAsync("QaQc");
            var dlg = await OpenAddQcAsync(qa, s, "31");
            await Button(dlg, "Lưu").ClickAsync(new() { Force = true });
            await SoftAsync("BE không báo lỗi vượt hàng trên chuyền rõ ràng", () => Expect(Errors(qa).First).ToBeVisibleAsync());
            await SoftAsync("modal không giữ dữ liệu", () => Expect(dlg).ToBeVisibleAsync());
            await SoftAsync("đợt vẫn được tạo", async () =>
            {
                await dlg.GetByRole(AriaRole.Button, new() { Name = "Hủy" }).ClickAsync();
                await Expect(qa.GetByRole(AriaRole.Row).Filter(new() { HasText = s.OrderCode })).ToHaveCountAsync(0);
            });
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M9_004()
    {
        CaseId = "ST_M9_004";
        var s = await SeedSewing.NewWithOutputAsync(10);
        try
        {
            var qa = await AsAsync("QaQc");
            var dlg = await OpenAddQcAsync(qa, s, "5");
            await UiKit.DateAsync(dlg.GetByLabel("Ngày"), DateTime.Now.AddDays(1).ToString("dd/MM/yyyy"));
            await Button(dlg, "Lưu").ClickAsync(new() { Force = true });
            await SoftAsync("không có phản hồi (thành công hoặc lỗi rõ ràng) khi lưu ngày tương lai", () =>
                Expect(Errors(qa).Or(Toast(qa, "Đã thêm đợt kiểm.")).First).ToBeVisibleAsync());
            await SoftAsync("trang bị treo", () => Expect(qa.GetByRole(AriaRole.Main)).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    private async Task<(SeedSewing.Sew S, int QcId)> QcAsync(int onLine = 30, int qty = 10, bool ended = false)
    {
        var s = await SeedSewing.NewWithOutputAsync(onLine);
        var id = await SeedSewing.NewQcAsync(s, qty, ended);
        return (s, id);
    }

    [Fact]
    public async Task ST_M9_005()
    {
        CaseId = "ST_M9_005";
        var (s, _) = await QcAsync();
        try
        {
            var qa = await AsAsync("QaQc");
            var row = await QcRowAsync(qa, Qc, s.OrderCode);
            await row.GetByRole(AriaRole.Button, new() { Name = "Sửa" }).ClickAsync();
            var dlg = Modal(qa, "Sửa số hàng đạt");
            await TypeAsync(dlg.GetByLabel("Số hàng đạt"), "15");
            var resp = await qa.RunAndWaitForResponseAsync(() => Button(dlg, "Lưu").ClickAsync(),
                r => r.Url.Contains("/qa-qc/qc-batches/") && r.Request.Method == "PUT");
            resp.Status.Should().BeInRange(200, 299, await resp.TextAsync());
            await SoftAsync("thiếu toast 'Đã cập nhật đợt kiểm.'", () => AssertToastAsync(qa, "Đã cập nhật đợt kiểm."));
            await qa.ReloadAsync();
            await SoftAsync("giá trị mới 15 không giữ sau F5", async () => await Expect((await QcRowAsync(qa, Qc, s.OrderCode)).GetByText("15", new() { Exact = true })).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M9_006()
    {
        CaseId = "ST_M9_006";
        Skip.If(true, "Cần đợt sản lượng đã hết ca nhưng không có API công khai để lùi thời điểm tạo đợt: bỏ qua (N/A).");
        var (s, _) = await QcAsync(ended: true);
        try
        {
            var qa = await AsAsync("QaQc");
            var row = await QcRowAsync(qa, Qc, s.OrderCode);
            await row.GetByRole(AriaRole.Button, new() { Name = "Sửa" }).ClickAsync();
            var dlg = Modal(qa, "Sửa số hàng đạt");
            await TypeAsync(dlg.GetByLabel("Số hàng đạt"), "9");
            var reason = dlg.GetByLabel("Lý do (bắt buộc khi sửa sau hết ca)");
            await SoftAsync("đợt đã hết ca: thiếu ô 'Lý do (bắt buộc khi sửa sau hết ca)' (dữ liệu mồi chỉ tạo được đợt trong ca hiện tại)", () => Expect(reason).ToBeVisibleAsync(new() { Timeout = 4000 }));
            await SoftAsync("bỏ trống lý do không báo 'Vui lòng nhập lý do.'", async () =>
            {
                await reason.FillAsync("   ");
                await Expect(dlg.GetByText("Vui lòng nhập lý do.")).ToBeVisibleAsync(new() { Timeout = 4000 });
            });
            await SoftAsync("lý do max+1 không bị chặn", async () =>
            {
                await reason.FillAsync(new string('L', 501));
                (await reason.InputValueAsync()).Length.Should().BeLessOrEqualTo(500);
            });
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M9_007()
    {
        CaseId = "ST_M9_007";
        var (s, _) = await QcAsync();
        try
        {
            var qa = await AsAsync("QaQc");
            var row = await QcRowAsync(qa, Qc, s.OrderCode);
            await row.GetByRole(AriaRole.Button, new() { Name = "Xóa" }).ClickAsync();
            var dlg = Modal(qa, "Xóa đợt kiểm");
            await dlg.GetByLabel("Lý do").FillAsync("ST_AUTO_ nhap nham");
            await Button(dlg, "Xác nhận").ClickAsync();
            await SoftAsync("thiếu toast 'Đã xóa đợt kiểm.'", () => AssertToastAsync(qa, "Đã xóa đợt kiểm."));
            await qa.ReloadAsync();
            await SoftAsync("đợt không biến mất sau F5", () => Expect(qa.GetByRole(AriaRole.Row).Filter(new() { HasText = s.OrderCode })).ToHaveCountAsync(0));
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M9_008()
    {
        CaseId = "ST_M9_008";
        var (s, _) = await QcAsync();
        try
        {
            var mgr = await AsAsync("Manager");
            var row = await QcRowAsync(mgr, ManagerQc, s.OrderCode);
            await row.GetByRole(AriaRole.Button, new() { Name = "Sửa" }).ClickAsync();
            var dlg = Modal(mgr, "Sửa số hàng đạt");
            await TypeAsync(dlg.GetByLabel("Số hàng đạt"), "8");
            await dlg.GetByLabel("Lý do (bắt buộc khi sửa sau hết ca)").FillAsync("ST_AUTO_ sua so dat");
            await Button(dlg, "Lưu").ClickAsync();
            await SoftAsync("thiếu toast 'Đã cập nhật đợt kiểm.'", () => AssertToastAsync(mgr, "Đã cập nhật đợt kiểm."));
            var qa = await AsAsync("QaQc");
            await SoftAsync("QaQc không thấy số mới 8", async () => await Expect((await QcRowAsync(qa, Qc, s.OrderCode)).GetByText("8", new() { Exact = true })).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    // ---------------------------------------------------------------- Bàn giao thành phẩm

    private async Task<(SeedSewing.Sew S, int HandoverId)> PendingFgAsync(int qty = 10)
    {
        var s = await SeedSewing.NewQcStockAsync(qty);
        var id = await SeedSewing.NewFgHandoverAsync(s);
        return (s, id);
    }

    private async Task<ILocator> OpenFgAsync(IPage page, int id)
    {
        await GoAsync(page, $"{Fg}?id={id}");
        var dlg = page.GetByRole(AriaRole.Dialog).First;
        await Expect(dlg.GetByRole(AriaRole.Table).First).ToBeVisibleAsync();
        return dlg;
    }

    [Fact]
    public async Task ST_M9_009()
    {
        CaseId = "ST_M9_009";
        var s = await SeedSewing.NewQcStockAsync(10);
        try
        {
            var qa = await AsAsync("QaQc", Fg);
            // UI mới chỉ có "Bàn giao toàn bộ" (giao hết QC đạt của tổ). Server dùng chung nên chỉ kiểm modal rồi Hủy; phiếu lập qua API công khai.
            await SoftAsync("modal 'Bàn giao toàn bộ' không liệt kê dòng QC đạt 10 của đơn", async () =>
            {
                await AddBtn(qa, "Bàn giao toàn bộ").ClickAsync();
                var m = Modal(qa, "Bàn giao toàn bộ");
                await Expect(m.GetByRole(AriaRole.Row).Filter(new() { HasText = s.OrderCode }).First).ToContainTextAsync("10");
                await Button(m, "Hủy").ClickAsync();
            });
            var id = await SeedSewing.NewFgHandoverAsync(s);
            await qa.ReloadAsync();
            await SoftAsync("phiếu không 'Chờ kho nhận'", () => Expect(qa.GetByRole(AriaRole.Row).Filter(new() { HasText = s.OrderCode }).GetByText("Chờ kho nhận").First).ToBeVisibleAsync());
            var wk = await AsAsync("WarehouseKeeper");
            var dlg = await OpenFgAsync(wk, id);
            await SoftAsync("WK không thấy 'Nhận vào kho'", () => Expect(Button(dlg, "Nhận vào kho")).ToBeVisibleAsync());
            await SoftAsync("WK không thấy 'Từ chối'", () => Expect(Button(dlg, "Từ chối")).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M9_010()
    {
        CaseId = "ST_M9_010";
        var s = await SeedSewing.NewQcStockAsync(40);
        try
        {
            var qa = await AsAsync("QaQc", Fg);
            await AddBtn(qa, "Bàn giao toàn bộ").ClickAsync();
            var m = Modal(qa, "Bàn giao toàn bộ");
            var row = m.GetByRole(AriaRole.Row).Filter(new() { HasText = s.OrderCode }).First;
            await SoftAsync("cột 'Bàn giao' không hiện toàn bộ số còn giao được 40", () => Expect(row).ToContainTextAsync("40"));
            await SoftAsync("modal có ô nhập 'Giao lần này' (UI mới giao toàn bộ, không nhập từng dòng)", async () =>
            {
                await Expect(m.GetByText("Giao lần này")).ToHaveCountAsync(0);
                await Expect(row.GetByRole(AriaRole.Spinbutton)).ToHaveCountAsync(0);
            });
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M9_011()
    {
        CaseId = "ST_M9_011";
        var (s, id) = await PendingFgAsync();
        try
        {
            var wk = await AsAsync("WarehouseKeeper");
            var dlg = await OpenFgAsync(wk, id);
            await Button(dlg, "Nhận vào kho").ClickAsync();
            await ConfirmAsync(wk);
            await SoftAsync("thiếu toast 'Đã nhận thành phẩm vào kho.'", () => AssertToastAsync(wk, "Đã nhận thành phẩm vào kho."));
            await wk.ReloadAsync();
            await SoftAsync("WK: chưa 'Kho đã nhận'", async () => await Expect(wk.GetByRole(AriaRole.Row).Filter(new() { HasText = s.OrderCode }).GetByText("Kho đã nhận").First).ToBeVisibleAsync());
            var qa = await AsAsync("QaQc", Fg);
            await SoftAsync("QaQc: chưa 'Kho đã nhận'", () => Expect(qa.GetByRole(AriaRole.Row).Filter(new() { HasText = s.OrderCode }).GetByText("Kho đã nhận").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M9_012()
    {
        CaseId = "ST_M9_012";
        var (s, id) = await PendingFgAsync();
        try
        {
            var wk = await AsAsync("WarehouseKeeper");
            var dlg = await OpenFgAsync(wk, id);
            var qty = dlg.GetByRole(AriaRole.Spinbutton).First;
            var receive = Button(dlg, "Nhận vào kho");
            await TypeAsync(qty, "8");
            await SoftAsync("đổi sang 8: 'Lý do lệch' không báo bắt buộc ngay / Nhận vào kho không disabled", async () =>
            {
                await Expect(dlg.GetByText("Số đếm khác số giao, vui lòng nhập lý do.")).ToBeVisibleAsync();
                await Expect(receive).ToBeDisabledAsync();
            });
            await TypeAsync(qty, "10");
            await SoftAsync("đổi lại 10: lỗi lý do không biến mất", () => Expect(dlg.GetByText("Số đếm khác số giao, vui lòng nhập lý do.")).ToHaveCountAsync(0));
            await TypeAsync(qty, "11");
            await SoftAsync("101 (11 > giao 10) không bị chặn", () => Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync());
            await TypeAsync(qty, "");
            await SoftAsync("trống không bị chặn", () => Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync());
            await TypeAsync(qty, "8");
            await dlg.GetByRole(AriaRole.Textbox).First.FillAsync("ST_AUTO_ dem thieu");
            await SoftAsync("8 + lý do không lưu được", async () =>
            {
                await Expect(receive).ToBeEnabledAsync();
                await receive.ClickAsync();
                await ConfirmAsync(wk);
                await AssertToastAsync(wk, "Đã nhận thành phẩm vào kho.");
            });
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M9_013()
    {
        CaseId = "ST_M9_013";
        var (s, id) = await PendingFgAsync();
        try
        {
            var wk = await AsAsync("WarehouseKeeper");
            var dlg = await OpenFgAsync(wk, id);
            await Button(dlg, "Từ chối").ClickAsync();
            var rej = Modal(wk, "Từ chối phiếu bàn giao thành phẩm");
            await rej.GetByLabel("Lý do").FillAsync("ST_AUTO_ thieu hang");
            await Button(rej, "Xác nhận").ClickAsync();
            await SoftAsync("thiếu toast 'Đã từ chối phiếu bàn giao thành phẩm.'", () => AssertToastAsync(wk, "Đã từ chối phiếu bàn giao thành phẩm."));
            var qa = await AsAsync("QaQc");
            var d2 = await OpenFgAsync(qa, id);
            await SoftAsync("QaQc không thấy 'Lý do từ chối: …'", () => Expect(d2.GetByText("Lý do từ chối: ST_AUTO_ thieu hang")).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M9_014()
    {
        CaseId = "ST_M9_014";
        var (s, id) = await PendingFgAsync();
        try
        {
            var wk = await AsAsync("WarehouseKeeper");
            var stale = await OpenFgAsync(wk, id);
            var qa = await AsAsync("QaQc");
            var d = await OpenFgAsync(qa, id);
            await Button(d, "Rút phiếu").ClickAsync();
            await ConfirmAsync(qa);
            await SoftAsync("thiếu toast 'Đã rút phiếu bàn giao thành phẩm.'", () => AssertToastAsync(qa, "Đã rút phiếu bàn giao thành phẩm."));
            await Button(stale, "Nhận vào kho").ClickAsync();
            await ConfirmAsync(wk);
            await SoftAsync("WK không nhận lỗi trạng thái rõ ràng", () => Expect(Errors(wk).First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M9_015()
    {
        CaseId = "ST_M9_015";
        var s = await SeedSewing.NewQcStockAsync(40);
        try
        {
            var qa = await AsAsync("QaQc", Fg);
            var first = await SeedSewing.NewFgHandoverAsync(s);
            await SoftAsync("sau khi đã giao 40, modal 'Bàn giao toàn bộ' (mở ở tab 2) vẫn liệt kê lại dòng của đơn", async () =>
            {
                await AddBtn(qa, "Bàn giao toàn bộ").ClickAsync();
                var dlg = Modal(qa, "Bàn giao toàn bộ");
                await Expect(dlg.GetByRole(AriaRole.Table).First).ToBeVisibleAsync();
                await Expect(dlg.GetByRole(AriaRole.Row).Filter(new() { HasText = s.OrderCode })).ToHaveCountAsync(0);
            });
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M9_016()
    {
        CaseId = "ST_M9_016";
        var w = await AsAsync("Worker");
        foreach (var url in new[] { Qc, Fg })
        {
            await w.GotoAsync(url);
            await SoftAsync($"Worker gõ {url} không redirect '/'", () => w.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/"));
        }
        var qa = await AsAsync("QaQc");
        await qa.GotoAsync(ManagerQc);
        await SoftAsync("QaQc gõ /manager/qc-batches không redirect '/'", () => qa.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/"));
        await GoAsync(qa, Fg);
        await SoftAsync("QaQc thấy nút 'Nhận vào kho' trên trang", () => Expect(AddBtn(qa, "Nhận vào kho")).ToHaveCountAsync(0));
        var wk = await AsAsync("WarehouseKeeper", Fg);
        await SoftAsync("WK thấy nút 'Lập phiếu bàn giao'", () => Expect(AddBtn(wk, "Lập phiếu bàn giao")).ToHaveCountAsync(0));
        await SoftAsync("WK thấy nút 'Bàn giao toàn bộ'", () => Expect(AddBtn(wk, "Bàn giao toàn bộ")).ToHaveCountAsync(0));
        await SoftAsync("API confirm bằng token QaQc không trả 403", async () =>
        {
            var token = await qa.EvaluateAsync<string>("localStorage.getItem('nxmtd.accessToken')");
            var r = await qa.Context.APIRequest.PostAsync($"{BaseUrl}/api/v1/warehouse-keeper/fg-handovers/1/confirm",
                new() { Headers = new Dictionary<string, string> { ["Authorization"] = "Bearer " + token }, DataObject = new { lines = Array.Empty<object>() } });
            r.Status.Should().Be(403);
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M9_017()
    {
        CaseId = "ST_M9_017";
        var s = await SeedSewing.NewWithOutputAsync(10);
        try
        {
            await SeedSewing.NewQcAsync(s, 5);
            var members = await SeedKit.CallAsync("TeamDeputy", HttpMethod.Get, "/common/hr-lookups/team-members?teamId=" + SeedSewing.SewingTeamId);
            var qcId = members.EnumerateArray().First(m => m.GetProperty("role").GetString() == "QaQc").GetProperty("employeeId").GetInt32();
            await SeedKit.CallAsync("TeamDeputy", HttpMethod.Post, "/team-leader/defect-records", new
            {
                workDate = DateTime.Now.ToString("yyyy-MM-dd"), orderLineId = s.OrderLineIds[0], operationId = 0, responsibleWorkerId = qcId,
                defectType = "QcLoss", quantity = 2, reasonCode = "Other", reasonNote = "ST_AUTO_ lam mat",
            });
            var qa = await AsAsync("QaQc", Qc);
            await SoftAsync("thiếu Tag 'QA/QC làm mất · phiếu {mã}'", () => Expect(qa.GetByText(new Regex("QA/QC làm mất · phiếu")).First).ToBeVisibleAsync());
            var row = qa.GetByRole(AriaRole.Row).Filter(new() { HasText = "QA/QC làm mất · phiếu" }).First;
            // UI mới: đợt QcLoss chỉ đổi qua phiếu lỗi nên QA/QC không có nút Sửa/Xóa trên dòng này.
            await SoftAsync("QA/QC vẫn thấy nút Sửa/Xóa trên đợt QcLoss", async () =>
            {
                await Expect(row.GetByRole(AriaRole.Button, new() { Name = "Sửa" })).ToHaveCountAsync(0);
                await Expect(row.GetByRole(AriaRole.Button, new() { Name = "Xóa" })).ToHaveCountAsync(0);
            });
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M9_018()
    {
        CaseId = "ST_M9_018";
        var s = await SeedSewing.NewQcStockAsync(10);
        try
        {
            var id = await SeedSewing.NewFgHandoverAsync(s);
            await SeedSewing.ConfirmFgAsync(id, 8, "ST_AUTO_ dem thieu");
            var qa = await AsAsync("QaQc");
            var dlg = await OpenFgAsync(qa, id);
            await SoftAsync("không thấy chênh lệch + lý do", async () =>
            {
                await Expect(dlg.GetByText("ST_AUTO_ dem thieu")).ToBeVisibleAsync();
            });
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Close" }).ClickAsync();
            await SoftAsync("đóng modal không bỏ ?id= khỏi URL", () => Expect(qa).Not.ToHaveURLAsync(new Regex(@"\?id=")));
            await qa.GotoAsync($"{Fg}?id={id}");
            await SoftAsync("F5 với ?id= không mở đúng phiếu", () => Expect(qa.GetByRole(AriaRole.Dialog).First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M9_019()
    {
        CaseId = "ST_M9_019";
        var qa = await AsAsync("QaQc");
        await qa.GotoAsync($"{Fg}?id=999999");
        await SoftAsync("không có thông báo không tìm thấy rõ ràng", () => Expect(Errors(qa).Or(qa.GetByText(new Regex("không tìm thấy|không tồn tại", RegexOptions.IgnoreCase))).First).ToBeVisibleAsync());
        await SoftAsync("danh sách không còn hiển thị / trắng trang", () => Expect(qa.GetByRole(AriaRole.Table).First).ToBeVisibleAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M9_020()
    {
        CaseId = "ST_M9_020";
        _realtime = true;
        var s = await SeedSewing.NewQcStockAsync(10);
        try
        {
            var wk = await AsAsync("WarehouseKeeper", Fg);
            var qa = await AsAsync("QaQc", Fg);
            var id = await SeedSewing.NewFgHandoverAsync(s);
            await SoftAsync("phiếu mới không tự xuất hiện ở màn WK không reload", () => Expect(wk.GetByRole(AriaRole.Row).Filter(new() { HasText = s.OrderCode }).First).ToBeVisibleAsync());
            await SeedSewing.ConfirmFgAsync(id);
            await SoftAsync("màn QaQc không tự đổi 'Kho đã nhận'", () => Expect(qa.GetByRole(AriaRole.Row).Filter(new() { HasText = s.OrderCode }).GetByText("Kho đã nhận").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    protected override bool BlockRealtime => !(CaseId is "ST_M9_020");
}
