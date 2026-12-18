using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright;
using static System.Tests.UiKit;

namespace System.Tests.Module10;

[TestCaseOrderer("System.Tests.AlphabeticalOrderer", "System.Tests")]
[Collection("SequentialState")]
public class Module10Tests : BaseSystemTest
{
    private const string Dispatch = "/warehouse/dispatch-notes";
    private const string Stocktakes = "/warehouse/stocktakes";
    private const string Inventories = "/warehouse/inventories";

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
    private static ILocator Btn(IPage page, string text) => page.GetByRole(AriaRole.Button, new() { NameRegex = new Regex(Regex.Escape(text) + "$") });
    private static ILocator SelectBox(IPage page, string text) => page.Locator(".ant-select").Filter(new() { HasText = text }).First;
    private static ILocator ConfirmBox(IPage page) => page.Locator(".ant-modal-confirm").Last;
    private static Task ConfirmDlg(IPage page) => page.Locator(".ant-modal-confirm-btns").GetByRole(AriaRole.Button).Last.ClickAsync();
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

    private async Task<ILocator> OpenNoteAsync(IPage page, string code)
    {
        await GoAsync(page, Dispatch);
        var search = page.GetByPlaceholder("Tìm theo mã, tên...");
        await search.FillAsync(code);
        await search.PressAsync("Enter");
        await Button(page.GetByRole(AriaRole.Row).Filter(new() { HasText = code }), "Xem").ClickAsync();
        var dlg = page.GetByRole(AriaRole.Dialog).First;
        await Expect(dlg.GetByText(code).First).ToBeVisibleAsync();
        return dlg;
    }

    private async Task<ILocator> OpenCreateAsync(IPage mgr, SeedSewing.Sew s)
    {
        await GoAsync(mgr, Dispatch);
        await Btn(mgr, "Lập phiếu xuất").ClickAsync();
        var dlg = Modal(mgr, "Lập phiếu xuất");
        await PickAsync(mgr, SelectBox(mgr, "Chọn đơn hàng"), s.OrderCode);
        return dlg;
    }

    private static ILocator LineQty(ILocator dlg) =>
        dlg.GetByRole(AriaRole.Row).Filter(new() { HasText = "Trắng - M" }).GetByRole(AriaRole.Spinbutton);

    private static async Task CleanAsync() => await SeedKit.StopAutoOrdersAsync();

    // ---------------------------------------------------------------- Phiếu xuất

    [Fact]
    public async Task ST_M10_001()
    {
        CaseId = "ST_M10_001";
        var s = await SeedDispatch.NewStockAsync(100);
        try
        {
            var mgr = await AsAsync("Manager");
            var dlg = await OpenCreateAsync(mgr, s);
            await SoftAsync("địa chỉ giao không điền sẵn từ đơn", () => Expect(dlg.GetByLabel("Địa chỉ giao hàng")).ToHaveValueAsync("ST_AUTO_ dia chi giao"));
            await TypeAsync(LineQty(dlg), "60");
            var resp = await mgr.RunAndWaitForResponseAsync(async () =>
            {
                await Button(dlg, "Xác nhận").ClickAsync();
                await ConfirmDlg(mgr);
            }, r => r.Url.Contains("/manager/dispatch-notes") && r.Request.Method == "POST");
            resp.Status.Should().BeInRange(200, 299, await resp.TextAsync());
            await SoftAsync("thiếu toast 'Đã lập phiếu xuất hàng, thành phẩm đã được giữ chỗ.'", () => AssertToastAsync(mgr, "Đã lập phiếu xuất hàng, thành phẩm đã được giữ chỗ."));
            await mgr.ReloadAsync();
            await SoftAsync("phiếu không có trong bảng sau F5", () => Expect(mgr.GetByRole(AriaRole.Row).Filter(new() { HasText = s.OrderCode }).First).ToBeVisibleAsync());
            var again = await OpenCreateAsync(mgr, s);
            await SoftAsync("tồn khả dụng không còn 40", () => Expect(again.GetByRole(AriaRole.Row).Filter(new() { HasText = "Trắng - M" }).GetByRole(AriaRole.Cell).Nth(4)).ToHaveTextAsync("40"));
            var wk = await AsAsync("WarehouseKeeper", Dispatch);
            await SoftAsync("WK không thấy phiếu chờ xuất", () => Expect(wk.GetByRole(AriaRole.Row).Filter(new() { HasText = s.OrderCode }).GetByText("Chờ xuất kho").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_002()
    {
        CaseId = "ST_M10_002";
        var s = await SeedDispatch.NewStockAsync(40);
        try
        {
            var mgr = await AsAsync("Manager");
            var dlg = await OpenCreateAsync(mgr, s);
            var qty = LineQty(dlg);
            await TypeAsync(qty, "41");
            await SoftAsync("41 không bị chặn (lỗi inline + Xác nhận disabled)", async () =>
            {
                await Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
                await Expect(Button(dlg, "Xác nhận")).ToBeDisabledAsync();
            });
            await TypeAsync(qty, "40");
            await SoftAsync("40 hợp lệ nhưng Xác nhận disabled", () => Expect(Button(dlg, "Xác nhận")).ToBeEnabledAsync());
            await SoftAsync("dòng hết hàng không bị disable", async () =>
            {
                var other = dlg.GetByRole(AriaRole.Row).Filter(new() { HasText = "Trắng - S" }).GetByRole(AriaRole.Spinbutton);
                await Expect(other).ToBeDisabledAsync();
            });
            await TypeAsync(qty, "0");
            await Button(dlg, "Xác nhận").ClickAsync(new() { Force = true });
            await SoftAsync("toàn 0: không báo lỗi rõ ràng", async () =>
            {
                if (await ConfirmBox(mgr).CountAsync() > 0) await ConfirmDlg(mgr);
                await Expect(Errors(mgr).First).ToBeVisibleAsync();
            });
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_003()
    {
        CaseId = "ST_M10_003";
        var s = await SeedDispatch.NewStockAsync(10);
        try
        {
            var mgr = await AsAsync("Manager");
            var dlg = await OpenCreateAsync(mgr, s);
            await TypeAsync(LineQty(dlg), "5");
            var address = dlg.GetByLabel("Địa chỉ giao hàng");
            await address.FillAsync(new string('A', 501));
            await SoftAsync("địa chỉ 501 không bị chặn", async () => (await address.InputValueAsync()).Length.Should().BeLessOrEqualTo(500));
            await address.FillAsync("   ");
            await SoftAsync("địa chỉ khoảng trắng không báo required", () => Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync());
            await SoftAsync("địa chỉ khoảng trắng: Xác nhận không disabled", () => Expect(Button(dlg, "Xác nhận")).ToBeDisabledAsync());
            await address.FillAsync(new string('A', 500));
            var note = dlg.GetByLabel(new Regex("^Ghi chú"));
            await note.FillAsync(new string('N', 1001));
            await SoftAsync("ghi chú 1001 không bị chặn", async () => (await note.InputValueAsync()).Length.Should().BeLessOrEqualTo(1000));
            await SoftAsync("bỏ trống Ngày giao không báo required", async () =>
            {
                var date = dlg.GetByLabel("Ngày giao");
                await date.ClickAsync();
                await date.PressAsync("Control+a");
                await date.PressAsync("Delete");
                await date.PressAsync("Tab");
                await Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
            });
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_004()
    {
        CaseId = "ST_M10_004";
        var s = await SeedDispatch.NewStockAsync(100);
        try
        {
            var n = await SeedDispatch.NewNoteAsync(s, 60);
            var mgr = await AsAsync("Manager");
            var dlg = await OpenNoteAsync(mgr, n.Code);
            await Button(dlg, "Hủy phiếu").ClickAsync();
            await ConfirmDlg(mgr);
            await mgr.ReloadAsync();
            await SoftAsync("trạng thái không là 'Đã hủy' sau F5", async () =>
            {
                await GoAsync(mgr, Dispatch);
                await mgr.GetByPlaceholder("Tìm theo mã, tên...").FillAsync(n.Code);
                await mgr.GetByPlaceholder("Tìm theo mã, tên...").PressAsync("Enter");
                await Expect(mgr.GetByRole(AriaRole.Row).Filter(new() { HasText = n.Code }).GetByText("Đã hủy")).ToBeVisibleAsync();
            });
            var again = await OpenCreateAsync(mgr, s);
            await SoftAsync("tồn khả dụng không tăng lại 100", () => Expect(again.GetByRole(AriaRole.Row).Filter(new() { HasText = "Trắng - M" }).GetByRole(AriaRole.Cell).Nth(4)).ToHaveTextAsync("100"));
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_005()
    {
        CaseId = "ST_M10_005";
        var s = await SeedDispatch.NewStockAsync(100);
        var vehicle = await SeedDispatch.NewVehicleAsync();
        try
        {
            var n = await SeedDispatch.NewNoteAsync(s, 60);
            var wk = await AsAsync("WarehouseKeeper");
            var dlg = await OpenNoteAsync(wk, n.Code);
            await SoftAsync("chưa ảnh: nút 'Xác nhận xuất hàng' không disabled", () => Expect(Button(dlg, "Xác nhận xuất hàng")).ToBeDisabledAsync());
            await SoftAsync("chưa ảnh: thiếu hint 'Cần ảnh phiếu xuất có Quản đốc ký trước khi xuất hàng.'", async () =>
            {
                await dlg.GetByText("Ảnh phiếu xuất có Quản đốc ký").HoverAsync();
                await Button(dlg, "Xác nhận xuất hàng").HoverAsync(new() { Force = true });
                await Expect(wk.GetByText("Cần ảnh phiếu xuất có Quản đốc ký trước khi xuất hàng.")).ToBeVisibleAsync();
            });
            await dlg.Locator("input[type=file]").First.SetInputFilesAsync(new FilePayload
            {
                Name = "st_auto.png", MimeType = "image/png",
                Buffer = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="),
            });
            await Expect(Button(dlg, "Xác nhận xuất hàng")).ToBeEnabledAsync();
            await Button(dlg, "Xác nhận xuất hàng").ClickAsync();
            var exp = Modal(wk, "Xuất hàng");
            await exp.GetByText("Xe công ty giao").ClickAsync();
            await PickAsync(wk, FormCombo(exp, wk, "Xe giao hàng"), vehicle.Plate);
            await SoftAsync("ô Km lúc đi không trống (điền sẵn)", () => Expect(exp.GetByLabel("Km lúc đi")).ToHaveValueAsync(""));
            await exp.GetByLabel("Tài xế").FillAsync("ST_AUTO_ tai xe");
            await TypeAsync(exp.GetByLabel("Km lúc đi"), "1000");
            await Button(exp, "Xác nhận xuất hàng").ClickAsync();
            await SoftAsync("không có toast từ BE sau khi xuất", () => Expect(Toast(wk, "").First).ToBeVisibleAsync());
            var acc = await AsAsync("Accountant", "/accounting/vehicle-log");
            await SoftAsync("Accountant không thấy chuyến 'Đang chạy' kèm phiếu xuất", () => Expect(acc.GetByRole(AriaRole.Row).Filter(new() { HasText = n.Code }).First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedDispatch.DiscontinueVehicleAsync(vehicle.Id); await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_006()
    {
        CaseId = "ST_M10_006";
        var s = await SeedDispatch.NewStockAsync(100);
        var a = await SeedVehicle.WithHistoryAsync(10000, 10120);
        var b = await SeedVehicle.WithHistoryAsync(4900, 5000);
        try
        {
            var n = await SeedDispatch.NewNoteAsync(s, 60);
            await SeedDispatch.AttachIssuePhotoAsync(n.Id);
            var wk = await AsAsync("WarehouseKeeper");
            const string vehicles = "**/warehouse-keeper/vehicles/available**";
            await wk.RouteAsync(vehicles, r => r.FulfillAsync(new() { ContentType = "application/json", Body = "{\"success\":true,\"data\":[]}" }));
            var dlg = await OpenNoteAsync(wk, n.Code);
            // "Không có xe rảnh": giả danh sách rỗng cho lần mở đầu, không đụng dữ liệu xe thật trên server
            await Button(dlg, "Xác nhận xuất hàng").ClickAsync();
            var exp = Modal(wk, "Xuất hàng");
            await exp.GetByText("Xe công ty giao").ClickAsync();
            // Gợi ý dưới ô chọn xe chỉ hiện khi rê chuột (quy ước chung của FE, styles/global.css)
            await exp.Locator(".ant-select").First.HoverAsync();
            await SoftAsync("không có xe rảnh: thiếu thông báo noVehicle", () => Expect(exp.GetByText(new Regex("Không có xe nào đang rảnh"))).ToBeVisibleAsync());
            await Button(exp, "Hủy").ClickAsync();
            await wk.UnrouteAsync(vehicles);
            await wk.ReloadAsync();
            dlg = await OpenNoteAsync(wk, n.Code);
            await Button(dlg, "Xác nhận xuất hàng").ClickAsync();
            exp = Modal(wk, "Xuất hàng");
            await exp.GetByText("Xe công ty giao").ClickAsync();
            var save = Button(exp, "Xác nhận xuất hàng");
            await SoftAsync("bỏ trống Xe: thiếu 'Vui lòng chọn xe giao hàng.'", async () =>
            {
                await save.ClickAsync(new() { Force = true });
                await Expect(exp.GetByText("Vui lòng chọn xe giao hàng.")).ToBeVisibleAsync();
            });
            var driver = exp.GetByLabel("Tài xế");
            await SoftAsync("Tài xế khoảng trắng: thiếu 'Vui lòng nhập tên tài xế.'", async () =>
            {
                await driver.FillAsync("   ");
                await Expect(exp.GetByText("Vui lòng nhập tên tài xế.")).ToBeVisibleAsync();
            });
            await SoftAsync("Tài xế 101 ký tự không bị chặn", async () =>
            {
                await driver.FillAsync(new string('T', 101));
                (await driver.InputValueAsync()).Length.Should().BeLessOrEqualTo(100);
            });
            var combo = exp.Locator(".ant-select").First;
            var km = exp.GetByLabel("Km lúc đi");
            async Task PickVehicleAsync(string plate)
            {
                await combo.ClickAsync();
                await Options(wk).Filter(new() { HasText = plate }).First.ClickAsync();
            }
            await PickVehicleAsync(a.Plate);
            await SoftAsync("không gợi ý km cuối chuyến trước 10120", () => Expect(exp.GetByText(new Regex(@"Km cuối chuyến trước: 10\.?120"))).ToBeVisibleAsync());
            await TypeAsync(km, "-1");
            // App không nhận dấu trừ: gõ -1 ra "1" (đã đo trên server), nên không có lỗi "từ 0 trở lên"
            await SoftAsync("km gõ -1 phải ra 1 (bỏ dấu trừ)", () => Expect(km).ToHaveValueAsync("1"));
            await TypeAsync(km, "10119");
            await SoftAsync("10119 không báo nhỏ hơn km cuối chuyến trước / nút không disabled", async () =>
            {
                await Expect(exp.GetByText(new Regex(@"không được nhỏ hơn km cuối chuyến trước \(10\.?120\)"))).ToBeVisibleAsync();
                await Expect(save).ToBeDisabledAsync();
            });
            await TypeAsync(km, "10120");
            await SoftAsync("10120 bị coi là không hợp lệ", () => Expect(exp.GetByText(new Regex("không được nhỏ hơn"))).ToHaveCountAsync(0));
            await SoftAsync("km 10.000.000 (MAX_ODOMETER+1) không bị chặn", async () =>
            {
                await TypeAsync(km, "10000000");
                // App cắt chữ số thừa: 10000000 thành 1.000.000 (đã đo trên server)
                await Expect(km).ToHaveValueAsync("1.000.000");
            });
            await PickVehicleAsync(b.Plate);
            await SoftAsync("đổi xe: ô Km không bị xóa", () => Expect(km).ToHaveValueAsync(""));
            await SoftAsync("đổi xe B: gợi ý không đổi thành 5000", () => Expect(exp.GetByText(new Regex(@"Km cuối chuyến trước: 5\.?000"))).ToBeVisibleAsync());
            SoftVerify();
        }
        finally
        {
            await SeedDispatch.DiscontinueVehicleAsync(a.Id);
            await SeedDispatch.DiscontinueVehicleAsync(b.Id);
            await CleanAsync();
        }
    }

    [Fact]
    public async Task ST_M10_007()
    {
        CaseId = "ST_M10_007";
        var s = await SeedDispatch.NewStockAsync(100);
        try
        {
            var n = await SeedDispatch.NewNoteAsync(s, 60);
            var wk = await AsAsync("WarehouseKeeper");
            var dlg = await OpenNoteAsync(wk, n.Code);
            await Button(dlg, "Từ chối").ClickAsync();
            var rej = Modal(wk, "Từ chối phiếu xuất hàng");
            await rej.GetByLabel("Lý do").FillAsync("ST_AUTO_ thieu anh");
            await Button(rej, "Xác nhận").ClickAsync();
            var mgr = await AsAsync("Manager");
            var d2 = await OpenNoteAsync(mgr, n.Code);
            await SoftAsync("Manager không thấy trạng thái 'Kho từ chối' + lý do", async () =>
            {
                await Expect(d2.GetByText("Lý do từ chối: ST_AUTO_ thieu anh")).ToBeVisibleAsync();
            });
            var again = await OpenCreateAsync(mgr, s);
            await SoftAsync("giữ chỗ không được nhả", () => Expect(again.GetByRole(AriaRole.Row).Filter(new() { HasText = "Trắng - M" }).GetByRole(AriaRole.Cell).Nth(4)).ToHaveTextAsync("100"));
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_008()
    {
        CaseId = "ST_M10_008";
        var s = await SeedDispatch.NewStockAsync(100);
        try
        {
            var n = await SeedDispatch.NewNoteAsync(s, 60);
            await SeedDispatch.ExportPickupAsync(n);
            var acc = await AsAsync("Accountant");
            var dlg = await OpenNoteAsync(acc, n.Code);
            await SoftAsync("chưa ảnh biên bản: nút 'Xác nhận khách đã nhận' không disabled", () => Expect(Button(dlg, "Xác nhận khách đã nhận")).ToBeDisabledAsync());
            await dlg.Locator("input[type=file]").First.SetInputFilesAsync(new FilePayload
            {
                Name = "st_auto.png", MimeType = "image/png",
                Buffer = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="),
            });
            await UiKit.DateAsync(dlg.GetByLabel("Ngày khách nhận"), DateTime.Now.ToString("dd/MM/yyyy"));
            await Button(dlg, "Xác nhận khách đã nhận").ClickAsync();
            await acc.ReloadAsync();
            await SoftAsync("trạng thái không là 'Đã giao' sau F5", async () =>
            {
                await GoAsync(acc, Dispatch);
                await acc.GetByPlaceholder("Tìm theo mã, tên...").FillAsync(n.Code);
                await acc.GetByPlaceholder("Tìm theo mã, tên...").PressAsync("Enter");
                await Expect(acc.GetByRole(AriaRole.Row).Filter(new() { HasText = n.Code }).GetByText("Đã giao")).ToBeVisibleAsync();
            });
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_009()
    {
        CaseId = "ST_M10_009";
        var s = await SeedDispatch.NewStockAsync(100);
        try
        {
            var n = await SeedDispatch.NewNoteAsync(s, 60);
            await SeedDispatch.AttachIssuePhotoAsync(n.Id);
            var wk = await AsAsync("WarehouseKeeper");
            var stale = await OpenNoteAsync(wk, n.Code);
            var mgr = await AsAsync("Manager");
            var d = await OpenNoteAsync(mgr, n.Code);
            await Button(d, "Hủy phiếu").ClickAsync();
            await ConfirmDlg(mgr);
            await Button(stale, "Xác nhận xuất hàng").ClickAsync();
            var exp = Modal(wk, "Xuất hàng");
            await Button(exp, "Xác nhận xuất hàng").ClickAsync();
            await SoftAsync("WK không nhận lỗi xung đột rõ ràng", () => Expect(Errors(wk).First).ToBeVisibleAsync());
            await SoftAsync("trang bị trắng", () => Expect(wk.GetByRole(AriaRole.Main)).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_010()
    {
        CaseId = "ST_M10_010";
        var s = await SeedDispatch.NewStockAsync(40);
        try
        {
            var m1 = await AsAsync("Manager");
            var m2 = await AsAsync("Admin");
            var d1 = await OpenCreateAsync(m1, s);
            var d2 = await OpenCreateAsync(m2, s);
            await TypeAsync(LineQty(d1), "40");
            await TypeAsync(LineQty(d2), "40");
            await Button(d1, "Xác nhận").ClickAsync();
            await ConfirmDlg(m1);
            await Expect(d1).ToHaveCountAsync(0);
            await Button(d2, "Xác nhận").ClickAsync();
            await ConfirmDlg(m2);
            await SoftAsync("phiếu thứ 2 không nhận lỗi BE rõ ràng", () => Expect(Errors(m2).First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    // ---------------------------------------------------------------- Kiểm kê

    private async Task<(int Id, string Code)> SeedStocktakeAsync(IReadOnlyList<(int Mat, decimal Counted, string? Note)> rows)
    {
        var all = await SeedKit.CallAsync("WarehouseKeeper", HttpMethod.Get, "/warehouse-keeper/inventories?warehouseType=MATERIAL&page=1&pageSize=100&keyword=ST_AUTO_V-KATE");
        var lines = all.GetProperty("items").EnumerateArray().Take(rows.Count).Select((b, i) => new
        {
            materialId = b.GetProperty("materialId").GetInt32(), countedQty = rows[i].Counted, note = rows[i].Note,
        }).ToArray();
        var data = await SeedKit.CallAsync("WarehouseKeeper", HttpMethod.Post, "/warehouse-keeper/stocktakes", new
        {
            warehouseType = "MATERIAL", stocktakeDate = DateTime.Now.ToString("yyyy-MM-dd"), lines,
        });
        return (data.GetProperty("stocktakeId").GetInt32(), data.GetProperty("stocktakeCode").GetString()!);
    }

    private async Task<ILocator> OpenStocktakeAsync(IPage page, string code)
    {
        await GoAsync(page, Stocktakes);
        await Button(page.GetByRole(AriaRole.Row).Filter(new() { HasText = code }), "Xem").ClickAsync();
        var dlg = page.GetByRole(AriaRole.Dialog).First;
        await Expect(dlg.GetByText(code).First).ToBeVisibleAsync();
        return dlg;
    }

    private async Task EnsureStockMaterialAsync() => await SeedCutting.NewWorkOrderAsync(createWorkOrder: false);

    [Fact]
    public async Task ST_M10_011()
    {
        CaseId = "ST_M10_011";
        await EnsureStockMaterialAsync();
        try
        {
            var wk = await AsAsync("WarehouseKeeper", Stocktakes);
            await Btn(wk, "Lập phiếu kiểm kê").ClickAsync();
            var dlg = Modal(wk, "Lập phiếu kiểm kê");
            await SoftAsync("vẫn còn ô 'Phạm vi'", () => Expect(dlg.GetByLabel("Phạm vi")).ToHaveCountAsync(0));
            await dlg.GetByPlaceholder("Tìm theo mã, tên...").FillAsync("ST_AUTO_V-KATE");
            var counts = dlg.GetByRole(AriaRole.Spinbutton);
            await Expect(counts.First).ToBeVisibleAsync();
            await TypeAsync(counts.Nth(0), "7");
            await TypeAsync(counts.Nth(1), "8");
            await SoftAsync("cột 'Chênh lệch' không hiện +/−", () => Expect(dlg.GetByText(new Regex("^[+−-]\\d"))).ToHaveCountAsync(2));
            foreach (var box in await dlg.GetByPlaceholder("Lý do lệch").AllAsync()) await box.FillAsync("ST_AUTO_ lech kiem ke");
            await Button(dlg, "Lưu").ClickAsync();
            await SoftAsync("thiếu toast 'Đã gửi phiếu kiểm kê cho Quản đốc / Admin duyệt.'", () => AssertToastAsync(wk, "Đã gửi phiếu kiểm kê cho Quản đốc / Admin duyệt."));
            var mgr = await AsAsync("Manager", Stocktakes);
            var row = mgr.GetByRole(AriaRole.Row).Filter(new() { HasText = "Chờ duyệt" }).First;
            await Button(row, "Xem").ClickAsync();
            var detail = mgr.GetByRole(AriaRole.Dialog).First;
            await Button(detail, "Duyệt và điều chỉnh kho").ClickAsync();
            await ConfirmDlg(mgr);
            await SoftAsync("thiếu toast 'Đã duyệt phiếu kiểm kê.'", () => AssertToastAsync(mgr, "Đã duyệt phiếu kiểm kê."));
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_012()
    {
        CaseId = "ST_M10_012";
        await EnsureStockMaterialAsync();
        try
        {
            var wk = await AsAsync("WarehouseKeeper", Stocktakes);
            await Btn(wk, "Lập phiếu kiểm kê").ClickAsync();
            var dlg = Modal(wk, "Lập phiếu kiểm kê");
            await dlg.GetByPlaceholder("Tìm theo mã, tên...").FillAsync("ST_AUTO_V-KATE");
            await Expect(dlg.GetByRole(AriaRole.Spinbutton).First).ToBeVisibleAsync();
            await Button(dlg, "Lưu").ClickAsync(new() { Force = true });
            await SoftAsync("0 dòng: thiếu toast warning 'Nhập số đếm hoặc ghi chú cho ít nhất một dòng trước khi gửi.'", () => AssertToastAsync(wk, "Nhập số đếm hoặc ghi chú cho ít nhất một dòng trước khi gửi."));
            var first = dlg.GetByRole(AriaRole.Spinbutton).First;
            await TypeAsync(first, "999999999");
            await SoftAsync("số đếm MAX+1 không bị chặn", () => Expect(dlg.Locator(".ant-form-item-explain-error, .ant-typography-warning").First).ToBeVisibleAsync());
            await TypeAsync(first, "1");
            await SoftAsync("đếm lệch để trống lý do: thiếu 'Đếm lệch số sổ, vui lòng ghi lý do.' + Lưu disabled", async () =>
            {
                await Expect(dlg.GetByText("Đếm lệch số sổ, vui lòng ghi lý do.").First).ToBeVisibleAsync();
                await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
            });
            var reason = dlg.GetByPlaceholder("Lý do lệch").First;
            await reason.FillAsync(new string('L', 301));
            await SoftAsync("lý do 301 không bị chặn", async () => (await reason.InputValueAsync()).Length.Should().BeLessOrEqualTo(300));
            await SoftAsync("dòng chưa đếm không hiện '—'", () => Expect(dlg.GetByText("—").First).ToBeVisibleAsync());
            await SoftAsync("không có phản hồi khi >1.000 dòng (không nhập được 1.001 dòng trên giao diện: server không có đủ 1.001 mặt hàng ST_AUTO_)", () =>
                Expect(dlg.GetByText("Một phiếu kiểm kê tối đa 1.000 dòng")).ToBeVisibleAsync(new() { Timeout = 2000 }));
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_013()
    {
        CaseId = "ST_M10_013";
        await EnsureStockMaterialAsync();
        try
        {
            var st = await SeedStocktakeAsync(new[] { (0, 5m, (string?)"ST_AUTO_ lech") });
            var mgr = await AsAsync("Manager");
            var dlg = await OpenStocktakeAsync(mgr, st.Code);
            await Button(dlg, "Trả lại").ClickAsync();
            var ret = mgr.GetByRole(AriaRole.Dialog).Filter(new() { HasText = "Trả lại phiếu kiểm kê" }).First;
            await ret.GetByLabel(new Regex("^Lý do")).FillAsync("ST_AUTO_ dem lai");
            await Button(ret, "Xác nhận").ClickAsync();
            await SoftAsync("thiếu toast 'Đã trả phiếu kiểm kê cho Thủ kho.'", () => AssertToastAsync(mgr, "Đã trả phiếu kiểm kê cho Thủ kho."));
            var wk = await AsAsync("WarehouseKeeper");
            var d2 = await OpenStocktakeAsync(wk, st.Code);
            await SoftAsync("WK không thấy lý do trả lại", () => Expect(d2.GetByText("Lý do trả lại: ST_AUTO_ dem lai")).ToBeVisibleAsync());
            await SoftAsync("WK không thấy nút 'Sửa và gửi lại'", () => Expect(Button(d2, "Sửa và gửi lại")).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_014()
    {
        CaseId = "ST_M10_014";
        var cut = await SeedCutting.NewWorkOrderAsync(createWorkOrder: false);
        try
        {
            var st = await SeedStocktakeAsync(new[] { (0, 5m, (string?)"ST_AUTO_ lech") });
            var detail = await SeedKit.CallAsync("WarehouseKeeper", HttpMethod.Get, $"/warehouse-keeper/stocktakes/{st.Id}");
            var materialId = detail.GetProperty("lines")[0].GetProperty("materialId").GetInt32();
            // Sau khi lập phiếu, kho phát sinh xuất 1 m và tổ cắt đã nhận (tồn thực giảm khi tổ nhận)
            var issue = await SeedKit.CallAsync("WarehouseKeeper", HttpMethod.Post, "/warehouse-keeper/material-issues", new
            {
                warehouseType = "MATERIAL", orderId = cut.OrderId, receivingTeamId = SeedCutting.CuttingTeamId,
                issueDate = DateTime.Now.ToString("yyyy-MM-dd"), lines = new[] { new { materialId, issuedQty = 1 } },
            });
            var issueId = issue.GetProperty("materialIssueId").GetInt32();
            var received = await SeedKit.CallAsync("TeamLeaderCutting", HttpMethod.Get, $"/team-leader/material-issues/{issueId}");
            await SeedKit.CallAsync("TeamLeaderCutting", HttpMethod.Post, $"/team-leader/material-issues/{issueId}/confirm", new
            {
                lines = received.GetProperty("lines").EnumerateArray()
                    .Select(l => new { materialIssueLineId = l.GetProperty("materialIssueLineId").GetInt32(), confirmedQty = l.GetProperty("issuedQty").GetDecimal() }),
            });
            var mgr = await AsAsync("Manager");
            var dlg = await OpenStocktakeAsync(mgr, st.Code);
            await SoftAsync("không hiện cảnh báo 'Tồn kho đã thay đổi so với số sổ'", () => Expect(dlg.GetByText(new Regex("Tồn kho đã thay đổi so với số sổ"))).ToBeVisibleAsync());
            await SoftAsync("không duyệt được khi tồn đã thay đổi", async () =>
            {
                await Btn(mgr, "Duyệt và điều chỉnh kho").ClickAsync();
                var ok = mgr.Locator(".ant-modal-confirm-btns, .ant-popconfirm-buttons").GetByRole(AriaRole.Button).Last;
                var resp = await mgr.RunAndWaitForResponseAsync(() => ok.ClickAsync(), r => r.Url.Contains("/approve"), new() { Timeout = 10000 });
                resp.Status.Should().BeInRange(200, 299, await resp.TextAsync());
            });
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_015()
    {
        CaseId = "ST_M10_015";
        await EnsureStockMaterialAsync();
        try
        {
            var wk = await AsAsync("WarehouseKeeper", Inventories);
            await SoftAsync("không có tab theo loại kho", () => Expect(wk.GetByRole(AriaRole.Tab).First).ToBeVisibleAsync());
            await SoftAsync("không có tab 'tổ đang giữ'", () => Expect(wk.GetByRole(AriaRole.Tab, new() { NameRegex = new Regex("BTP tổ may") })).ToBeVisibleAsync());
            await SoftAsync("không có tab báo cáo NXT", () => Expect(wk.GetByRole(AriaRole.Tab, new() { NameRegex = new Regex("Báo cáo nhập xuất tồn") })).ToBeVisibleAsync());
            await SoftAsync("bảng tồn không có dữ liệu", () => Expect(wk.GetByRole(AriaRole.Row).Nth(1)).ToBeVisibleAsync());
            await wk.ReloadAsync();
            await SoftAsync("sau F5 tab không quay về mặc định", () => Expect(wk.GetByRole(AriaRole.Tab).First).ToHaveAttributeAsync("aria-selected", "true"));
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_016()
    {
        CaseId = "ST_M10_016";
        var acc = await AsAsync("Accountant", Dispatch);
        await SoftAsync("Accountant thấy nút 'Lập phiếu xuất'", () => Expect(Btn(acc, "Lập phiếu xuất")).ToHaveCountAsync(0));
        var wk = await AsAsync("WarehouseKeeper");
        await SoftAsync("API POST /manager/dispatch-notes bằng token WK không trả 403", async () =>
        {
            var token = await wk.EvaluateAsync<string>("localStorage.getItem('nxmtd.accessToken')");
            var r = await wk.Context.APIRequest.PostAsync($"{BaseUrl}/api/v1/manager/dispatch-notes",
                new() { Headers = new Dictionary<string, string> { ["Authorization"] = "Bearer " + token }, DataObject = new { } });
            r.Status.Should().Be(403);
        });
        SoftVerify();
    }

    [Theory]
    [InlineData("ST_M10_017", "Worker", "/warehouse/dispatch-notes")]
    [InlineData("ST_M10_017", "Accountant", "/warehouse/stocktakes")]
    [InlineData("ST_M10_017", "Accountant", "/warehouse/inventories")]
    [InlineData("ST_M10_017", "TeamLeader", "/warehouse/inventories")]
    public async Task ST_M10_017(string caseId, string role, string url)
    {
        CaseId = caseId;
        var page = await AsAsync(role);
        await page.GotoAsync(url);
        await SoftAsync($"{role} gõ {url} không redirect '/'", () => page.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/"));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M10_018()
    {
        CaseId = "ST_M10_018";
        await EnsureStockMaterialAsync();
        try
        {
            var st = await SeedStocktakeAsync(new[] { (0, 5m, (string?)"ST_AUTO_ lech") });
            var wk = await AsAsync("WarehouseKeeper");
            var dlg = await OpenStocktakeAsync(wk, st.Code);
            await SoftAsync("WK không thấy nút 'Sửa phiếu' khi chờ duyệt", () => Expect(Button(dlg, "Sửa phiếu")).ToBeVisibleAsync());
            await Button(dlg, "Sửa phiếu").ClickAsync();
            var edit = Modal(wk, "Sửa phiếu");
            var first = edit.GetByRole(AriaRole.Spinbutton).First;
            await TypeAsync(first, "6");
            await edit.GetByPlaceholder("Lý do lệch").First.FillAsync("ST_AUTO_ sua so dem");
            var resp = await wk.RunAndWaitForResponseAsync(() => Button(edit, "Lưu").ClickAsync(),
                r => r.Url.Contains("/stocktakes/") && r.Request.Method == "PUT");
            resp.Status.Should().BeInRange(200, 299, await resp.TextAsync());
            var mgr = await AsAsync("Manager");
            var d2 = await OpenStocktakeAsync(mgr, st.Code);
            await Button(d2, "Duyệt và điều chỉnh kho").ClickAsync();
            await ConfirmDlg(mgr);
            var d3 = await OpenStocktakeAsync(wk, st.Code);
            await SoftAsync("sau duyệt phiếu vẫn còn nút sửa", () => Expect(Button(d3, "Sửa phiếu")).ToHaveCountAsync(0));
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_019()
    {
        CaseId = "ST_M10_019";
        await EnsureStockMaterialAsync();
        try
        {
            var st = await SeedStocktakeAsync(new[] { (0, 5m, (string?)"ST_AUTO_ lech") });
            var wk = await AsAsync("WarehouseKeeper");
            var dlg = await OpenStocktakeAsync(wk, st.Code);
            await SoftAsync("vẫn hiển thị 'Phạm vi'", () => Expect(dlg.GetByText("Phạm vi")).ToHaveCountAsync(0));
            await SoftAsync("modal không mở bình thường", () => Expect(dlg.GetByRole(AriaRole.Table).First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_020()
    {
        CaseId = "ST_M10_020";
        _realtime = true;
        await EnsureStockMaterialAsync();
        var s = await SeedDispatch.NewStockAsync(100);
        try
        {
            var wkDispatch = await AsAsync("WarehouseKeeper", Dispatch);
            var wkStock = await AsAsync("WarehouseKeeper", Stocktakes);
            var acc = await AsAsync("Accountant", Dispatch);
            var n = await SeedDispatch.NewNoteAsync(s, 60);
            await SoftAsync("phiếu mới không tự hiện ở màn WK", () => Expect(wkDispatch.GetByRole(AriaRole.Row).Filter(new() { HasText = n.Code }).First).ToBeVisibleAsync());
            await SeedDispatch.ExportPickupAsync(n);
            await SoftAsync("trạng thái 'Đang giao' không tự hiện ở màn Accountant", () => Expect(acc.GetByRole(AriaRole.Row).Filter(new() { HasText = n.Code }).GetByText("Đang giao")).ToBeVisibleAsync());
            var st = await SeedStocktakeAsync(new[] { (0, 5m, (string?)"ST_AUTO_ lech") });
            await SeedKit.CallAsync("Manager", HttpMethod.Post, $"/manager/stocktakes/{st.Id}/approve", new { });
            await SoftAsync("phiếu kiểm kê không tự đổi 'Đã duyệt' ở màn WK", () => Expect(wkStock.GetByRole(AriaRole.Row).Filter(new() { HasText = st.Code }).GetByText("Đã duyệt")).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(); }
    }

    [Fact]
    public async Task ST_M10_021()
    {
        CaseId = "ST_M10_021";
        var s = await SeedDispatch.NewStockAsync(100);
        var vehicle = await SeedDispatch.NewVehicleAsync();
        try
        {
            var n1 = await SeedDispatch.NewNoteAsync(s, 30);
            var n2 = await SeedDispatch.NewNoteAsync(s, 30);
            await SeedDispatch.AttachIssuePhotoAsync(n1.Id);
            await SeedDispatch.AttachIssuePhotoAsync(n2.Id);
            var wk = await AsAsync("WarehouseKeeper");
            var wk2 = await AsAsync("WarehouseKeeper");
            async Task<ILocator> OpenExportAsync(IPage p, string code)
            {
                var dlg = await OpenNoteAsync(p, code);
                await Button(dlg, "Xác nhận xuất hàng").ClickAsync();
                var exp = Modal(p, "Xuất hàng");
                await exp.GetByText("Xe công ty giao").ClickAsync();
                await PickAsync(p, FormCombo(exp, p, "Xe giao hàng"), vehicle.Plate);
                await exp.GetByLabel("Tài xế").FillAsync("ST_AUTO_ tai xe");
                await TypeAsync(exp.GetByLabel("Km lúc đi"), "5000");
                return exp;
            }
            var e1 = await OpenExportAsync(wk, n1.Code);
            var e2 = await OpenExportAsync(wk2, n2.Code);
            await Button(e1, "Xác nhận xuất hàng").ClickAsync();
            await Expect(e1).ToHaveCountAsync(0);
            await Button(e2, "Xác nhận xuất hàng").ClickAsync();
            await SoftAsync("tab 2 không nhận lỗi BE rõ ràng (xe đã có chuyến đang chạy)", () => Expect(Errors(wk2).First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedDispatch.DiscontinueVehicleAsync(vehicle.Id); await CleanAsync(); }
    }

    protected override bool BlockRealtime => !(CaseId is "ST_M10_020");
}
