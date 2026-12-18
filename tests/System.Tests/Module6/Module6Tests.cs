using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright;
using static System.Tests.UiKit;
using static System.Tests.Module6.SeedWarehouse;

namespace System.Tests.Module6;

/// <summary>Module 6 — Kho NVL: hạ tầng chung, danh mục NVL, NVL của đơn, đơn mua, chặn quyền.</summary>
[TestCaseOrderer("System.Tests.AlphabeticalOrderer", "System.Tests")]
[Collection("SequentialState")]
public partial class Module6Tests : StBase, IClassFixture<Module6Fixture>
{
    private const string Materials = "/warehouse/materials";
    private const string Incoming = "/warehouse/incoming-materials";
    private const string Receipts = "/warehouse/material-receipts";
    private const string Shorts = "/warehouse/short-deliveries";
    private const string Issues = "/warehouse/material-issues";
    private const string Returns = "/warehouse/material-returns";
    private const string WK = "WarehouseKeeper";

    private readonly Module6Fixture _fx;

    public Module6Tests(Module6Fixture fx)
    {
        fx.EnsureSeeded();
        _fx = fx;
    }

    // ---------------------------------------------------------------- helper

    private static ILocator Add(IPage p) => Btn(p, "Thêm mới");
    private static ILocator Dlg(IPage p) => p.GetByRole(AriaRole.Dialog).Last;
    private static ILocator Combo(ILocator dlg, string label) =>
        dlg.Locator(".ant-form-item").Filter(new() { HasText = label }).GetByRole(AriaRole.Combobox).First;

    private static async Task ChooseAsync(IPage p, ILocator combo, string text)
    {
        try { await combo.ClickAsync(new() { Timeout = 3000 }); }
        catch (TimeoutException) { await combo.FocusAsync(); await combo.PressAsync("ArrowDown"); }
        if (await combo.IsEditableAsync()) await combo.FillAsync(text);
        await Options(p).Filter(new() { HasText = text }).First.ClickAsync();
    }

    private static async Task<ILocator> SearchRowAsync(IPage p, string code)
    {
        var box = p.GetByPlaceholder("Tìm theo mã, tên...").First;
        await box.FillAsync(code);
        await box.PressAsync("Enter");
        return p.GetByRole(AriaRole.Row).Filter(new() { HasText = code }).First;
    }

    /// <summary>Mở chi tiết một phiếu từ danh sách.</summary>
    private static async Task<ILocator> OpenDocAsync(IPage p, string url, string code)
    {
        await GoAsync(p, url);
        var row = await SearchRowAsync(p, code);
        await row.GetByRole(AriaRole.Button, new() { Name = "Xem" }).ClickAsync();
        var dlg = p.GetByRole(AriaRole.Dialog).First;
        await Expect(dlg.GetByText(code).First).ToBeVisibleAsync();
        return dlg;
    }

    private static async Task ConfirmIfAskedAsync(IPage p)
    {
        var ok = p.Locator(".ant-modal-confirm-btns:visible, .ant-popconfirm-buttons:visible").GetByRole(AriaRole.Button).Last;
        try { await ok.ClickAsync(new() { Timeout = 3000 }); }
        catch (TimeoutException) { }
    }

    private static ILocator FieldError(ILocator scope) => scope.Locator(".ant-form-item-explain-error").First;

    private Task NoToastErrorAsync(IPage p) => SoftAsync("trang trắng / treo", () => Expect(p.Locator(".app-page")).ToBeVisibleAsync());

    /// <summary>Bấm nút lưu và trả mã HTTP của request ghi; null = không gửi (FE chặn).</summary>
    private static async Task<int?> SendAsync(IPage p, string urlPart, Func<Task> act)
    {
        try
        {
            var r = await p.RunAndWaitForResponseAsync(act, x => x.Url.Contains(urlPart) && x.Request.Method is "POST" or "PUT" or "PATCH",
                new() { Timeout = 6000 });
            return r.Status;
        }
        catch (TimeoutException) { return null; }
    }

    private static List<string> TrackWrites(IPage p, string urlPart)
    {
        var sent = new List<string>();
        p.Request += (_, r) => { if (r.Url.Contains(urlPart) && r.Method is not "GET" and not "OPTIONS") sent.Add(r.Method + " " + r.Url); };
        return sent;
    }

    private async Task MustNotSendAsync(List<string> sent) =>
        await SoftAsync("FE vẫn gửi request ghi", () => Task.Run(() => sent.Should().BeEmpty()));

    private async Task<(IPage, ILocator)> NewMaterialFormAsync()
    {
        var wk = await AsAsync(WK, Materials);
        await Add(wk).ClickAsync();
        return (wk, Dlg(wk));
    }

    private static async Task FillMaterialAsync(IPage p, ILocator dlg, string name, string type, string? width = null, string? unit = null, string? code = null)
    {
        if (code is not null) await dlg.GetByLabel("Mã NVL").FillAsync(code);
        await dlg.GetByLabel("Tên NVL").FillAsync(name);
        await ChooseAsync(p, Combo(dlg, "Loại"), type);
        if (width is not null) await TypeAsync(dlg.GetByLabel("Khổ vải (m)"), width);
        if (unit is not null) await dlg.GetByLabel("Đơn vị tính").FillAsync(unit);
    }

    // ---------------------------------------------------------------- danh mục NVL

    [Fact]
    public async Task ST_M6_001()
    {
        CaseId = "ST_M6_001";
        var name = "ST_AUTO_ Vai kate " + Next();
        var (wk, dlg) = await NewMaterialFormAsync();
        await FillMaterialAsync(wk, dlg, name, "Vải", width: "1,5");
        await dlg.GetByLabel("Màu NVL").FillAsync("Trắng");
        await SoftAsync("ô Đơn vị tính không khóa giá trị 'm'", async () =>
        {
            await Expect(dlg.GetByLabel("Đơn vị tính")).ToHaveValueAsync("m");
            await Expect(dlg.GetByLabel("Đơn vị tính")).ToBeDisabledAsync();
        });
        await Button(dlg, "Lưu").ClickAsync();
        await SoftAsync("thiếu toast 'Đã lưu NVL.'", () => AssertToastAsync(wk, "Đã lưu NVL."));
        await SoftAsync("modal không đóng", () => Expect(dlg).ToBeHiddenAsync());
        await GoAsync(wk, Materials);
        var row = await SearchRowAsync(wk, name);
        await SoftAsync("sau F5 thiếu mã V-xxxx / khổ 1,5 / màu", async () =>
        {
            await Expect(row).ToContainTextAsync(new Regex(@"V-\d{4}"));
            await Expect(row).ToContainTextAsync("1,5");
            await Expect(row).ToContainTextAsync("Trắng");
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_002()
    {
        CaseId = "ST_M6_002";
        var existing = await MaterialAsync("TRIM", "PL");
        var (wk, dlg) = await NewMaterialFormAsync();
        await FillMaterialAsync(wk, dlg, "ST_AUTO_ trung ma", "Phụ liệu", unit: "cái", code: existing.Code.ToLowerInvariant());
        await SoftAsync("ô mã không tự viết hoa", () => Expect(dlg.GetByLabel("Mã NVL")).ToHaveValueAsync(existing.Code));
        await Button(dlg, "Lưu").ClickAsync();
        await SoftAsync("lỗi trùng không gắn vào ô Mã NVL", () => Expect(dlg.Locator(".ant-form-item").Filter(new() { HasText = "Mã NVL" }).Locator(".ant-form-item-explain-error")).ToBeVisibleAsync());
        await SoftAsync("modal bị đóng", () => Expect(dlg).ToBeVisibleAsync());
        await GoAsync(wk, Materials);
        await SearchRowAsync(wk, existing.Code);
        await SoftAsync("danh mục có dòng trùng", () => Expect(wk.GetByRole(AriaRole.Row).Filter(new() { HasText = existing.Code })).ToHaveCountAsync(1));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_003()
    {
        CaseId = "ST_M6_003";
        var name = "ST_AUTO_ kho 4m " + Next();
        var (wk, dlg) = await NewMaterialFormAsync();
        await FillMaterialAsync(wk, dlg, name, "Vải", width: "4");
        await SoftAsync("nút Lưu bị khóa dù FE chỉ cảnh báo", () => Expect(Button(dlg, "Lưu")).ToBeEnabledAsync());
        var status = await SendAsync(wk, "/materials", () => Button(dlg, "Lưu").ClickAsync());
        if (status is >= 200 and < 300) await SoftAsync("lệch pha: BE chấp nhận khổ vải 4 m", () => Task.Run(() => status.Should().BeGreaterThanOrEqualTo(400)));
        else await SoftAsync("BE từ chối nhưng không có toast / lỗi trường", () => Expect(Errors(wk).First).ToBeVisibleAsync());
        await GoAsync(wk, Materials);
        await SearchRowAsync(wk, name);
        await SoftAsync("sau F5 có NVL khổ 4 m", () => Expect(wk.GetByRole(AriaRole.Row).Filter(new() { HasText = name })).ToHaveCountAsync(0));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_004()
    {
        CaseId = "ST_M6_004";
        var name = "ST_AUTO_ kho 001 " + Next();
        var (wk, dlg) = await NewMaterialFormAsync();
        await FillMaterialAsync(wk, dlg, name, "Vải", width: "0,01");
        await Button(dlg, "Lưu").ClickAsync();
        await SoftAsync("khổ 0,01: thiếu toast 'Đã lưu NVL.'", () => AssertToastAsync(wk, "Đã lưu NVL."));
        await GoAsync(wk, Materials);
        await Add(wk).ClickAsync();
        dlg = Dlg(wk);
        await FillMaterialAsync(wk, dlg, name + " b", "Vải", width: "0");
        // Đã đo: gõ 0 được app nâng lên 0,01 (min) khi rời ô, không báo lỗi, Lưu vẫn mở
        await SoftAsync("khổ 0 phải được nâng thành 0,01", async () =>
        {
            await Expect(dlg.Locator("input#widthM")).ToHaveValueAsync("0,01");
            await Expect(Button(dlg, "Lưu")).ToBeEnabledAsync();
        });
        await GoAsync(wk, Materials);
        await SearchRowAsync(wk, name);
        await SoftAsync("sau F5 không đúng một NVL khổ 0,01", async () =>
        {
            var rows = wk.GetByRole(AriaRole.Row).Filter(new() { HasText = name });
            await Expect(rows).ToHaveCountAsync(1);
            await Expect(rows).ToContainTextAsync("0,01");
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_005()
    {
        CaseId = "ST_M6_005";
        var (wk, dlg) = await NewMaterialFormAsync();
        var sent = TrackWrites(wk, "/materials");
        await dlg.GetByLabel("Tên NVL").FillAsync("    ");
        await SoftAsync("thiếu 'Vui lòng nhập thông tin này.'", () => Expect(dlg.GetByText("Vui lòng nhập thông tin này.").First).ToBeVisibleAsync());
        await SoftAsync("nút Lưu không disabled", () => Expect(Button(dlg, "Lưu")).ToBeDisabledAsync());
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_006()
    {
        CaseId = "ST_M6_006";
        var (m, ord) = await StockAsync(50, "TRIM");   // có tồn trong đơn: nếu vẫn chọn được thì mới là lỗi
        var wk = await AsAsync(WK, Materials);
        var row = await SearchRowAsync(wk, m.Code);
        await row.GetByRole(AriaRole.Button, new() { Name = "Ngừng dùng" }).ClickAsync();
        await ConfirmIfAskedAsync(wk);
        await SoftAsync("thiếu toast 'Đã cập nhật trạng thái NVL.'", () => AssertToastAsync(wk, "Đã cập nhật trạng thái NVL."));
        await SoftAsync("nút không đổi thành 'Dùng lại'", () => Expect(row.GetByRole(AriaRole.Button, new() { Name = "Dùng lại" })).ToBeVisibleAsync());
        await GoAsync(wk, Materials);
        row = await SearchRowAsync(wk, m.Code);
        await SoftAsync("sau F5 trạng thái không giữ", () => Expect(row).ToContainTextAsync("Ngừng dùng"));
        await GoAsync(wk, Issues);
        await Add(wk).ClickAsync();
        var dlg = Dlg(wk);
        await ChooseAsync(wk, Combo(dlg, "Tổ nhận"), "CAT");   // UI mới: nút Thêm NVL chỉ bật sau khi chọn Tổ nhận và Đơn hàng
        await ChooseAsync(wk, Combo(dlg, "Đơn hàng"), ord.Code);
        await Btn(dlg, "Thêm NVL").ClickAsync();
        var combo = dlg.GetByRole(AriaRole.Row).GetByRole(AriaRole.Combobox).Last;
        await combo.ClickAsync();
        await combo.FillAsync(m.Code);
        await SoftAsync("NVL ngừng dùng vẫn chọn được khi lập phiếu cấp", () => Expect(Options(wk).Filter(new() { HasText = m.Code })).ToHaveCountAsync(0));
        SoftVerify();
    }

    [Theory]
    [InlineData("ST_M6_007", "TeamLeaderCutting", "/warehouse/materials")]
    [InlineData("ST_M6_043", "TeamLeader", "/warehouse/material-receipts|/warehouse/incoming-materials")]
    [InlineData("ST_M6_044", "Accountant", "/warehouse/short-deliveries|/warehouse/material-issues")]
    [InlineData("ST_M6_076", "Manager", "/warehouse/material-issues")]
    [InlineData("ST_M6_086", "TeamLeader", "/warehouse/material-returns")]
    public async Task RoleGuard(string caseId, string role, string urls)
    {
        CaseId = caseId;
        var p = await AsAsync(role);
        var data = new List<string>();
        p.Response += (_, r) => { if (r.Ok && !r.Url.Contains("/lookups/") && Regex.IsMatch(r.Url, "/(warehouse-keeper|admin)/(materials|material-receipts|incoming-materials|short-deliveries|material-issues|material-returns)(\\?|$|/)")) data.Add(r.Url); };
        foreach (var url in urls.Split('|'))
        {
            await GoAsync(p, url);
            await SoftAsync($"{url} không bị chuyển hướng", () => p.WaitForURLAsync(u => new Uri(u).AbsolutePath != url, new() { Timeout = 5000 }));
        }
        await SoftAsync("lộ dữ liệu kho", () => Task.Run(() => data.Should().BeEmpty()));
        SoftVerify();
    }

    // ---------------------------------------------------------------- NVL của đơn

    private async Task<(IPage, ILocator?)> OrderTabAsync(int orderId, string role = "Manager")
    {
        var page = await AsAsync(role, $"/{(role == "Admin" ? "admin" : "manager")}/orders/{orderId}?tab=materials");
        return (page, null);
    }

    /// <summary>Modal 'Thêm NVL ngoài' là bảng nhập (ô số không có label): chọn ô theo tiêu đề cột Số cần (cột 2) / Khách cấp (cột 3) của dòng dữ liệu.</summary>
    private static ILocator QtyCell(ILocator dlg, string header)
    {
        return dlg.GetByRole(AriaRole.Spinbutton).Nth(header == "Số cần" ? 0 : 1);
    }

    /// <summary>Ô chọn NVL của form đơn mua: các combobox đứng sau Nhà cung cấp và Đơn hàng.</summary>
    private static ILocator MaterialBox(ILocator dlg, int index) => dlg.GetByRole(AriaRole.Combobox).Nth(index + 2);

    private static async Task<ILocator> ExternalModalAsync(IPage p, Mat? m)
    {
        await Btn(p, "Thêm NVL ngoài").ClickAsync();
        var dlg = Dlg(p);
        if (m is not null) await ChooseAsync(p, dlg.GetByRole(AriaRole.Combobox).First, m.Code);
        return dlg;
    }

    [Fact]
    public async Task ST_M6_008()
    {
        CaseId = "ST_M6_008";
        var o = _fx.Order;
        var admin = await AsAsync("Admin");
        await admin.GotoAsync($"/warehouse/order-materials?orderId={o.Id}");
        await SoftAsync("không chuyển sang /admin/orders/O1?tab=materials", () => admin.WaitForURLAsync(u => u.Contains($"/admin/orders/{o.Id}?tab=materials")));
        await SoftAsync("tab NVL không mở", () => Expect(admin.GetByRole(AriaRole.Tab, new() { NameRegex = new Regex("NVL") })).ToHaveAttributeAsync("aria-selected", "true"));
        await admin.ReloadAsync();
        await SoftAsync("F5 không còn ở tab NVL", () => Expect(admin.GetByRole(AriaRole.Tab, new() { NameRegex = new Regex("NVL") })).ToHaveAttributeAsync("aria-selected", "true"));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_009()
    {
        CaseId = "ST_M6_009";
        var o = _fx.Order;
        var mgr = await AsAsync("Manager");
        await mgr.GotoAsync($"/warehouse/order-materials?orderId={o.Id}");
        await SoftAsync("không vào /manager/orders/O1?tab=materials", () => mgr.WaitForURLAsync(u => u.Contains($"/manager/orders/{o.Id}?tab=materials")));
        await mgr.GotoAsync("/warehouse/order-materials");
        await SoftAsync("không có orderId: không vào danh sách đơn", () => mgr.WaitForURLAsync(u => new Uri(u).AbsolutePath.EndsWith("/orders")));
        await NoToastErrorAsync(mgr);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_010()
    {
        CaseId = "ST_M6_010";
        var m = await MaterialAsync();
        var o = await OrderAsync();
        var (mgr, _) = await OrderTabAsync(o.Id);
        var dlg = await ExternalModalAsync(mgr, m);
        await TypeAsync(QtyCell(dlg, "Số cần"), "100,5");
        await TypeAsync(QtyCell(dlg, "Khách cấp"), "0");
        var note = dlg.GetByLabel("Ghi chú");
        if (await note.CountAsync() > 0) await note.First.FillAsync("ST_AUTO_ ghi chu");
        await Button(dlg, "Lưu").ClickAsync();
        await SoftAsync("thiếu toast 'Đã lưu NVL của đơn.'", () => AssertToastAsync(mgr, "Đã lưu NVL của đơn."));
        await mgr.ReloadAsync();
        await SoftAsync("sau F5 dòng không hiện Số cần 100,5", () => Expect(mgr.GetByRole(AriaRole.Row).Filter(new() { HasText = m.Code })).ToContainTextAsync("100,5"));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_011()
    {
        CaseId = "ST_M6_011";
        var m = await MaterialAsync();
        var o = await OrderAsync();
        var (mgr, _) = await OrderTabAsync(o.Id);
        var dlg = await ExternalModalAsync(mgr, m);
        var sent = TrackWrites(mgr, "/order-materials");
        await TypeAsync(QtyCell(dlg, "Số cần"), "0");
        await TypeAsync(QtyCell(dlg, "Khách cấp"), "0");
        if (await Button(dlg, "Lưu").IsEnabledAsync()) await Button(dlg, "Lưu").ClickAsync();
        await SoftAsync("thiếu 'Phải nhập số cần hoặc số khách cấp lớn hơn 0.'", () => Expect(dlg.GetByText("Phải nhập số cần hoặc số khách cấp lớn hơn 0.").First).ToBeVisibleAsync());
        // Đã đo: lỗi đỏ hiện nhưng nút Lưu vẫn mở; bấm Lưu không gửi gì đi (kiểm bằng MustNotSendAsync)
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_012()
    {
        CaseId = "ST_M6_012";
        var m = await MaterialAsync();
        var o = await OrderAsync();
        var (mgr, _) = await OrderTabAsync(o.Id);
        var dlg = await ExternalModalAsync(mgr, m);
        var sent = TrackWrites(mgr, "/order-materials");
        foreach (var bad in new[] { "1,2345", "100.000.001" })
        {
            var box = QtyCell(dlg, "Số cần");
            await TypeAsync(box, bad.Replace(".", ""));
            var value = await box.InputValueAsync();
            var clamped = value.Replace(".", "") != bad.Replace(".", "");
            if (clamped) continue;
            if (await Button(dlg, "Lưu").IsEnabledAsync()) await Button(dlg, "Lưu").ClickAsync();
            // Đã đo: giá trị vượt trần được giữ, cảnh báo nằm ở phần tử cảnh báo (không phải .ant-form-item-explain-error)
            await SoftAsync($"Số cần {bad} không báo 'Số cần tối đa 100.000.000.'", () => Expect(dlg.GetByText("Số cần tối đa 100.000.000.")).ToBeVisibleAsync(new() { Timeout = 4000 }));
        }
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_013()
    {
        CaseId = "ST_M6_013";
        var o = await OrderAsync((await MaterialAsync(), 10, 0));
        var (mgr, _) = await OrderTabAsync(o.Id);
        await mgr.GetByRole(AriaRole.Button, new() { Name = "Sửa", Exact = true }).First.ClickAsync();
        var dlg = Dlg(mgr);
        var sent = TrackWrites(mgr, "/order-materials");
        var note = dlg.GetByLabel("Ghi chú");
        await note.FillAsync(new string('G', 501));
        if ((await note.InputValueAsync()).Length > 500)
        {
            await SoftAsync("thiếu 'Ghi chú tối đa 500 ký tự.'", () => Expect(dlg.GetByText("Ghi chú tối đa 500 ký tự.")).ToBeVisibleAsync());
            await SoftAsync("nút Lưu không disabled", () => Expect(Button(dlg, "Lưu")).ToBeDisabledAsync());
        }
        else await SoftAsync("ô cắt cụt ở 500 ký tự, không hiện 'Ghi chú tối đa 500 ký tự.'", () => Expect(dlg.GetByText("Ghi chú tối đa 500 ký tự.")).ToBeVisibleAsync(new() { Timeout = 2000 }));
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    private async Task<(IPage, ILocator, Ord, List<string>)> DeliveryPlanAsync()
    {
        var o = await OrderAsync((await MaterialAsync(), 20, 20));
        var (mgr, _) = await OrderTabAsync(o.Id);
        await Btn(mgr, "Khai lịch giao").ClickAsync();
        var dlg = Dlg(mgr);
        return (mgr, dlg, o, TrackWrites(mgr, "customer-delivery"));
    }

    private static async Task FillPlanAsync(ILocator dlg, string first, string second)
    {
        await TypeAsync(dlg.GetByLabel("Số lần khách giao"), "2");
        var dates = dlg.GetByPlaceholder("dd/mm/yyyy");
        await DateAsync(dates.Nth(0), first);
        await DateAsync(dates.Nth(1), second);
    }

    [Fact]
    public async Task ST_M6_014()
    {
        CaseId = "ST_M6_014";
        var (_, dlg, _, sent) = await DeliveryPlanAsync();
        // Thứ tự như người dùng thật: nhập hợp lệ lần 1 < lần 2, rồi sửa lần 1 thành ngày sau lần 2.
        // (Nếu điền lần 2 sớm hơn lần 1 ngay từ đầu, bộ chọn ngày bỏ trống ô lần 2 mà không báo lỗi.)
        await FillPlanAsync(dlg, Vn(4), Vn(6));
        await DateAsync(dlg.GetByPlaceholder("dd/mm/yyyy").Nth(0), Vn(8));
        await SoftAsync("không báo lỗi 'không trước lần trước' ở lần 2", () => Expect(FieldError(dlg)).ToBeVisibleAsync());
        await SoftAsync("nút lưu không disabled", () => Expect(Button(dlg, "Lưu")).ToBeDisabledAsync());
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_015()
    {
        CaseId = "ST_M6_015";
        var (mgr, dlg, _, _) = await DeliveryPlanAsync();
        await FillPlanAsync(dlg, Vn(5), Vn(10));
        await Button(dlg, "Lưu").ClickAsync();
        await SoftAsync("thiếu toast 'Đã lưu lịch khách giao NVL của đơn.'", () => AssertToastAsync(mgr, "Đã lưu lịch khách giao NVL của đơn."));
        await mgr.ReloadAsync();
        await SoftAsync("sau F5 không hiện 2 ngày đã khai", async () =>
        {
            await Expect(mgr.GetByText(Vn(5)).First).ToBeVisibleAsync();
            await Expect(mgr.GetByText(Vn(10)).First).ToBeVisibleAsync();
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_016()
    {
        CaseId = "ST_M6_016";
        var o = await OrderAsync((await MaterialAsync(), 20, 20));
        await SeedKit.CallAsync("Manager", HttpMethod.Put, $"/manager/order-materials/customer-delivery/{o.Id}",
            new { deliveryCount = 2, deliveryDates = new[] { Iso(2), Iso(4) } });
        foreach (var qty in new[] { 5, 5 }) await ConfirmReceiptAsync((await ReceiptAsync(o, qty)).Id);
        var (mgr, _) = await OrderTabAsync(o.Id);
        await Btn(mgr, "Khai lịch giao").ClickAsync();
        var dlg = Dlg(mgr);
        var sent = TrackWrites(mgr, "customer-delivery");
        var count = dlg.GetByLabel("Số lần khách giao");
        await TypeAsync(count, "1");
        await SoftAsync("ô số lần không chặn ở tối thiểu 2 (đã nhận) / Lưu không disabled", async () =>
        {
            if (await count.InputValueAsync() == "2") return;
            await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
        });
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_017()
    {
        CaseId = "ST_M6_017";
        var mats = new List<(Mat, decimal, decimal)>();
        for (var i = 0; i < 5; i++) mats.Add((await MaterialAsync(), 10, 10));
        var o = await OrderAsync(mats.ToArray());
        // Dòng 3 đã nhận 8: sửa khách cấp xuống 1 sẽ bị BE từ chối
        var r = await Post(WK, "/warehouse-keeper/material-receipts", new
        {
            orderId = o.Id, source = "CUSTOMER", receiptDate = Iso(), note = "ST_AUTO_",
            lines = new[] { new { orderMaterialId = o.OmIds[2], acceptedQty = 8 } },
        });
        var receiptId = r.GetProperty("materialReceiptId").GetInt32();
        await SeedCutting.AttachAsync(WK, "MaterialReceipt", receiptId, "DocumentPhoto");
        await ConfirmReceiptAsync(receiptId);
        var (mgr, _) = await OrderTabAsync(o.Id);
        await Btn(mgr, "Sửa cả đơn").ClickAsync();
        for (var i = 0; i < 5; i++)
        {
            var row = mgr.GetByRole(AriaRole.Row).Filter(new() { HasText = mats[i].Item1.Code });
            await TypeAsync(row.GetByRole(AriaRole.Spinbutton).Nth(0), i == 2 ? "1" : "11");
            await TypeAsync(row.GetByRole(AriaRole.Spinbutton).Nth(1), i == 2 ? "1" : "11");
        }
        await mgr.GetByRole(AriaRole.Button, new() { NameRegex = new Regex(@"^Lưu( \(\d+ dòng đổi\))?$") }).Last.ClickAsync();
        await ConfirmIfAskedAsync(mgr);
        await SoftAsync("thiếu 'Đã lưu 2/5 dòng, dòng tiếp theo lỗi: …'", () => Expect(mgr.GetByText(new Regex("Đã lưu 2/5 dòng, dòng tiếp theo lỗi")).First).ToBeVisibleAsync());
        await NoToastErrorAsync(mgr);
        var after = (await Get("Manager", $"/manager/order-materials?orderId={o.Id}")).EnumerateArray()
            .ToDictionary(x => x.GetProperty("orderMaterialId").GetInt32(), x => x.GetProperty("requiredQty").GetDecimal());
        await SoftAsync("sau lưu: dòng 1–2 đổi, dòng 3–5 giữ cũ — sai", () => Task.Run(() =>
            o.OmIds.Select(id => after[id]).Should().Equal(11, 11, 10, 10, 10)));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_018()
    {
        CaseId = "ST_M6_018";
        var m = await MaterialAsync();
        var o = await OrderAsync((m, 20, 20));
        await ConfirmReceiptAsync((await ReceiptAsync(o, 5)).Id);
        var (mgr, _) = await OrderTabAsync(o.Id);
        var row = mgr.GetByRole(AriaRole.Row).Filter(new() { HasText = m.Code });
        await row.GetByRole(AriaRole.Button, new() { Name = "Xóa" }).ClickAsync();
        await ConfirmIfAskedAsync(mgr);
        await SoftAsync("không có message.error từ BE", () => Expect(mgr.Locator(".ant-message-error").First).ToBeVisibleAsync());
        await mgr.ReloadAsync();
        await SoftAsync("dòng bị mất", () => Expect(row).ToBeVisibleAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_019()
    {
        CaseId = "ST_M6_019";
        var o = await OrderAsync((await MaterialAsync(), 5, 0));
        var detail = await Get("Admin", $"/admin/customer-orders/{o.Id}");
        await Post("Admin", $"/admin/customer-orders/{o.Id}/cancel", new { reason = "ST_AUTO_ dong don", rowVer = detail.GetProperty("rowVer").GetString() });
        var (mgr, _) = await OrderTabAsync(o.Id);
        var sent = TrackWrites(mgr, "/order-materials");
        await Expect(mgr.GetByRole(AriaRole.Tab, new() { NameRegex = new Regex("NVL") })).ToBeVisibleAsync();
        foreach (var name in new[] { "Thêm theo mã hàng", "Thêm NVL ngoài", "Sửa cả đơn", "Nhập từ Excel", "Khai lịch giao" })
            await SoftAsync($"đơn đã đóng vẫn còn nút '{name}'", () => Expect(Btn(mgr, name)).ToHaveCountAsync(0, new() { Timeout = 3000 }));
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_020()
    {
        CaseId = "ST_M6_020";
        var o = _fx.Order;
        var wk = await AsAsync(WK);
        var leaked = new List<string>();
        wk.Response += (_, r) => { if (r.Ok && r.Url.Contains("order-materials")) leaked.Add(r.Url); };
        foreach (var url in new[] { $"/admin/orders/{o.Id}", $"/manager/orders/{o.Id}" })
        {
            await GoAsync(wk, url + "?tab=materials");
            await SoftAsync($"{url} không bị chuyển hướng", () => wk.WaitForURLAsync(u => new Uri(u).AbsolutePath != url, new() { Timeout = 5000 }));
        }
        await SoftAsync("lộ dữ liệu NVL của đơn", () => Task.Run(() => leaked.Should().BeEmpty()));
        SoftVerify();
    }

    // ---------------------------------------------------------------- đơn mua

    private async Task<(IPage, ILocator)> PurchaseFormAsync()
    {
        await SupplierAsync();
        var mgr = await AsAsync("Manager", Receipts);
        await Btn(mgr, "Tạo đơn mua").ClickAsync();
        var dlg = Dlg(mgr);
        await ChooseAsync(mgr, Combo(dlg, "Nhà cung cấp"), SupplierName);
        return (mgr, dlg);
    }

    private static async Task FillPurchaseHeaderAsync(IPage p, ILocator dlg, int times = 1)
    {
        await DateAsync(dlg.GetByLabel("Ngày đặt hàng"), Vn());
        await TypeAsync(dlg.GetByLabel("Số lần nhà cung cấp dự kiến giao"), times.ToString());
        var dates = dlg.GetByPlaceholder("dd/mm/yyyy");
        for (var i = 1; i <= times; i++) await DateAsync(dates.Nth(i), Vn(2 * i));
    }

    private static async Task FillPoLineAsync(IPage p, ILocator dlg, int index, Mat m, string qty, string price)
    {
        if (index >= await dlg.GetByRole(AriaRole.Combobox, new() { NameRegex = new Regex("NVL") }).CountAsync() && index > 0)
            await Btn(dlg, "Thêm dòng").ClickAsync();
        var material = MaterialBox(dlg, index);
        await material.ClickAsync();
        await material.FillAsync(m.Code);
        await Options(p).Filter(new() { HasText = m.Code }).First.ClickAsync();
        await TypeAsync(dlg.GetByLabel("Số mua").Nth(index), qty);
        await TypeAsync(dlg.GetByLabel("Đơn giá").Nth(index), price);
    }

    private async Task SubmitPurchaseAsync(IPage mgr, ILocator dlg)
    {
        await Button(dlg, "Lưu").ClickAsync();
        await SoftAsync("không hiện hộp 'Xác nhận tạo đơn mua?'", () => Expect(mgr.GetByText("Xác nhận tạo đơn mua?").First).ToBeVisibleAsync());
        await ConfirmIfAskedAsync(mgr);
        await SoftAsync("thiếu toast 'Đã tạo đơn mua NVL.'", () => AssertToastAsync(mgr, "Đã tạo đơn mua NVL."));
    }

    private async Task WkSeesPurchaseAsync(params Mat[] mats)
    {
        var wk = await AsAsync(WK, Incoming);
        await wk.GetByRole(AriaRole.Tab, new() { NameRegex = new Regex("Mua nhà cung cấp") }).ClickAsync();
        var search = wk.GetByPlaceholder("Tìm đơn mua, đơn hàng, nhà cung cấp, NVL");
        foreach (var m in mats)
        {
            await search.FillAsync(m.Code);
            await SoftAsync($"WK không thấy NVL {m.Code} ở tab 'Mua nhà cung cấp'", () => Expect(wk.GetByRole(AriaRole.Row).Filter(new() { HasText = m.Code }).First).ToBeVisibleAsync());
        }
    }

    [Fact]
    public async Task ST_M6_021()
    {
        CaseId = "ST_M6_021";
        var a = await MaterialAsync();
        var b = await MaterialAsync("TRIM");
        var (mgr, dlg) = await PurchaseFormAsync();
        await FillPurchaseHeaderAsync(mgr, dlg, 2);
        await FillPoLineAsync(mgr, dlg, 0, a, "50", "20000");
        await FillPoLineAsync(mgr, dlg, 1, b, "100", "1500");
        await SoftAsync("tổng tiền không phải 1.150.000", () => Expect(dlg.GetByTestId("purchase-order-total")).ToContainTextAsync("1.150.000"));
        await SubmitPurchaseAsync(mgr, dlg);
        await WkSeesPurchaseAsync(a, b);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_022()
    {
        CaseId = "ST_M6_022";
        var m = await MaterialAsync();
        var o = await OrderAsync((m, 100, 0));
        var (mgr, dlg) = await PurchaseFormAsync();
        await ChooseAsync(mgr, Combo(dlg, "Đơn hàng"), o.Code);
        await FillPurchaseHeaderAsync(mgr, dlg);
        await TypeAsync(dlg.GetByLabel("Số mua").First, "100");
        await TypeAsync(dlg.GetByLabel("Đơn giá").First, "900000000");
        await SoftAsync("không có Alert cảnh báo vượt mức chi", () => Expect(dlg.GetByText("Cảnh báo giá: vượt mức chi mua NVL của đơn hàng")).ToBeVisibleAsync());
        await SubmitPurchaseAsync(mgr, dlg);
        await WkSeesPurchaseAsync(m);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_023()
    {
        CaseId = "ST_M6_023";
        var m = await MaterialAsync();
        var (mgr, dlg) = await PurchaseFormAsync();
        var sent = TrackWrites(mgr, "/purchase-orders");
        await FillPurchaseHeaderAsync(mgr, dlg);
        await FillPoLineAsync(mgr, dlg, 0, m, "10", "0");
        await SoftAsync("thiếu 'Nhập đơn giá lớn hơn 0.'", () => Expect(dlg.GetByText("Nhập đơn giá lớn hơn 0.").First).ToBeVisibleAsync());
        var date = dlg.GetByLabel("Ngày đặt hàng");
        await DateAsync(date, Vn(1));
        await SoftAsync("ngày đặt tương lai không bị chặn", () => Expect(date).Not.ToHaveValueAsync(Vn(1)));
        await SoftAsync("nút OK không disabled", () => Expect(Button(dlg, "Lưu")).ToBeDisabledAsync());
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_024()
    {
        CaseId = "ST_M6_024";
        var name = "ST_AUTO_ Chun 2cm " + Next();
        var (mgr, dlg) = await PurchaseFormAsync();
        await FillPurchaseHeaderAsync(mgr, dlg);
        var material = MaterialBox(dlg, 0);
        await material.ClickAsync();
        await material.FillAsync(name);
        await Options(mgr).Filter(new() { HasText = name }).First.ClickAsync();
        await TypeAsync(dlg.GetByLabel("Số mua").First, "10");
        await TypeAsync(dlg.GetByLabel("Đơn giá").First, "1000");
        var sent = TrackWrites(mgr, "/purchase-orders");
        await SaveOrBlockedAsync(Button(dlg, "Lưu"), dlg);
        await SoftAsync("bỏ trống Đơn vị tính không bị chặn", () => Expect(FieldError(dlg)).ToBeVisibleAsync());
        await MustNotSendAsync(sent);
        await dlg.GetByPlaceholder("Đơn vị tính").FillAsync("m");
        await dlg.GetByPlaceholder("Đơn vị tính").PressAsync("Tab");
        await SubmitPurchaseAsync(mgr, dlg);
        var wk = await AsAsync(WK, Materials);
        var row = await SearchRowAsync(wk, name);
        await SoftAsync("danh mục không có NVL mới loại Phụ liệu", () => Expect(row).ToContainTextAsync("Phụ liệu"));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_025()
    {
        CaseId = "ST_M6_025";
        var wk = await AsAsync(WK, Receipts);
        await SoftAsync("không có nút 'Thêm mới'", () => Expect(Add(wk)).ToBeVisibleAsync());
        await SoftAsync("WK thấy nút 'Tạo đơn mua'", () => Expect(Btn(wk, "Tạo đơn mua")).ToHaveCountAsync(0));
        SoftVerify();
    }
}
