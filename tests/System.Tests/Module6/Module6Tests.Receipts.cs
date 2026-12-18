using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright;
using static System.Tests.UiKit;
using static System.Tests.Module6.SeedWarehouse;

namespace System.Tests.Module6;

/// <summary>Phiếu nhập NVL và thiếu giao (ST_M6_026–057).</summary>
public partial class Module6Tests
{
    private static FilePayload Photo(string name = "st_auto.png", int size = 0)
    {
        var bytes = Png.Buffer;
        if (size > 0) { bytes = new byte[size]; Png.Buffer.CopyTo(bytes, 0); }
        return new FilePayload { Name = name, MimeType = "image/png", Buffer = bytes };
    }

    private async Task<(IPage, ILocator, Mat, Ord)> IncomingReceiptFormAsync(decimal qty = 200)
    {
        var m = await MaterialAsync();
        var o = await OrderAsync((m, qty, qty));
        var wk = await AsAsync(WK, Incoming);
        await wk.GetByRole(AriaRole.Tab, new() { NameRegex = new Regex("Khách cấp") }).ClickAsync();
        await wk.GetByPlaceholder("Tìm đơn hàng, mã / tên NVL, màu").FillAsync(m.Code);
        await wk.GetByRole(AriaRole.Row).Filter(new() { HasText = m.Code }).First.GetByRole(AriaRole.Button, new() { Name = "Lập phiếu nhập" }).ClickAsync();
        var dlg = Dlg(wk);
        await Expect(dlg.GetByRole(AriaRole.Spinbutton).First).ToBeVisibleAsync();
        return (wk, dlg, m, o);
    }

    private async Task<(IPage, ILocator)> PurchaseReceiptFormAsync(Po po)
    {
        var wk = await AsAsync(WK, Receipts);
        await Add(wk).ClickAsync();
        var dlg = Dlg(wk);
        await dlg.GetByText("Mua NCC", new() { Exact = true }).ClickAsync();
        await ChooseAsync(wk, Combo(dlg, "Đơn mua"), po.Code);
        await Expect(dlg.GetByRole(AriaRole.Spinbutton).First).ToBeVisibleAsync();
        return (wk, dlg);
    }

    private static async Task<int?> SaveReceiptAsync(IPage wk, ILocator dlg) =>
        await SendAsync(wk, "/material-receipts", async () =>
        {
            await Button(dlg, "Lưu").ClickAsync(new() { Timeout = 3000 });
            await ConfirmIfAskedAsync(wk);
        });

    private static async Task<List<string>> ReceiptsOfAsync(string orderOrPoCode) =>
        (await Get(WK, $"/warehouse-keeper/material-receipts?page=1&pageSize=20&keyword={orderOrPoCode}")).GetProperty("items")
            .EnumerateArray().Select(x => x.GetProperty("status").GetString()!).ToList();

    private async Task<ILocator> ManagerConfirmAsync(IPage mgr, Doc receipt)
    {
        var dlg = await OpenDocAsync(mgr, Receipts, receipt.Code);
        var confirm = Button(dlg, "Xác nhận");
        await Expect(confirm).ToBeEnabledAsync();
        await confirm.ClickAsync();
        await ConfirmIfAskedAsync(mgr);
        return dlg;
    }

    private async Task RowStatusAsync(IPage page, string url, string code, string status)
    {
        await GoAsync(page, url);
        var row = await SearchRowAsync(page, code);
        await SoftAsync($"sau F5 {code} không ở trạng thái '{status}'", () => Expect(row).ToContainTextAsync(status));
    }

    private async Task StockIsAsync(Mat m, decimal expected, string what = "tồn thực")
    {
        var qty = await AvailableAsync(m, "onHandQty");
        await SoftAsync($"{what} {m.Code} = {qty}, kỳ vọng {expected}", () => Task.Run(() => qty.Should().Be(expected)));
    }

    [Fact]
    public async Task ST_M6_026()
    {
        CaseId = "ST_M6_026";
        var (wk, dlg, _, o) = await IncomingReceiptFormAsync();
        await SoftAsync("số đạt không điền sẵn 200", () => Expect(dlg.GetByRole(AriaRole.Spinbutton).First).ToHaveValueAsync("200"));
        await DateAsync(dlg.GetByLabel("Ngày nhập"), Vn());
        await dlg.Locator("input[type=file]").SetInputFilesAsync(Photo(size: 1024 * 1024));
        await SaveReceiptAsync(wk, dlg);
        await SoftAsync("thiếu toast 'Đã gửi phiếu nhập. …'", () => AssertToastAsync(wk, "Đã gửi phiếu nhập"));
        await GoAsync(wk, Receipts);
        var row = await SearchRowAsync(wk, o.Code);
        await SoftAsync("phiếu không ở trạng thái 'Chờ xác nhận' / nguồn 'Khách cấp' / sai ngày", async () =>
        {
            await Expect(row).ToContainTextAsync("Chờ xác nhận");
            await Expect(row).ToContainTextAsync("Khách cấp");
            await Expect(row).ToContainTextAsync(Vn());
        });
        await row.GetByRole(AriaRole.Button, new() { Name = "Xem" }).ClickAsync();
        await SoftAsync("chi tiết không có ảnh chứng từ", () => Expect(Dlg(wk).Locator("img").First).ToBeAttachedAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_027()
    {
        CaseId = "ST_M6_027";
        var m = await MaterialAsync();
        var o = await OrderAsync((m, 200, 200));
        var r = await ReceiptAsync(o, 200);
        var mgr = await AsAsync("Manager");
        await ManagerConfirmAsync(mgr, r);
        await SoftAsync("thiếu toast 'Đã xác nhận phiếu nhập.'", () => AssertToastAsync(mgr, "Đã xác nhận phiếu nhập."));
        await RowStatusAsync(mgr, Receipts, r.Code, "Đã xác nhận");
        await StockIsAsync(m, 200);
        var wk = await AsAsync(WK, Incoming);
        await wk.GetByRole(AriaRole.Tab, new() { NameRegex = new Regex("Khách cấp") }).ClickAsync();
        await wk.GetByPlaceholder("Tìm đơn hàng, mã / tên NVL, màu").FillAsync(m.Code);
        await SoftAsync("dòng vẫn còn ở tab 'Khách cấp'", () => Expect(wk.GetByRole(AriaRole.Row).Filter(new() { HasText = m.Code })).ToHaveCountAsync(0));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_028()
    {
        CaseId = "ST_M6_028";
        var o = await OrderAsync((await MaterialAsync(), 20, 20));
        var r = await ReceiptAsync(o, 20, photo: false);
        var mgr = await AsAsync("Manager");
        var sent = TrackWrites(mgr, "/confirm");
        var dlg = await OpenDocAsync(mgr, Receipts, r.Code);
        await SoftAsync("thiếu Alert phiếu chưa có ảnh", () => Expect(dlg.GetByText(new Regex("Phiếu chưa có ảnh chứng từ giao hàng"))).ToBeVisibleAsync());
        await SoftAsync("nút 'Xác nhận' không disabled", () => Expect(Button(dlg, "Xác nhận")).ToBeDisabledAsync());
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_029()
    {
        CaseId = "ST_M6_029";
        var (wk, dlg, _, o) = await IncomingReceiptFormAsync(20);
        var input = dlg.Locator("input[type=file]");
        await input.SetInputFilesAsync(Photo("st_auto_to.png", 6 * 1024 * 1024));
        await SoftAsync("thiếu 'Ảnh vượt quá 5 MB.'", () => Expect(wk.GetByText("Ảnh vượt quá 5 MB.").First).ToBeVisibleAsync());
        for (var i = 1; i <= 6; i++)
            if (await input.CountAsync() > 0) await input.SetInputFilesAsync(Photo($"st_auto_{i}.png"));
        var items = dlg.Locator(".ant-upload-list-item-container, .ant-upload-list-picture-card .ant-upload-list-item");
        await SoftAsync("giữ hơn 5 ảnh", async () => (await dlg.Locator(".ant-upload-list-item").CountAsync()).Should().BeLessOrEqualTo(5));
        await SaveReceiptAsync(wk, dlg);
        await AssertToastAsync(wk, "Đã gửi phiếu nhập");
        var receipt = (await Get(WK, $"/warehouse-keeper/material-receipts?page=1&pageSize=5&keyword={o.Code}")).GetProperty("items")[0];
        var detail = await OpenDocAsync(wk, Receipts, receipt.GetProperty("receiptCode").GetString()!);
        await SoftAsync("sau Lưu không đúng 5 ảnh hợp lệ", () => Expect(detail.Locator(".ant-image img, img.ant-image-img")).ToHaveCountAsync(5));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_030()
    {
        CaseId = "ST_M6_030";
        var (wk, dlg, _, o) = await IncomingReceiptFormAsync(20);
        const string upload = "**/common/attachments**";
        await wk.RouteAsync(upload, r => r.Request.Method == "POST" ? r.AbortAsync() : r.FallbackAsync());
        // Ô tải ảnh chỉ nhận 1 file mỗi lần: thêm lần lượt từng ảnh
        foreach (var shot in new[] { Photo("st_auto_a.png"), Photo("st_auto_b.png") })
            await dlg.Locator("input[type=file]").Last.SetInputFilesAsync(shot);
        await SaveReceiptAsync(wk, dlg);
        await SoftAsync("thiếu warning '2 ảnh chưa tải được'", () => Expect(wk.GetByText(new Regex("Đã lưu phiếu nhưng 2 ảnh chưa tải được")).First).ToBeVisibleAsync());
        await SoftAsync("modal không đóng", () => Expect(dlg).ToBeHiddenAsync());
        await wk.UnrouteAsync(upload);
        var code = (await Get(WK, $"/warehouse-keeper/material-receipts?page=1&pageSize=5&keyword={o.Code}")).GetProperty("items")[0].GetProperty("receiptCode").GetString()!;
        var detail = await OpenDocAsync(wk, Receipts, code);
        await SoftAsync("phiếu không ở 0 ảnh", () => Expect(detail.Locator("img.ant-image-img")).ToHaveCountAsync(0));
        await SoftAsync("WK không sửa được để thêm lại ảnh", async () =>
        {
            await Btn(detail, "Sửa").ClickAsync();
            var edit = Dlg(wk);
            await edit.Locator("input[type=file]").SetInputFilesAsync(Photo());
            var status = await SaveReceiptAsync(wk, edit);
            status.Should().BeInRange(200, 299);
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_031()
    {
        CaseId = "ST_M6_031";
        var m = await MaterialAsync();
        var po = await PurchaseAsync((m, 50));
        var (wk, dlg) = await PurchaseReceiptFormAsync(po);
        await SoftAsync("không tự điền dòng 50", () => Expect(dlg.GetByRole(AriaRole.Spinbutton).First).ToHaveValueAsync("50"));
        await TypeAsync(dlg.GetByRole(AriaRole.Spinbutton).First, "45");
        await DateAsync(dlg.GetByLabel("Ngày nhập"), Vn());
        await dlg.Locator("input[type=file]").SetInputFilesAsync(Photo());
        await SaveReceiptAsync(wk, dlg);
        var code = (await Get(WK, "/warehouse-keeper/material-receipts?page=1&pageSize=20")).GetProperty("items").EnumerateArray()
            .First(x => x.TryGetProperty("poCode", out var p) && p.GetString() == po.Code).GetProperty("receiptCode").GetString()!;
        var mgr = await AsAsync("Manager");
        await ManagerConfirmAsync(mgr, new Doc(0, code));
        await AssertToastAsync(mgr, "Đã xác nhận phiếu nhập.");
        var detail = await OpenDocAsync(mgr, Receipts, code);
        await SoftAsync("chi tiết không có link 'Xem yêu cầu thiếu NVL'", async () =>
        {
            await detail.GetByRole(AriaRole.Link, new() { Name = "Xem yêu cầu thiếu NVL" }).ClickAsync();
            await mgr.WaitForURLAsync(u => u.Contains(Shorts));
        });
        await GoAsync(mgr, Shorts);
        var row = await SearchRowAsync(mgr, code);
        await SoftAsync("yêu cầu thiếu không 'Chờ xử lý'", () => Expect(row).ToContainTextAsync("Chờ xử lý"));
        await SoftAsync("số thiếu không phải 5", async () =>
        {
            await row.GetByRole(AriaRole.Button, new() { Name = "Xem" }).ClickAsync();
            await Expect(Dlg(mgr).GetByRole(AriaRole.Cell, new() { Name = "5", Exact = true }).First).ToBeVisibleAsync();
        });
        await StockIsAsync(m, 45);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_032()
    {
        CaseId = "ST_M6_032";
        var (wk, dlg, _, o) = await IncomingReceiptFormAsync(20);
        await TypeAsync(dlg.GetByRole(AriaRole.Spinbutton).First, "0");
        var status = await SaveReceiptAsync(wk, dlg);
        if (status is >= 200 and < 300) await SoftAsync("lệch pha: BE chấp nhận phiếu toàn Số đạt = 0", () => Task.Run(() => status.Should().BeGreaterThanOrEqualTo(400)));
        else
        {
            await SoftAsync("không có thông báo lỗi rõ", () => Expect(Errors(wk).First).ToBeVisibleAsync());
            await SoftAsync("vẫn tạo phiếu mới", async () => (await ReceiptsOfAsync(o.Code)).Should().BeEmpty());
        }
        await NoToastErrorAsync(wk);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_033()
    {
        CaseId = "ST_M6_033";
        var m = await MaterialAsync();
        var po = await PurchaseAsync((m, 50));
        var (wk, dlg) = await PurchaseReceiptFormAsync(po);
        await TypeAsync(dlg.GetByRole(AriaRole.Spinbutton).First, "60");
        await DateAsync(dlg.GetByLabel("Ngày nhập"), Vn());
        var status = await SaveReceiptAsync(wk, dlg);
        if (status is >= 200 and < 300) await SoftAsync("lệch pha: BE nhận số đạt 60 > còn phải nhận 50", () => Task.Run(() => status.Should().BeGreaterThanOrEqualTo(400)));
        else await SoftAsync("không có toast lỗi", () => Expect(Errors(wk).First).ToBeVisibleAsync());
        await NoToastErrorAsync(wk);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_034()
    {
        CaseId = "ST_M6_034";
        var (wk, dlg, _, o) = await IncomingReceiptFormAsync(20);
        var date = dlg.GetByLabel("Ngày nhập");
        await DateAsync(date, "31/12/2027");
        var status = await SaveReceiptAsync(wk, dlg);
        if (status is >= 200 and < 300)
        {
            await SoftAsync("lệch pha: BE nhận ngày nhập tương lai 31/12/2027", () => Task.Run(() => status.Should().BeGreaterThanOrEqualTo(400)));
            await GoAsync(wk, Receipts);
            var row = await SearchRowAsync(wk, o.Code);
            await SoftAsync("sau F5 ngày hiển thị khác ngày đã lưu", () => Expect(row).ToContainTextAsync("31/12/2027"));
        }
        else await SoftAsync("không có toast lỗi rõ", () => Expect(Errors(wk).First).ToBeVisibleAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_035()
    {
        CaseId = "ST_M6_035";
        var o = await OrderAsync((await MaterialAsync(), 20, 20));
        var r = await ReceiptAsync(o, 20);
        var mgr = await AsAsync("Manager");
        var dlg = await OpenDocAsync(mgr, Receipts, r.Code);
        await Btn(dlg, "Trả lại").ClickAsync();
        var ask = mgr.GetByRole(AriaRole.Dialog).Filter(new() { Has = mgr.GetByRole(AriaRole.Textbox) }).Last;
        var reason = ask.GetByLabel("Lý do");
        await SoftAsync("bỏ trống: thiếu 'Vui lòng nhập lý do.'", async () =>
        {
            await Button(ask, "Xác nhận").ClickAsync(new() { Force = true });
            await Expect(ask.GetByText("Vui lòng nhập lý do.")).ToBeVisibleAsync();
        });
        await reason.FillAsync(new string('L', 501));
        await SoftAsync("501 ký tự không bị chặn", async () => (await reason.InputValueAsync()).Length.Should().BeLessOrEqualTo(500));
        await reason.FillAsync("ST_AUTO_ Thiếu ảnh hóa đơn");
        await Button(ask, "Xác nhận").ClickAsync();
        await SoftAsync("thiếu toast 'Đã trả phiếu nhập cho Thủ kho.'", () => AssertToastAsync(mgr, "Đã trả phiếu nhập cho Thủ kho."));
        await RowStatusAsync(mgr, Receipts, r.Code, "Bị trả lại");
        var again = await OpenDocAsync(mgr, Receipts, r.Code);
        await SoftAsync("lý do trả không hiển thị", () => Expect(again.GetByText(new Regex("Thiếu ảnh hóa đơn"))).ToBeVisibleAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_036()
    {
        CaseId = "ST_M6_036";
        var m = await MaterialAsync();
        var o = await OrderAsync((m, 20, 20));
        var r = await ReceiptAsync(o, 20);
        await Post("Manager", $"/manager/material-receipts/{r.Id}/return", new { reason = "ST_AUTO_ sua lai" });
        var wk = await AsAsync(WK);
        var dlg = await OpenDocAsync(wk, Receipts, r.Code);
        await Btn(dlg, "Sửa").ClickAsync();
        var edit = Dlg(wk);
        await SoftAsync("radio Nguồn không disabled", () => Expect(edit.GetByRole(AriaRole.Radio, new() { Name = "Mua NCC" })).ToBeDisabledAsync());
        await edit.Locator("input[type=file]").SetInputFilesAsync(Photo());
        await SaveReceiptAsync(wk, edit);
        await RowStatusAsync(wk, Receipts, r.Code, "Chờ xác nhận");
        var mgr = await AsAsync("Manager");
        await ManagerConfirmAsync(mgr, r);
        await RowStatusAsync(mgr, Receipts, r.Code, "Đã xác nhận");
        await StockIsAsync(m, 20);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_037()
    {
        CaseId = "ST_M6_037";
        var a = await MaterialAsync();
        var b = await MaterialAsync();
        var po = await PurchaseAsync((a, 10), (b, 20));
        await ConfirmReceiptAsync((await PurchaseReceiptAsync(po, 0, 10)).Id);
        var (wk, dlg) = await PurchaseReceiptFormAsync(po);
        await SoftAsync("còn 1 dòng nhưng nút xóa dòng không disabled", () =>
            Expect(dlg.Locator("button:has(.anticon-delete)").First).ToBeDisabledAsync());
        await SoftAsync("option dòng đã nhận đủ không disabled", async () =>
        {
            var combo = dlg.Locator("[id$='_purchaseOrderLineId']").First;
            await combo.ClickAsync(new() { Force = true });
            var option = wk.Locator(".ant-select-dropdown:visible .ant-select-item-option").Filter(new() { HasText = a.Code });
            await Expect(option).ToHaveClassAsync(new Regex("ant-select-item-option-disabled"));
        });
        SoftVerify();
    }

    private async Task DownloadExcelAsync(IPage page, string url, string code, string fileName)
    {
        var dlg = await OpenDocAsync(page, url, code);
        await SoftAsync($"không tải được {fileName}", async () =>
        {
            var dl = await page.RunAndWaitForDownloadAsync(() => Btn(dlg, "In / xuất Excel").ClickAsync(), new() { Timeout = 15000 });
            dl.SuggestedFilename.Should().Be(fileName);
            new FileInfo((await dl.PathAsync())!).Length.Should().BeGreaterThan(0);
        });
    }

    [Fact]
    public async Task ST_M6_038()
    {
        CaseId = "ST_M6_038";
        var o = await OrderAsync((await MaterialAsync(), 20, 20));
        var r = await ReceiptAsync(o, 20);
        var wk = await AsAsync(WK);
        await DownloadExcelAsync(wk, Receipts, r.Code, $"PhieuNhap_{r.Code}.xlsx");
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_039()
    {
        CaseId = "ST_M6_039";
        var m = await MaterialAsync();
        var o = await OrderAsync((m, 20, 20));
        var r = await ReceiptAsync(o, 20);
        var a = await AsAsync("Manager");
        var b = await AsAsync("Admin");
        var dlgB = await OpenDocAsync(b, Receipts, r.Code);
        await ManagerConfirmAsync(a, r);
        await AssertToastAsync(a, "Đã xác nhận phiếu nhập.");
        await SoftAsync("tab B không nhận toast lỗi", async () =>
        {
            await Btn(dlgB, "Trả lại").ClickAsync(new() { Timeout = 4000 });
            var ask = b.GetByRole(AriaRole.Dialog).Filter(new() { Has = b.GetByRole(AriaRole.Textbox) }).Last;
            await ask.GetByLabel("Lý do").FillAsync("ST_AUTO_ tra tre");
            await Button(ask, "Xác nhận").ClickAsync();
            await Expect(b.Locator(".ant-message-error").First).ToBeVisibleAsync();
        });
        await NoToastErrorAsync(b);
        await RowStatusAsync(a, Receipts, r.Code, "Đã xác nhận");
        await RowStatusAsync(b, Receipts, r.Code, "Đã xác nhận");
        await StockIsAsync(m, 20);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_040()
    {
        CaseId = "ST_M6_040";
        var m = await MaterialAsync();
        var o = await OrderAsync((m, 20, 20));
        var r = await ReceiptAsync(o, 20);
        var mgr = await AsAsync("Manager");
        var dlg = await OpenDocAsync(mgr, Receipts, r.Code);
        await Expect(Button(dlg, "Xác nhận")).ToBeEnabledAsync();
        await Button(dlg, "Xác nhận").ClickAsync();
        await mgr.Locator(".ant-modal-confirm-btns:visible, .ant-popconfirm-buttons:visible").GetByRole(AriaRole.Button).Last.DblClickAsync();
        await SoftAsync("không có toast thành công", () => AssertToastAsync(mgr, "Đã xác nhận phiếu nhập."));
        await SoftAsync("có toast lỗi trùng", () => Expect(mgr.Locator(".ant-message-error")).ToHaveCountAsync(0, new() { Timeout = 3000 }));
        await StockIsAsync(m, 20);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_041()
    {
        CaseId = "ST_M6_041";
        var o = await OrderAsync((await MaterialAsync(), 20, 20));
        var r = await ReceiptAsync(o, 20);
        var admin = await AsAsync("Admin");
        var urls = new List<string>();
        admin.Request += (_, q) => { if (q.Method == "POST" && q.Url.Contains("/confirm")) urls.Add(q.Url); };
        await ManagerConfirmAsync(admin, r);
        await SoftAsync("thiếu toast 'Đã xác nhận phiếu nhập.'", () => AssertToastAsync(admin, "Đã xác nhận phiếu nhập."));
        await SoftAsync("không gọi manager/…", () => Task.Run(() => urls.Should().Contain(u => u.Contains("/manager/material-receipts/"))));
        await RowStatusAsync(admin, Receipts, r.Code, "Đã xác nhận");
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_042()
    {
        CaseId = "ST_M6_042";
        var o = await OrderAsync((await MaterialAsync(), 20, 20));
        Realtime = true;
        try
        {
            var mgr = await AsAsync("Manager", Receipts);
            await Expect(mgr.GetByRole(AriaRole.Row).Nth(1)).ToBeVisibleAsync();
            var r = await ReceiptAsync(o, 20, photo: false);
            var row = mgr.GetByRole(AriaRole.Row).Filter(new() { HasText = r.Code });
            await SoftAsync("phiếu mới không tự xuất hiện ở màn Manager", () => Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 }));
            await mgr.ReloadAsync();
            await SoftAsync("sau F5 không thấy phiếu", () => Expect(row).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { Realtime = false; }
    }

    // ---------------------------------------------------------------- thiếu giao

    private async Task<(IPage, ILocator, Shortage, List<string>)> ResolveFormAsync()
    {
        var s = await ShortageAsync();
        var mgr = await AsAsync("Manager");
        var dlg = await OpenDocAsync(mgr, Shorts, s.Code);
        return (mgr, dlg, s, TrackWrites(mgr, "/resolve"));
    }

    private static async Task FillReplenishAsync(ILocator dlg, string qty, string? times = "1", string? date = null)
    {
        await TypeAsync(dlg.GetByRole(AriaRole.Row).GetByRole(AriaRole.Spinbutton).First, qty);
        if (times is not null) await TypeAsync(dlg.GetByLabel("Số lần giao bù dự kiến"), times);
        if (date is not null) await DateAsync(dlg.GetByPlaceholder("dd/mm/yyyy").First, date);
    }

    private static ILocator Replenish(ILocator dlg) => dlg.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Giao bù$") });

    [Fact]
    public async Task ST_M6_045()
    {
        CaseId = "ST_M6_045";
        var (mgr, dlg, s, _) = await ResolveFormAsync();
        await FillReplenishAsync(dlg, "5", "1", Vn(10));
        await Replenish(dlg).ClickAsync();
        await ConfirmIfAskedAsync(mgr);
        await SoftAsync("thiếu toast 'Đã ghi nhận cách xử lý hàng thiếu.'", () => AssertToastAsync(mgr, "Đã ghi nhận cách xử lý hàng thiếu."));
        await RowStatusAsync(mgr, Shorts, s.Code, "Giao bù");
        var wk = await AsAsync(WK, Incoming);
        await wk.GetByRole(AriaRole.Tab, new() { NameRegex = new Regex("Giao bù") }).ClickAsync();
        await wk.GetByPlaceholder("Tìm mã yêu cầu, số phiếu").FillAsync(s.Code);
        await wk.GetByPlaceholder("Tìm mã yêu cầu, số phiếu").PressAsync("Enter");
        await SoftAsync("WK không thấy dòng ở tab 'Giao bù' kèm ngày dự kiến", () => Expect(wk.GetByRole(AriaRole.Row).Filter(new() { HasText = s.Code })).ToContainTextAsync(Vn(10)));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_046()
    {
        CaseId = "ST_M6_046";
        var (_, dlg, _, sent) = await ResolveFormAsync();
        await FillReplenishAsync(dlg, "6", "1", Vn(10));
        await SoftAsync("giao bù 6 > thiếu 5 nhưng nút không disabled", () => Expect(Replenish(dlg)).ToBeDisabledAsync());
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_047()
    {
        CaseId = "ST_M6_047";
        var (mgr, dlg, _, sent) = await ResolveFormAsync();
        await FillReplenishAsync(dlg, "5", "1");
        await SoftAsync("thiếu 'Vui lòng chọn ngày dự kiến giao bù.'", async () =>
        {
            await Replenish(dlg).ClickAsync();
            await Expect(mgr.GetByText("Vui lòng chọn ngày dự kiến giao bù.").First).ToBeVisibleAsync();
        });
        var times = dlg.GetByLabel("Số lần giao bù dự kiến");
        await TypeAsync(times, "100");
        await SoftAsync("số lần 100 không bị chặn", async () =>
        {
            if (await times.InputValueAsync() != "100") return;
            await Expect(FieldError(dlg)).ToBeVisibleAsync();
        });
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_048()
    {
        CaseId = "ST_M6_048";
        var (mgr, dlg, s, _) = await ResolveFormAsync();
        await FillReplenishAsync(dlg, "0", "1", Vn(10));
        var status = await SendAsync(mgr, "/resolve", async () => { await Replenish(dlg).ClickAsync(new() { Timeout = 3000 }); await ConfirmIfAskedAsync(mgr); });
        if (status is >= 200 and < 300) await SoftAsync("lệch pha: BE nhận giao bù toàn 0", () => Task.Run(() => status.Should().BeGreaterThanOrEqualTo(400)));
        else
        {
            await SoftAsync("không có toast lỗi rõ", () => Expect(Errors(mgr).First).ToBeVisibleAsync());
            await RowStatusAsync(mgr, Shorts, s.Code, "Chờ xử lý");
        }
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_049()
    {
        CaseId = "ST_M6_049";
        var (mgr, dlg, s, sent) = await ResolveFormAsync();
        await Btn(dlg, "Chốt không bù").ClickAsync();
        var ask = mgr.GetByRole(AriaRole.Dialog).Filter(new() { Has = mgr.GetByRole(AriaRole.Textbox) }).Last;
        await SoftAsync("lý do trống không bị chặn", async () =>
        {
            await Button(ask, "Xác nhận").ClickAsync(new() { Force = true });
            await Expect(FieldError(ask)).ToBeVisibleAsync();
            sent.Should().BeEmpty();
        });
        await ask.GetByLabel("Lý do không bù").FillAsync("ST_AUTO_ NCC hết hàng");
        await Button(ask, "Xác nhận").ClickAsync();
        await ConfirmIfAskedAsync(mgr);
        await SoftAsync("thiếu toast 'Đã ghi nhận cách xử lý hàng thiếu.'", () => AssertToastAsync(mgr, "Đã ghi nhận cách xử lý hàng thiếu."));
        await GoAsync(mgr, Shorts);
        var row = await SearchRowAsync(mgr, s.Code);
        await SoftAsync("sau F5 không 'Hoàn thành' / 'Không bù' / lý do", async () =>
        {
            await Expect(row).ToContainTextAsync("Hoàn thành");
            await Expect(row).ToContainTextAsync("Không bù");
            await Expect(row).ToContainTextAsync("NCC hết hàng");
        });
        var wk = await AsAsync(WK, Incoming);
        await wk.GetByRole(AriaRole.Tab, new() { NameRegex = new Regex("Đã đóng thiếu") }).ClickAsync();
        await wk.GetByPlaceholder("Tìm đơn mua, đơn hàng, nhà cung cấp, NVL").FillAsync(s.Po.Code);
        await SoftAsync("WK không thấy ở tab 'Đã đóng thiếu'", () => Expect(wk.GetByRole(AriaRole.Row).Filter(new() { HasText = s.Po.Code }).First).ToBeVisibleAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_050()
    {
        CaseId = "ST_M6_050";
        var (mgr, dlg, _, sent) = await ResolveFormAsync();
        await Btn(dlg, "Chốt không bù").ClickAsync();
        var box = mgr.GetByRole(AriaRole.Dialog).Last.GetByLabel("Lý do không bù");
        await box.FillAsync(new string('K', 501));
        await SoftAsync("lý do 501 ký tự không bị chặn", async () => (await box.InputValueAsync()).Length.Should().BeLessOrEqualTo(500));
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_051()
    {
        CaseId = "ST_M6_051";
        var s = await ShortageAsync();
        var wk = await AsAsync(WK);
        var sent = TrackWrites(wk, "/short-deliveries");
        // WK không có dòng "Xem" ở trang này (app chặn hẳn): coi như không thấy nút Giao bù / Chốt không bù
        ILocator? dlg = null;
        try { dlg = await OpenDocAsync(wk, Shorts, s.Code); } catch (TimeoutException) { }
        await SoftAsync("WK bị chuyển khỏi trang", async () => PathOf(wk).Should().Be(Shorts));
        if (dlg is not null) await SoftAsync("WK thấy nút 'Giao bù'", () => Expect(Replenish(dlg)).ToHaveCountAsync(0));
        if (dlg is not null) await SoftAsync("WK thấy nút 'Chốt không bù'", () => Expect(Btn(dlg, "Chốt không bù")).ToHaveCountAsync(0));
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_052()
    {
        CaseId = "ST_M6_052";
        var s = await ShortageAsync();
        var admin = await AsAsync("Admin");
        var dlg = await OpenDocAsync(admin, Shorts, s.Code);
        await Expect(Btn(dlg, "Chốt không bù")).ToBeVisibleAsync();
        await ReplenishAsync(s);   // Manager xử lý trước, Admin chưa reload
        await SoftAsync("Admin không nhận toast lỗi", async () =>
        {
            await Btn(dlg, "Chốt không bù").ClickAsync(new() { Timeout = 4000 });
            var ask = admin.GetByRole(AriaRole.Dialog).Filter(new() { Has = admin.GetByRole(AriaRole.Textbox) }).Last;
            await ask.GetByLabel("Lý do không bù").FillAsync("ST_AUTO_ chot tre");
            await Button(ask, "Xác nhận").ClickAsync();
            await ConfirmIfAskedAsync(admin);
            await Expect(admin.Locator(".ant-message-error").First).ToBeVisibleAsync();
        });
        await NoToastErrorAsync(admin);
        await RowStatusAsync(admin, Shorts, s.Code, "Giao bù");
        SoftVerify();
    }

    private async Task<(IPage, ILocator, Shortage, List<string>)> SupplementFormAsync()
    {
        var s = await ShortageAsync();
        await ReplenishAsync(s);
        var wk = await AsAsync(WK, Incoming);
        await wk.GetByRole(AriaRole.Tab, new() { NameRegex = new Regex("Giao bù") }).ClickAsync();
        await wk.GetByPlaceholder("Tìm mã yêu cầu, số phiếu").FillAsync(s.Code);
        await wk.GetByPlaceholder("Tìm mã yêu cầu, số phiếu").PressAsync("Enter");
        await wk.GetByRole(AriaRole.Row).Filter(new() { HasText = s.Code }).GetByRole(AriaRole.Button, new() { Name = "Lập phiếu bổ sung" }).ClickAsync();
        var dlg = Dlg(wk);
        await Expect(dlg.GetByRole(AriaRole.Spinbutton).First).ToBeVisibleAsync();
        return (wk, dlg, s, TrackWrites(wk, "/supplementary"));
    }

    private static ILocator Supplement(ILocator dlg) => Btn(dlg, "Lập phiếu bổ sung");

    private static async Task<JsonSummary?> SupplementOfAsync(string poCode)
    {
        var items = (await Get(WK, "/warehouse-keeper/material-receipts?page=1&pageSize=20")).GetProperty("items").EnumerateArray();
        var found = items.Where(x => x.TryGetProperty("poCode", out var p) && p.GetString() == poCode
            && x.GetProperty("status").GetString() == "PENDING").ToList();
        return found.Count == 0 ? null : new JsonSummary(found[0].GetProperty("materialReceiptId").GetInt32(), found[0].GetProperty("receiptCode").GetString()!);
    }

    private sealed record JsonSummary(int Id, string Code);

    [Fact]
    public async Task ST_M6_053()
    {
        CaseId = "ST_M6_053";
        var (wk, dlg, s, _) = await SupplementFormAsync();
        await SoftAsync("Số đạt không mặc định 5", () => Expect(dlg.GetByRole(AriaRole.Spinbutton).First).ToHaveValueAsync("5"));
        await DateAsync(dlg.GetByLabel("Ngày nhập"), Vn());
        await dlg.Locator("input[type=file]").First.SetInputFilesAsync(Png);   // bản mới bắt buộc ảnh chứng từ khi lập phiếu bổ sung
        await Supplement(dlg).ClickAsync();
        await SoftAsync("thiếu toast 'Đã gửi phiếu bổ sung cho Quản đốc xác nhận.'", () => AssertToastAsync(wk, "Đã gửi phiếu bổ sung cho Quản đốc xác nhận."));
        var made = await SupplementOfAsync(s.Po.Code);
        await SoftAsync("không có phiếu bổ sung 'Chờ xác nhận'", () => Task.Run(() => made.Should().NotBeNull()));
        if (made is not null) await RowStatusAsync(wk, Receipts, made.Code, "Chờ xác nhận");
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_054()
    {
        CaseId = "ST_M6_054";
        var s = await ShortageAsync();
        await ReplenishAsync(s);
        var made = await Post(WK, "/warehouse-keeper/material-receipts/supplementary", new
        {
            shortageRequestId = s.Id, receiptDate = Iso(), note = "ST_AUTO_", lines = new[] { new { requestLineId = s.LineId, acceptedQty = 5 } },
        });
        var code = (await Get("Manager", $"/manager/material-receipts/{made.GetProperty("materialReceiptId").GetInt32()}")).GetProperty("receiptCode").GetString()!;
        var mgr = await AsAsync("Manager");
        var dlg = await OpenDocAsync(mgr, Receipts, code);
        await SoftAsync("phiếu bổ sung không xác nhận được: 'Xác nhận' disabled vì thiếu ảnh, không có chỗ thêm ảnh", () => Expect(Button(dlg, "Xác nhận")).ToBeEnabledAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_055()
    {
        CaseId = "ST_M6_055";
        var (_, dlg, _, sent) = await SupplementFormAsync();
        var box = dlg.GetByRole(AriaRole.Spinbutton).First;
        await TypeAsync(box, "6");
        await SoftAsync("số đạt 6 > còn phải bù 5 không bị chặn ở FE", async () =>
        {
            if (await box.InputValueAsync() != "6") return;
            await Expect(Supplement(dlg)).ToBeDisabledAsync();
        });
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_056()
    {
        CaseId = "ST_M6_056";
        var (wk, dlg, s, _) = await SupplementFormAsync();
        await TypeAsync(dlg.GetByRole(AriaRole.Spinbutton).First, "0");
        var status = await SendAsync(wk, "/supplementary", () => Supplement(dlg).ClickAsync(new() { Timeout = 3000 }));
        if (status is >= 200 and < 300) await SoftAsync("lệch pha: BE nhận phiếu bổ sung rỗng", () => Task.Run(() => status.Should().BeGreaterThanOrEqualTo(400)));
        else
        {
            await SoftAsync("không có toast lỗi rõ", () => Expect(Errors(wk).First).ToBeVisibleAsync());
            await SoftAsync("vẫn tạo phiếu rỗng", async () => (await SupplementOfAsync(s.Po.Code)).Should().BeNull());
        }
        await NoToastErrorAsync(wk);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_057()
    {
        CaseId = "ST_M6_057";
        var (_, dlg, _, sent) = await SupplementFormAsync();
        var note = dlg.GetByLabel(new Regex("^Ghi chú"));
        await note.FillAsync(new string('G', 1001));
        await SoftAsync("ghi chú 1001 ký tự không bị chặn", async () =>
        {
            if ((await note.InputValueAsync()).Length <= 1000) return;
            await Expect(FieldError(dlg)).ToBeVisibleAsync();
        });
        await MustNotSendAsync(sent);
        SoftVerify();
    }
}
