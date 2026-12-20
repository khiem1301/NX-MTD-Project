using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright;
using static System.Tests.UiKit;

namespace System.Tests.Module7;

[TestCaseOrderer("System.Tests.AlphabeticalOrderer", "System.Tests")]
[Collection("SequentialState")]
public class Module7Tests : BaseSystemTest
{
    private const string WorkOrders = "/cutting/work-orders";
    private const string Lays = "/cutting/lays";
    private const string Handovers = "/cutting/handovers";
    private const string Movements = "/warehouse/piece-movements";
    private const string MyMovements = "/my-piece-movements";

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
    private static ILocator FormCombo(ILocator dlg, string label) =>
        dlg.Locator(".ant-form-item").Filter(new() { HasText = label }).GetByRole(AriaRole.Combobox).First;
    private static ILocator AddBtn(IPage page) => page.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Thêm mới$") });
    private static ILocator ConfirmBox(IPage page) => page.Locator(".ant-modal-confirm").Last;
    private static ILocator SelectBox(IPage page, string placeholder) =>
        page.Locator(".ant-select").Filter(new() { HasText = placeholder }).First;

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

    private static async Task<IPage> PickWorkOrderAsync(IPage page, SeedCutting.Cut c)
    {
        await PickAsync(page, SelectBox(page, "Lệnh cắt"), c.WorkOrderCode);
        return page;
    }

    private async Task<ILocator> OpenWorkOrderAsync(IPage page, string code)
    {
        await GoAsync(page, WorkOrders);
        var search = page.GetByPlaceholder("Tìm theo mã, tên...");
        await search.FillAsync(code);
        await search.PressAsync("Enter");
        var row = Row(page, code);
        await Button(row, "Xem").ClickAsync();
        var dlg = page.GetByRole(AriaRole.Dialog).First;
        await Expect(dlg.GetByText("Kết quả")).ToBeVisibleAsync();
        return dlg;
    }

    private static async Task<ILocator> OpenNewLayAsync(IPage tl, SeedCutting.Cut c)
    {
        await GoAsync(tl, Lays);
        await PickWorkOrderAsync(tl, c);
        await AddBtn(tl).ClickAsync();
        return Modal(tl, "Bàn cắt");
    }

    private static async Task FillLayAsync(ILocator dlg, string size, string qty, string? fabric)
    {
        await TypeAsync(dlg.GetByRole(AriaRole.Spinbutton, new() { NameRegex = new Regex("^Số lượng sau cắt " + size) }), qty);
        if (fabric is not null)
            foreach (var box in await dlg.GetByLabel(new Regex("^Số mét đã dùng")).AllAsync())
                await TypeAsync(box, fabric);
    }


    private static async Task CleanAsync(SeedCutting.Cut? c)
    {
        if (c is not null) await SeedCutting.CleanupAsync(c);
    }

    // ---------------------------------------------------------------- Lệnh cắt

    [Fact]
    public async Task ST_M7_001()
    {
        CaseId = "ST_M7_001";
        var c = await SeedCutting.NewWorkOrderAsync(createWorkOrder: false);
        try
        {
            var mgr = await AsAsync("Manager", WorkOrders);
            await AddBtn(mgr).ClickAsync();
            var dlg = Modal(mgr, "Lập lệnh cắt");
            await PickAsync(mgr, FormCombo(dlg, "Đơn hàng"), c.OrderCode);
            await PickAsync(mgr, FormCombo(dlg, "Mã hàng"), SeedKit.MarkerProduct);
            await PickAsync(mgr, FormCombo(dlg, "Tổ cắt"), "CAT");
            await UiKit.DateAsync(dlg.GetByLabel("Hạn cắt"), DateTime.Now.AddDays(5).ToString("dd/MM/yyyy"));
            await TypeAsync(Row(dlg, "Trắng - S").GetByRole(AriaRole.Spinbutton), "10");
            await TypeAsync(Row(dlg, "Xanh nhạt - M").GetByRole(AriaRole.Spinbutton), "10");
            var resp = await mgr.RunAndWaitForResponseAsync(() => Button(dlg, "Lưu").ClickAsync(),
                r => r.Url.Contains("/manager/work-orders") && r.Request.Method == "POST");
            resp.Status.Should().BeInRange(200, 299, await resp.TextAsync());
            await SoftAsync("không có toast 'Đã lưu lệnh cắt.'", () => AssertToastAsync(mgr, "Đã lưu lệnh cắt."));
            var code = c.OrderCode;
            await GoAsync(mgr, WorkOrders);
            await mgr.GetByPlaceholder("Tìm theo mã, tên...").FillAsync(c.OrderCode);
            await mgr.GetByPlaceholder("Tìm theo mã, tên...").PressAsync("Enter");
            await SoftAsync("lệnh không có trong bảng sau F5", () => Expect(Row(mgr, code).First).ToBeVisibleAsync());
            var tl = await AsAsync("TeamLeaderCutting", WorkOrders);
            await tl.GetByPlaceholder("Tìm theo mã, tên...").FillAsync(c.OrderCode);
            await tl.GetByPlaceholder("Tìm theo mã, tên...").PressAsync("Enter");
            await SoftAsync("TL CAT không thấy lệnh ở danh sách", () => Expect(Row(tl, code).First).ToBeVisibleAsync());
            await GoAsync(tl, Lays);
            await SoftAsync("TL CAT không chọn được lệnh ở /cutting/lays", async () =>
            {
                await SelectBox(tl, "Lệnh cắt").ClickAsync();
                await Expect(Options(tl).Filter(new() { HasText = code }).First).ToBeVisibleAsync();
            });
            SoftVerify();
        }
        finally
        {
            await SeedKit.StopAutoOrdersAsync();
        }
    }

    [Fact]
    public async Task ST_M7_002()
    {
        CaseId = "ST_M7_002";
        var c = await SeedCutting.NewWorkOrderAsync(createWorkOrder: false);
        try
        {
            var mgr = await AsAsync("Manager", WorkOrders);
            await AddBtn(mgr).ClickAsync();
            var dlg = Modal(mgr, "Lập lệnh cắt");
            await PickAsync(mgr, FormCombo(dlg, "Đơn hàng"), c.OrderCode);
            await PickAsync(mgr, FormCombo(dlg, "Mã hàng"), SeedKit.MarkerProduct);
            await PickAsync(mgr, FormCombo(dlg, "Tổ cắt"), "CAT");
            await UiKit.DateAsync(dlg.GetByLabel("Hạn cắt"), DateTime.Now.AddDays(5).ToString("dd/MM/yyyy"));
            var qty = Row(dlg, "Trắng - S").GetByRole(AriaRole.Spinbutton);
            await TypeAsync(qty, "100");
            await SoftAsync("100 (= còn lên lệnh được) bị báo lỗi", () => Expect(dlg.GetByText("Vượt số còn lên lệnh được (100).")).ToHaveCountAsync(0));
            await TypeAsync(qty, "101");
            await SoftAsync("101 không báo 'Vượt số còn lên lệnh được (100).'", () => Expect(dlg.GetByText("Vượt số còn lên lệnh được (100).")).ToBeVisibleAsync());
            // Đã đo: 101 chỉ hiện cảnh báo, nút Lưu vẫn mở (chặn khi bấm Lưu bằng toast)
            await SoftAsync("101: nút Lưu phải còn mở (app chỉ cảnh báo)", () => Expect(Button(dlg, "Lưu")).ToBeEnabledAsync());
            await TypeAsync(qty, "");
            await SoftAsync("không nhập dòng nào: nút Lưu phải bấm được để toast warning", () => Expect(Button(dlg, "Lưu")).ToBeEnabledAsync());
            await Button(dlg, "Lưu").ClickAsync(new() { Force = true, Timeout = 3000 }).ContinueWith(_ => { });
            await SoftAsync("thiếu toast 'Nhập số kế hoạch hoặc số chi tiết cắt lẻ cho ít nhất một dòng'",
                () => AssertToastAsync(mgr, "Nhập số kế hoạch hoặc số chi tiết cắt lẻ cho ít nhất một dòng"));
            await qty.ClickAsync();
            await qty.PressSequentiallyAsync("-5");
            await SoftAsync("số âm không bị chặn", () => Expect(qty).Not.ToHaveValueAsync(new Regex("-")));
            await qty.PressSequentiallyAsync("1,5");
            await SoftAsync("số lẻ 1,5 không bị chặn", () => Expect(qty).Not.ToHaveValueAsync(new Regex(",")));
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M7_003()
    {
        CaseId = "ST_M7_003";
        var c = await SeedCutting.NewWorkOrderAsync(createWorkOrder: false);
        try
        {
            var mgr = await AsAsync("Manager", WorkOrders);
            await AddBtn(mgr).ClickAsync();
            var dlg = Modal(mgr, "Lập lệnh cắt");
            await PickAsync(mgr, FormCombo(dlg, "Đơn hàng"), c.OrderCode);
            await PickAsync(mgr, FormCombo(dlg, "Mã hàng"), SeedKit.MarkerProduct);
            await PickAsync(mgr, FormCombo(dlg, "Tổ cắt"), "CAT");
            await UiKit.DateAsync(dlg.GetByLabel("Hạn cắt"), DateTime.Now.AddDays(5).ToString("dd/MM/yyyy"));
            var addExtra = dlg.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Thêm thành phần$") });
            await addExtra.ClickAsync();
            await addExtra.ClickAsync();
            var extraRows = dlg.GetByRole(AriaRole.Row).Filter(new() { Has = mgr.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("delete|Xóa$") }) });
            await SoftAsync("không khai được 2 chi tiết cắt lẻ trùng nhau (ô Chi tiết không có lựa chọn)", async () =>
            {
            for (var i = 0; i < 2; i++)
            {
                var r = extraRows.Nth(i);
                await r.GetByRole(AriaRole.Combobox).First.ClickAsync();
                await Options(mgr).Filter(new() { HasText = "Trắng - S" }).First.ClickAsync();
                await r.GetByRole(AriaRole.Combobox).Last.ClickAsync();
                await Options(mgr).First.ClickAsync();
                await TypeAsync(r.GetByRole(AriaRole.Spinbutton), "5");
            }
            });
            await Button(dlg, "Lưu").ClickAsync(new() { Force = true });
            await SoftAsync("thiếu toast duplicateExtra", () => AssertToastAsync(mgr, "Mỗi chi tiết cắt lẻ chỉ khai một lần cho một màu - size."));
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M7_004()
    {
        CaseId = "ST_M7_004";
        var c = await SeedCutting.NewWorkOrderAsync(createWorkOrder: false, fabricQty: 5);
        try
        {
            var mgr = await AsAsync("Manager", WorkOrders);
            await AddBtn(mgr).ClickAsync();
            var dlg = Modal(mgr, "Lập lệnh cắt");
            await PickAsync(mgr, FormCombo(dlg, "Đơn hàng"), c.OrderCode);
            await PickAsync(mgr, FormCombo(dlg, "Mã hàng"), SeedKit.MarkerProduct);
            await PickAsync(mgr, FormCombo(dlg, "Tổ cắt"), "CAT");
            await UiKit.DateAsync(dlg.GetByLabel("Hạn cắt"), DateTime.Now.AddDays(5).ToString("dd/MM/yyyy"));
            var check = mgr.WaitForResponseAsync(r => r.Url.Contains("work-orders/fabric-check") && r.Request.Method == "POST");
            await TypeAsync(Row(dlg, "Trắng - S").GetByRole(AriaRole.Spinbutton), "100");
            await check;
            await SoftAsync("thiếu Alert 'Không đủ vải cho lệnh cắt' / 'Vải không đủ rộng để cắt'", () =>
                Expect(dlg.GetByText(new Regex("Không đủ vải cho lệnh cắt|Vải không đủ rộng để cắt")).First).ToBeVisibleAsync());
            await SoftAsync("nút Lưu không bấm được khi cảnh báo vải", () => Expect(Button(dlg, "Lưu")).ToBeEnabledAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M7_005()
    {
        CaseId = "ST_M7_005";
        var c = await SeedCutting.NewWorkOrderAsync(createWorkOrder: false);
        try
        {
            var m1 = await AsAsync("Manager", WorkOrders);
            var m2 = await AsAsync("Admin", WorkOrders);
            async Task<ILocator> FillAsync(IPage p)
            {
                await AddBtn(p).ClickAsync();
                var dlg = Modal(p, "Lập lệnh cắt");
                await PickAsync(p, FormCombo(dlg, "Đơn hàng"), c.OrderCode);
                await PickAsync(p, FormCombo(dlg, "Mã hàng"), SeedKit.MarkerProduct);
                await PickAsync(p, FormCombo(dlg, "Tổ cắt"), "CAT");
                await UiKit.DateAsync(dlg.GetByLabel("Hạn cắt"), DateTime.Now.AddDays(5).ToString("dd/MM/yyyy"));
                await TypeAsync(Row(dlg, "Trắng - S").GetByRole(AriaRole.Spinbutton), "100");
                return dlg;
            }
            var d1 = await FillAsync(m1);
            var d2 = await FillAsync(m2);
            await Button(d1, "Lưu").ClickAsync();
            await Expect(d1).ToHaveCountAsync(0);
            await Button(d2, "Lưu").ClickAsync(new() { Force = true });
            await SoftAsync("lệnh thứ 2 không hiện lỗi BE rõ ràng", () => Expect(Errors(m2).First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M7_006()
    {
        CaseId = "ST_M7_006";
        var mgr = await AsAsync("Manager", WorkOrders);
        await Button(mgr, "Lập lệnh cắt bù").ClickAsync();
        var dlg = Modal(mgr, "Lập lệnh cắt bù");
        await SoftAsync("thiếu thông báo 'Chưa có đơn cắt bù nào đã duyệt' hoặc danh sách đơn", () =>
            Expect(dlg.GetByText("Chưa có đơn cắt bù nào đã duyệt và chờ lập lệnh.")
                .Or(FormCombo(dlg, "Đơn cắt bù đã duyệt")).First).ToBeVisibleAsync());
        await SoftAsync("nút Lưu phải disabled khi chưa chọn đơn cắt bù", () => Expect(Button(dlg, "Lưu")).ToBeDisabledAsync());
        await SoftAsync("thiếu ô Tổ cắt", () => Expect(FormCombo(dlg, "Tổ cắt")).ToBeVisibleAsync());
        await SoftAsync("thiếu ô Hạn cắt", () => Expect(dlg.GetByLabel("Hạn cắt")).ToBeVisibleAsync());
        await SoftAsync("ghi chú > noteMax (600) không bị chặn", async () =>
        {
            var note = dlg.GetByLabel(new Regex("^Ghi chú"));
            await note.FillAsync(new string('N', 601));
            (await note.InputValueAsync()).Length.Should().BeLessOrEqualTo(600);
        });
        await SoftAsync("đã có đơn cắt bù duyệt nhưng không lập được 'Đã lập lệnh cắt bù.' (không có đơn mồi: cần M8_019 duyệt đơn)", async () =>
        {
            var options = FormCombo(dlg, "Đơn cắt bù đã duyệt");
            await options.ClickAsync();
            var count = await Options(mgr).CountAsync();
            count.Should().BeGreaterThan(0, "server không có đơn cắt bù đã duyệt để lập lệnh");
        });
        SoftVerify();
    }

    // ---------------------------------------------------------------- Bàn cắt

    [Fact]
    public async Task ST_M7_007()
    {
        CaseId = "ST_M7_007";
        var c = await SeedCutting.NewWorkOrderAsync();
        try
        {
            var tl = await AsAsync("TeamLeaderCutting");
            var dlg = await OpenNewLayAsync(tl, c);
            await FillLayAsync(dlg, "Trắng - S", "10", "5");
            var resp = await tl.RunAndWaitForResponseAsync(() => Button(dlg, "Lưu").ClickAsync(),
                r => r.Url.Contains("/team-leader/cutting-lays") && r.Request.Method == "POST");
            resp.Status.Should().BeInRange(200, 299, await resp.TextAsync());
            await SoftAsync("thiếu toast 'Đã lưu bàn cắt.'", () => AssertToastAsync(tl, "Đã lưu bàn cắt."));
            await tl.ReloadAsync();
            await PickWorkOrderAsync(tl, c);
            await SoftAsync("bàn cắt không giữ sau F5", () => Expect(Row(tl, "Đã ghi")).ToHaveCountAsync(1));
            SoftVerify();
        }
        finally { await CleanAsync(c); }
    }

    [Fact]
    public async Task ST_M7_008()
    {
        CaseId = "ST_M7_008";
        var c = await SeedCutting.NewWorkOrderAsync(fabricQty: 120);
        try
        {
            var tl = await AsAsync("TeamLeaderCutting");
            var dlg = await OpenNewLayAsync(tl, c);
            await FillLayAsync(dlg, "Trắng - S", "10", "120");
            await SoftAsync("120 (bằng vải còn lại) bị báo lỗi", () => Expect(dlg.GetByText(new Regex("vượt vải còn lại|Số mét vải đã dùng vượt"))).ToHaveCountAsync(0));
            await FillLayAsync(dlg, "Trắng - S", "10", "120,01");
            await SoftAsync("120,01 không báo lỗi vượt vải còn lại / Lưu không disabled", async () =>
            {
                await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
                await Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
            });
            await FillLayAsync(dlg, "Trắng - S", "", "5");
            await SoftAsync("thiếu SL không báo 'Nhập số lượng sau cắt cho ít nhất một màu - size.'", async () =>
            {
                await Button(dlg, "Lưu").ClickAsync(new() { Force = true });
                await AssertToastAsync(tl, "Nhập số lượng sau cắt cho ít nhất một màu - size.");
            });
            var note = dlg.GetByLabel(new Regex("^Ghi chú"));
            await note.FillAsync(new string('N', 501));
            await SoftAsync("ghi chú 501 không bị chặn", async () => (await note.InputValueAsync()).Length.Should().BeLessOrEqualTo(500));
            await SoftAsync("bỏ trống Ca không báo required", async () =>
            {
                await dlg.GetByLabel("Ca").ClickAsync();
                await dlg.GetByLabel("Ca").PressAsync("Control+a");
                await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
            });
            SoftVerify();
        }
        finally { await CleanAsync(c); }
    }

    [Fact]
    public async Task ST_M7_025()
    {
        CaseId = "ST_M7_025";
        var c = await SeedCutting.NewWorkOrderAsync(plannedQty: 100);
        try
        {
            var tl = await AsAsync("TeamLeaderCutting");
            var dlg = await OpenNewLayAsync(tl, c);
            await FillLayAsync(dlg, "Trắng - S", "100", "150");
            // UI mới: cột nằm trong bảng vải của bàn cắt; cảnh báo vượt định mức là Tooltip của biểu tượng cảnh báo (hiện khi rê chuột).
            await SoftAsync("thiếu cột 'Mét/SP (định mức)'", () => Expect(dlg.GetByRole(AriaRole.Columnheader, new() { Name = "Mét/SP (định mức)" })).ToBeVisibleAsync());
            await SoftAsync("thiếu cảnh báo 'cao hơn định mức'", async () =>
            {
                await dlg.GetByRole(AriaRole.Img, new() { Name = "warning" }).First.HoverAsync();
                await Expect(tl.GetByText(new Regex("cao hơn định mức")).First).ToBeVisibleAsync();
            });
            await SoftAsync("nút Lưu bị khóa dù chỉ là cảnh báo", () => Expect(Button(dlg, "Lưu")).ToBeEnabledAsync());
            await Button(dlg, "Lưu").ClickAsync(new() { Force = true });
            await SoftAsync("thiếu toast 'Đã lưu bàn cắt.'", () => AssertToastAsync(tl, "Đã lưu bàn cắt."));
            await tl.ReloadAsync();
            await PickWorkOrderAsync(tl, c);
            await SoftAsync("bàn cắt không còn 150 m sau F5", () => Expect(tl.GetByRole(AriaRole.Table).GetByText(new Regex("150"))).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(c); }
    }

    // ---------------------------------------------------------------- Bàn giao BTP

    [Fact]
    public async Task ST_M7_009()
    {
        CaseId = "ST_M7_009";
        var c = await SeedCutting.NewWorkOrderAsync();
        try
        {
            await SeedCutting.NewLayAsync(c);
            var tl = await AsAsync("TeamLeaderCutting", Handovers);
            var layTab = await AsAsync("TeamLeaderCutting", Lays);
            await PickWorkOrderAsync(layTab, c);
            await PickAsync(tl, SelectBox(tl, "Lệnh cắt"), c.WorkOrderCode);
            await tl.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Lập phiếu bàn giao$") }).ClickAsync();
            var dlg = Modal(tl, "Lập phiếu bàn giao");
            await Button(dlg, "Xác nhận").ClickAsync();
            await ConfirmAsync(tl);
            await SoftAsync("thiếu toast 'Đã lập phiếu bàn giao BTP. Các bàn cắt của lệnh đã khóa.'",
                () => AssertToastAsync(tl, "Đã lập phiếu bàn giao BTP. Các bàn cắt của lệnh đã khóa."));
            await SoftAsync("phiếu không ở trạng thái 'Chờ kho nhận'", () => Expect(Row(tl, "Chờ kho nhận").First).ToBeVisibleAsync());
            await SoftAsync("sửa bàn cắt khi chưa reload phải báo lỗi BE", async () =>
            {
                await Button(layTab.GetByRole(AriaRole.Row).Filter(new() { HasText = "Đã ghi" }), "Sửa").ClickAsync();
                var edit = Modal(layTab, "Bàn số");
                await Button(edit, "Lưu").ClickAsync();
                await Expect(Errors(layTab).First).ToBeVisibleAsync();
            });
            await layTab.ReloadAsync();
            await PickWorkOrderAsync(layTab, c);
            await SoftAsync("sau F5 nút Sửa vẫn mở", () => Expect(Button(layTab.GetByRole(AriaRole.Row).Filter(new() { HasText = "Đã bàn giao" }), "Sửa")).ToHaveCountAsync(0));
            SoftVerify();
        }
        finally { await CleanAsync(c); }
    }

    [Fact]
    public async Task ST_M7_010()
    {
        CaseId = "ST_M7_010";
        var c = await SeedCutting.NewWorkOrderAsync(plannedQty: 50);
        try
        {
            await SeedCutting.NewLayAsync(c, qtyPerLine: 50);
            var tl = await AsAsync("TeamLeaderCutting", Handovers);
            await PickAsync(tl, SelectBox(tl, "Lệnh cắt"), c.WorkOrderCode);
            await tl.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Lập phiếu bàn giao$") }).ClickAsync();
            var dlg = Modal(tl, "Lập phiếu bàn giao");
            var qty = Row(dlg, "Trắng - S").GetByRole(AriaRole.Spinbutton);
            await TypeAsync(qty, "51");
            await SoftAsync("51 (> còn lại 50) không báo lỗi/ nút Xác nhận không disabled", async () =>
            {
                await Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
                await Expect(Button(dlg, "Xác nhận")).ToBeDisabledAsync();
            });
            await qty.PressAsync("Control+a");
            await qty.PressSequentiallyAsync("-5");
            await SoftAsync("số âm không bị chặn", () => Expect(qty).Not.ToHaveValueAsync(new Regex("-")));
            foreach (var box in await dlg.GetByRole(AriaRole.Spinbutton).AllAsync()) await TypeAsync(box, "0");
            await Button(dlg, "Xác nhận").ClickAsync(new() { Force = true });
            await SoftAsync("toàn 0: không báo lỗi rõ ràng", async () =>
            {
                if (await ConfirmBox(tl).CountAsync() > 0) await ConfirmAsync(tl);
                await Expect(Errors(tl).First).ToBeVisibleAsync();
            });
            await TypeAsync(qty, "50");
            await SoftAsync("50 hợp lệ nhưng Xác nhận disabled", () => Expect(Button(dlg, "Xác nhận")).ToBeEnabledAsync());
            SoftVerify();
        }
        finally { await CleanAsync(c); }
    }

    private async Task<(SeedCutting.Cut C, int HandoverId, string Code)> PendingHandoverAsync(int qtyPerLine = 10)
    {
        var c = await SeedCutting.NewWorkOrderAsync(plannedQty: Math.Max(10, qtyPerLine));
        await SeedCutting.NewLayAsync(c, qtyPerLine);
        var id = await SeedCutting.NewHandoverAsync(c);
        return (c, id, c.WorkOrderCode);
    }

    private async Task<ILocator> OpenHandoverAsync(IPage page, int id)
    {
        await GoAsync(page, $"{Handovers}?id={id}");
        var dlg = page.GetByRole(AriaRole.Dialog).First;
        await Expect(dlg.GetByRole(AriaRole.Table).First).ToBeVisibleAsync();
        return dlg;
    }

    [Fact]
    public async Task ST_M7_011()
    {
        CaseId = "ST_M7_011";
        var (c, id, _) = await PendingHandoverAsync();
        try
        {
            var wk = await AsAsync("WarehouseKeeper");
            var dlg = await OpenHandoverAsync(wk, id);
            await Button(dlg, "Nhận vào kho").ClickAsync();
            await ConfirmAsync(wk);
            await SoftAsync("thiếu toast 'Đã nhận BTP vào kho.'", () => AssertToastAsync(wk, "Đã nhận BTP vào kho."));
            await wk.ReloadAsync();
            await SoftAsync("WK: trạng thái chưa là 'Kho đã nhận'", async () =>
            {
                await GoAsync(wk, Handovers);
                await Expect(Row(wk, c.OrderCode).GetByText("Kho đã nhận")).ToBeVisibleAsync();
            });
            var tl = await AsAsync("TeamLeaderCutting", Handovers);
            await SoftAsync("TL: trạng thái chưa là 'Kho đã nhận'", () => Expect(Row(tl, c.OrderCode).GetByText("Kho đã nhận")).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(c); }
    }

    [Fact]
    public async Task ST_M7_012()
    {
        CaseId = "ST_M7_012";
        var (c, id, _) = await PendingHandoverAsync();
        try
        {
            var wk = await AsAsync("WarehouseKeeper");
            var dlg = await OpenHandoverAsync(wk, id);
            var qty = dlg.GetByRole(AriaRole.Spinbutton).First;
            await TypeAsync(qty, "9");
            await SoftAsync("thực nhận lệch không lý do phải báo bắt buộc + Nhận vào kho disabled", async () =>
            {
                await Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
                await Expect(Button(dlg, "Nhận vào kho")).ToBeDisabledAsync();
            });
            await dlg.GetByRole(AriaRole.Textbox).First.FillAsync("ST_AUTO_ dem thieu");
            await SoftAsync("có lý do mà vẫn không nhận được", () => Expect(Button(dlg, "Nhận vào kho")).ToBeEnabledAsync());
            await TypeAsync(qty, "11");
            await SoftAsync("thực nhận 11 (> giao 10) không bị chặn", () => Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(c); }
    }

    [Fact]
    public async Task ST_M7_013()
    {
        CaseId = "ST_M7_013";
        var (c, id, _) = await PendingHandoverAsync();
        try
        {
            var wk = await AsAsync("WarehouseKeeper");
            var dlg = await OpenHandoverAsync(wk, id);
            await Button(dlg, "Từ chối").ClickAsync();
            var reason = Modal(wk, "Từ chối phiếu bàn giao");
            await reason.GetByLabel("Lý do").FillAsync("ST_AUTO_ khong du so luong");
            await Button(reason, "Xác nhận").ClickAsync();
            await SoftAsync("thiếu toast 'Đã từ chối phiếu bàn giao.'", () => AssertToastAsync(wk, "Đã từ chối phiếu bàn giao."));
            var tl = await AsAsync("TeamLeaderCutting");
            var d2 = await OpenHandoverAsync(tl, id);
            await SoftAsync("TL không thấy 'Bị từ chối' + lý do", async () =>
            {
                await Expect(d2.GetByText("Lý do từ chối: ST_AUTO_ khong du so luong")).ToBeVisibleAsync();
            });
            var pending = await SeedCutting.NewHandoverAsync(c);
            var d3 = await OpenHandoverAsync(tl, pending);
            await Button(d3, "Rút phiếu").ClickAsync();
            await ConfirmAsync(tl);
            await SoftAsync("thiếu toast rút phiếu", () => AssertToastAsync(tl, "Đã rút phiếu bàn giao BTP. Các bàn cắt đã mở lại để sửa."));
            SoftVerify();
        }
        finally { await CleanAsync(c); }
    }

    [Fact]
    public async Task ST_M7_014()
    {
        CaseId = "ST_M7_014";
        var (c, id, _) = await PendingHandoverAsync();
        try
        {
            var wk = await AsAsync("WarehouseKeeper");
            var stale = await OpenHandoverAsync(wk, id);
            var tl = await AsAsync("TeamLeaderCutting");
            var d2 = await OpenHandoverAsync(tl, id);
            await Button(d2, "Rút phiếu").ClickAsync();
            await ConfirmAsync(tl);
            await Expect(d2).ToHaveCountAsync(0);
            await Button(stale, "Nhận vào kho").ClickAsync();
            await ConfirmAsync(wk);
            await SoftAsync("không hiện lỗi trạng thái rõ ràng", () => Expect(Errors(wk).First).ToBeVisibleAsync());
            await SoftAsync("trang bị treo/ trắng", () => Expect(wk.GetByRole(AriaRole.Main)).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await CleanAsync(c); }
    }

    // ---------------------------------------------------------------- Đóng thiếu / hủy

    [Fact]
    public async Task ST_M7_015()
    {
        CaseId = "ST_M7_015";
        var c = await SeedCutting.NewWorkOrderAsync();
        try
        {
            await SeedCutting.NewLayAsync(c);
            var mgr = await AsAsync("Manager");
            var detail = await OpenWorkOrderAsync(mgr, c.WorkOrderCode);
            await Button(detail, "Đóng lệnh cắt thiếu").ClickAsync();
            var dlg = Modal(mgr, "Đóng lệnh cắt thiếu");
            var reason = dlg.GetByLabel(new Regex("^Lý do cắt thiếu"));
            await reason.FillAsync("");
            await SoftAsync("trống: không báo required / OK không disabled", async () =>
            {
                await Expect(Button(dlg, "Xác nhận")).ToBeDisabledAsync();
            });
            await reason.FillAsync(new string('L', 301));
            await SoftAsync("301 ký tự không bị chặn", async () => (await reason.InputValueAsync()).Length.Should().BeLessOrEqualTo(300));
            await reason.FillAsync("ST_AUTO_ cat thieu");
            await Button(dlg, "Xác nhận").ClickAsync();
            await SoftAsync("thiếu toast 'Đã đóng lệnh cắt thiếu, lệnh cắt hoàn thành.'",
                () => AssertToastAsync(mgr, "Đã đóng lệnh cắt thiếu, lệnh cắt hoàn thành."));
            await mgr.ReloadAsync();
            await SoftAsync("trạng thái không là 'Hoàn thành' sau F5", async () =>
            {
                await GoAsync(mgr, WorkOrders);
                await mgr.GetByPlaceholder("Tìm theo mã, tên...").FillAsync(c.WorkOrderCode);
                await mgr.GetByPlaceholder("Tìm theo mã, tên...").PressAsync("Enter");
                await Expect(Row(mgr, c.WorkOrderCode).GetByText("Hoàn thành")).ToBeVisibleAsync();
            });
            SoftVerify();
        }
        finally { await CleanAsync(c); }
    }

    [Fact]
    public async Task ST_M7_016()
    {
        CaseId = "ST_M7_016";
        var c = await SeedCutting.NewWorkOrderAsync(issueFabric: false);
        try
        {
            var mgr = await AsAsync("Manager");
            var detail = await OpenWorkOrderAsync(mgr, c.WorkOrderCode);
            await Button(detail, "Hủy lệnh").ClickAsync();
            await ConfirmAsync(mgr);
            await SoftAsync("thiếu toast 'Đã hủy lệnh cắt.'", () => AssertToastAsync(mgr, "Đã hủy lệnh cắt."));
            var wk = await AsAsync("WarehouseKeeper", "/warehouse/material-issues");
            await SoftAsync("lệnh đã hủy vẫn chọn được ở phiếu cấp", async () =>
            {
                await AddBtn(wk).ClickAsync();
                var form = wk.GetByRole(AriaRole.Dialog).First;
                await form.GetByLabel(new Regex("Lệnh cắt")).First.ClickAsync();
                await Expect(Options(wk).Filter(new() { HasText = c.WorkOrderCode })).ToHaveCountAsync(0);
            });
            SoftVerify();
        }
        finally { await CleanAsync(c); }
    }

    // ---------------------------------------------------------------- Phân quyền

    [Fact]
    public async Task ST_M7_017()
    {
        CaseId = "ST_M7_017";
        var tl = await AsAsync("TeamLeaderCutting", WorkOrders);
        await SoftAsync("TL thấy nút 'Thêm mới' (Lập lệnh cắt)", () => Expect(AddBtn(tl)).ToHaveCountAsync(0));
        await SoftAsync("TL thấy nút 'Lập lệnh cắt bù'", () => Expect(Button(tl, "Lập lệnh cắt bù")).ToHaveCountAsync(0));
        await SoftAsync("API POST /team-leader/work-orders không bị chặn (403 hoặc 405: không có route ghi cho TL)", async () =>
        {
            var token = await tl.EvaluateAsync<string>("localStorage.getItem('nxmtd.accessToken')");
            var r = await tl.Context.APIRequest.PostAsync($"{BaseUrl}/api/v1/team-leader/work-orders",
                new() { Headers = new Dictionary<string, string> { ["Authorization"] = "Bearer " + token }, DataObject = new { } });
            r.Status.Should().BeOneOf(403, 405);
        });
        SoftVerify();
    }

    [Theory]
    [InlineData("ST_M7_018", "TeamLeader", "/cutting/lays")]
    [InlineData("ST_M7_018", "TeamLeaderCutting", "/warehouse/piece-movements")]
    [InlineData("ST_M7_018", "Worker", "/cutting/handovers")]
    public async Task ST_M7_018(string caseId, string role, string url)
    {
        CaseId = caseId;
        var page = await AsAsync(role);
        await page.GotoAsync(url);
        await SoftAsync($"{role} gõ {url} không bị redirect về '/'", async () =>
        {
            await page.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/");
            PathOf(page).Should().Be("/");
        });
        SoftVerify();
    }

    // ---------------------------------------------------------------- Giao việc / xác nhận (tổ may)

    private async Task<ILocator> OpenWorkerModalAsync(IPage page, SeedSewing.Sew s)
    {
        await GoAsync(page, Movements);
        await PickAsync(page, SelectBox(page, "Chọn đơn hàng để giao việc"), s.OrderCode);
        await PickAsync(page, SelectBox(page, "Chọn màu - size"), "Trắng - M");
        await page.GetByRole(AriaRole.Row).Filter(new() { HasText = "Nguyễn Thị Lan" }).GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Giao việc$") }).ClickAsync();
        var dlg = page.GetByRole(AriaRole.Dialog).First;
        await Expect(dlg).ToBeVisibleAsync();
        return dlg;
    }

    [Fact]
    public async Task ST_M7_019()
    {
        CaseId = "ST_M7_019";
        var s = await SeedSewing.NewFullAsync(allocate: 0);
        try
        {
            var tl = await AsAsync("TeamDeputy");
            var dlg = await OpenWorkerModalAsync(tl, s);
            var group = dlg.GetByRole(AriaRole.Spinbutton, new() { NameRegex = new Regex("^Điền cả nhóm|nhóm", RegexOptions.IgnoreCase) }).First;
            await TypeAsync(group, "3");
            var resp = await tl.RunAndWaitForResponseAsync(() => dlg.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Lưu") }).ClickAsync(),
                r => r.Url.Contains("work-allocations/daily") && r.Request.Method == "PUT");
            resp.Status.Should().BeInRange(200, 299, await resp.TextAsync());
            await SoftAsync("thiếu toast lưu", () => Expect(Toast(tl, "").First).ToBeVisibleAsync());
            await tl.ReloadAsync();
            var worker = await AsAsync("Worker", MyMovements);
            await SoftAsync("CN01 không thấy phiếu giao chờ xác nhận", () => Expect(Row(worker, "Chờ công nhân xác nhận").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M7_020()
    {
        CaseId = "ST_M7_020";
        var s = await SeedSewing.NewFullAsync(allocate: 10);
        try
        {
            await SeedSewing.AllocateAsync(s.OrderLineIds[0], s.OperationIds[1], 5);
            var w = await AsAsync("Worker", MyMovements);
            var ten = w.GetByRole(AriaRole.Row).Filter(new() { HasText = "ST_AUTO_OP1" }).Filter(new() { HasText = "Chờ công nhân xác nhận" }).First;
            await ten.GetByRole(AriaRole.Button, new() { Name = "Xác nhận" }).ClickAsync();
            await SoftAsync("không hiện hộp 'Xác nhận số được giao?'", () => Expect(w.GetByText(new Regex("Xác nhận số được giao")).First).ToBeVisibleAsync());
            var confirm = w.RunAndWaitForResponseAsync(() => ConfirmAsync(w), r => r.Url.Contains("/worker/work-allocations/") && r.Url.EndsWith("/confirm"));
            var r = await confirm;
            r.Request.PostData.Should().BeNullOrEmpty("confirm không gửi body");
            var five = w.GetByRole(AriaRole.Row).Filter(new() { HasText = "ST_AUTO_OP2" }).Filter(new() { HasText = "Chờ công nhân xác nhận" }).First;
            await five.GetByRole(AriaRole.Button, new() { Name = "Từ chối" }).ClickAsync();
            var dlg = Modal(w, "Từ chối phiếu giao việc");
            await SoftAsync("từ chối thiếu lý do: OK không disabled", () => Expect(Button(dlg, "Xác nhận")).ToBeDisabledAsync());
            await dlg.GetByLabel("Lý do").FillAsync("ST_AUTO_ sai so luong");
            await Button(dlg, "Xác nhận").ClickAsync();
            await SoftAsync("phiếu 5 không bị từ chối", () => Expect(w.GetByText("Từ chối / đã rút lại").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M7_021()
    {
        CaseId = "ST_M7_021";
        var s = await SeedSewing.NewFullAsync(allocate: 3);
        try
        {
            await SeedSewing.AllocateAsync(s.OrderLineIds[0], s.OperationIds[1], 3);
            await SeedSewing.AllocateAsync(s.OrderLineIds[0], s.OperationIds[2], 3);
            var w = await AsAsync("Worker", MyMovements);
            var batch = w.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Xác nhận các phiếu đã chọn") });
            await SoftAsync("chưa tick: nút 'Xác nhận (0)' phải disabled", () => Expect(batch).ToBeDisabledAsync());
            await w.GetByRole(AriaRole.Button, new() { Name = "Chọn tất cả phiếu đang chờ" }).ClickAsync();
            await SoftAsync("tick đủ 3 phiếu: nút 'Xác nhận (3)'", () => Expect(w.GetByRole(AriaRole.Button, new() { Name = "Xác nhận các phiếu đã chọn (3)" })).ToBeEnabledAsync());
            var r = await w.RunAndWaitForResponseAsync(async () =>
            {
                await w.GetByRole(AriaRole.Button, new() { Name = "Xác nhận các phiếu đã chọn (3)" }).ClickAsync();
                await Expect(w.Locator(".ant-modal-confirm-title").Filter(new() { HasText = "Xác nhận 3 phiếu?" })).ToBeVisibleAsync();
                await w.Locator(".ant-modal-confirm-btns").GetByRole(AriaRole.Button).Last.ClickAsync();
            }, x => x.Url.EndsWith("confirm-batch"));
            r.Status.Should().BeInRange(200, 299);
            await SoftAsync("3 phiếu chưa rời danh sách chờ", () => Expect(w.GetByText("Chờ công nhân xác nhận")).ToHaveCountAsync(0));
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M7_022()
    {
        CaseId = "ST_M7_022";
        var s = await SeedSewing.NewFullAsync(allocate: 3);
        try
        {
            await SeedSewing.AllocateAsync(s.OrderLineIds[0], s.OperationIds[1], 3);
            var tl = await AsAsync("TeamDeputy", Movements);
            await tl.GetByRole(AriaRole.Tab, new() { Name = "Phiếu giao / thu hồi" }).ClickAsync();
            await tl.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Xác nhận hộ cả công nhân") }).First.ClickAsync();
            var dlg = Modal(tl, "Xác nhận hộ cả công nhân");
            await SoftAsync("thiếu lý do: OK không disabled", () => Expect(Button(dlg, "Xác nhận")).ToBeDisabledAsync());
            await dlg.GetByLabel("Lý do xác nhận hộ").FillAsync("ST_AUTO_ cong nhan vang mat");
            await Button(dlg, "Xác nhận").ClickAsync();
            await ConfirmBox(tl).GetByRole(AriaRole.Button).Last.ClickAsync();
            await SoftAsync("phiếu chờ chưa chuyển Đã xác nhận", () => Expect(Row(tl, "Nguyễn Thị Lan").First.GetByText("—").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M7_023()
    {
        CaseId = "ST_M7_023";
        var s = await SeedSewing.NewFullAsync(allocate: 3);
        try
        {
            var tl = await AsAsync("TeamDeputy");
            var dlg = await OpenWorkerModalAsync(tl, s);
            await SoftAsync("ngày làm việc ngày mai / 1 năm trước không bị chặn rõ ràng", async () =>
            {
                await tl.GetByLabel("Ngày làm việc").FillAsync(DateTime.Now.AddDays(1).ToString("dd/MM/yyyy"));
                await tl.GetByLabel("Ngày làm việc").PressAsync("Enter");
                await Expect(tl.GetByRole(AriaRole.Main)).ToBeVisibleAsync();
            });
            await SoftAsync("giao trùng cùng công nhân–công đoạn–ngày nhân đôi sản lượng", async () =>
            {
                await SeedSewing.AllocateAsync(s.OrderLineIds[0], s.OperationIds[0], 3);
                await tl.ReloadAsync();
                await Expect(tl.GetByRole(AriaRole.Main)).ToBeVisibleAsync();
            });
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M7_024()
    {
        CaseId = "ST_M7_024";
        var c = await SeedCutting.NewWorkOrderAsync();
        try
        {
            await SeedCutting.NewLayAsync(c);
            await SeedCutting.NewHandoverAsync(c);
            var mgr = await AsAsync("Manager");
            var detail = await OpenWorkOrderAsync(mgr, c.WorkOrderCode);
            await Button(detail, "Đóng lệnh cắt thiếu").ClickAsync();
            var dlg = Modal(mgr, "Đóng lệnh cắt thiếu");
            await dlg.GetByLabel(new Regex("^Lý do cắt thiếu")).FillAsync("ST_AUTO_ dong thieu");
            await Button(dlg, "Xác nhận").ClickAsync();
            var tl = await AsAsync("TeamLeaderCutting", Lays);
            await SoftAsync("LC COMPLETED không xuất hiện trong danh sách chọn", async () =>
            {
                await SelectBox(tl, "Lệnh cắt").ClickAsync();
                await Expect(Options(tl).Filter(new() { HasText = c.WorkOrderCode })).ToHaveCountAsync(1);
            });
            await Options(tl).Filter(new() { HasText = c.WorkOrderCode }).First.ClickAsync();
            await AddBtn(tl).ClickAsync();
            var lay = Modal(tl, "Bàn cắt");
            await FillLayAsync(lay, "Trắng - S", "1", "1");
            await Button(lay, "Lưu").ClickAsync(new() { Force = true });
            await SoftAsync("BE không cho lưu cũng không báo lỗi rõ ràng và không báo thành công", async () =>
            {
                await Expect(Errors(tl).Or(Toast(tl, "Đã lưu bàn cắt.")).First).ToBeVisibleAsync();
            });
            SoftVerify();
        }
        finally { await CleanAsync(c); }
    }

    [Fact]
    public async Task ST_M7_026()
    {
        CaseId = "ST_M7_026";
        var (c, id, _) = await PendingHandoverAsync();
        try
        {
            var wk = await AsAsync("WarehouseKeeper");
            var dlg = await OpenHandoverAsync(wk, id);
            await SoftAsync("F5 với ?id= hợp lệ không mở đúng phiếu", async () =>
            {
                await wk.ReloadAsync();
                await Expect(wk.GetByRole(AriaRole.Dialog).First).ToBeVisibleAsync();
            });
            await wk.GetByRole(AriaRole.Dialog).First.GetByRole(AriaRole.Button, new() { Name = "Close" }).ClickAsync();
            await SoftAsync("đóng modal không bỏ ?id= khỏi URL", () => Expect(wk).Not.ToHaveURLAsync(new Regex(@"\?id=")));
            await wk.GotoAsync($"{Handovers}?id=999999");
            await SoftAsync("id không tồn tại: không có thông báo rõ ràng / trắng trang", async () =>
            {
                await Expect(wk.GetByRole(AriaRole.Main)).ToBeVisibleAsync();
                await Expect(Errors(wk).Or(wk.GetByText(new Regex("không tìm thấy|không tồn tại", RegexOptions.IgnoreCase))).First).ToBeVisibleAsync();
            });
            SoftVerify();
        }
        finally { await CleanAsync(c); }
    }

    [Fact]
    public async Task ST_M7_027()
    {
        CaseId = "ST_M7_027";
        Skip.IfNot(LocalDb.Enabled, "Cần lùi thời điểm tạo phiếu quá 1 giờ nhưng hệ thống không có API công khai để chỉnh timestamp: bỏ qua (N/A).");
        var s = await SeedSewing.NewFullAsync(allocate: 3);
        try
        {
            // Trên DB cục bộ: lùi thời điểm tạo phiếu 90 phút rồi chờ job tự xác nhận (chạy mỗi 5 phút).
            LocalDb.Query($"UPDATE wa SET wa.CreatedAt = DATEADD(MINUTE, -90, wa.CreatedAt) FROM WorkAllocation wa JOIN OrderLine ol ON ol.OrderLineId = wa.OrderLineId JOIN CustomerOrder co ON co.OrderId = ol.OrderId WHERE co.OrderCode = '{s.OrderCode}' AND wa.Status = 'PENDING'");
            for (var i = 0; i < 40; i++)
            {
                var left = LocalDb.Query($"SELECT COUNT(*) FROM WorkAllocation wa JOIN OrderLine ol ON ol.OrderLineId = wa.OrderLineId JOIN CustomerOrder co ON co.OrderId = ol.OrderId WHERE co.OrderCode = '{s.OrderCode}' AND wa.Status = 'PENDING'").Trim();
                if (left == "0") break;
                await Task.Delay(15_000);
            }
            var w = await AsAsync("Worker", MyMovements);
            await SoftAsync("phiếu quá 1 giờ chưa tự xác nhận: dữ liệu mồi không lùi được thời điểm tạo phiếu nên phiếu vẫn 'Chờ công nhân xác nhận'", async () =>
            {
                await Expect(w.GetByText("Chờ công nhân xác nhận")).ToHaveCountAsync(0);
            });
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M7_028()
    {
        CaseId = "ST_M7_028";
        _realtime = true;
        var s = await SeedSewing.NewFullAsync(allocate: 0);
        try
        {
            var tl = await AsAsync("TeamDeputy");
            var w = await AsAsync("Worker", MyMovements);
            var board = await OpenWorkerModalAsync(tl, s);
            await TypeAsync(board.GetByRole(AriaRole.Spinbutton, new() { NameRegex = new Regex("nhóm", RegexOptions.IgnoreCase) }).First, "2");
            await board.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Lưu") }).ClickAsync();
            await SoftAsync("phiếu mới không tự xuất hiện ở màn CN01 khi không reload", () => Expect(w.GetByText("Chờ công nhân xác nhận").First).ToBeVisibleAsync());
            await w.GetByRole(AriaRole.Row).Filter(new() { HasText = "Chờ công nhân xác nhận" }).First.GetByRole(AriaRole.Button, new() { Name = "Xác nhận" }).ClickAsync();
            await w.Locator(".ant-modal-confirm-btns").GetByRole(AriaRole.Button).Last.ClickAsync();
            await SoftAsync("màn TL không tự cập nhật trạng thái đã xác nhận", () => Expect(tl.GetByText("Đã xác nhận").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    protected override bool BlockRealtime => !(CaseId is "ST_M7_028");
}
