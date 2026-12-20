using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright;
using static System.Tests.UiKit;

namespace System.Tests.Module8;

[TestCaseOrderer("System.Tests.AlphabeticalOrderer", "System.Tests")]
[Collection("SequentialState")]
public class Module8Tests : BaseSystemTest
{
    private const string Assignments = "/operation-assignments";
    private const string Outputs = "/output-records";
    private const string Defects = "/defect-records";

    private static bool _realtime;
    private static Task GoAsync(IPage p, string url) => _realtime ? p.GotoAsync(url.StartsWith('/') ? url : "/" + url) : GotoAndWaitAsync(p, url);

    private async Task<IPage> AsAsync(string role, string url = "/")
    {
        var page = await NewPageAsRoleAsync(role);
        page.SetDefaultTimeout(15000);
        page.SetDefaultNavigationTimeout(30000);
        await GoAsync(page, url);
        return page;
    }

    private static ILocator Modal(IPage page, string title) => page.GetByRole(AriaRole.Dialog).Filter(new() { HasText = title }).First;
    private static ILocator SelectBox(IPage page, string text) =>
        page.Locator(".ant-select").Filter(new() { HasText = text }).First;
    private static ILocator FormCombo(ILocator scope, IPage page, string label) =>
        scope.Locator(".ant-form-item").Filter(new() { HasText = label }).GetByRole(AriaRole.Combobox).First;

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

    private static async Task OpenAssignmentsAsync(IPage page, string orderCode)
    {
        await GoAsync(page, Assignments);
        await PickAsync(page, SelectBox(page, "Chọn đơn hàng"), orderCode);
        await Expect_(page, page.GetByRole(AriaRole.Row).Filter(new() { HasText = "ST_AUTO_OP1" }));
    }

    private static Task Expect_(IPage page, ILocator l) => Assertions.Expect(l.First).ToBeVisibleAsync();

    private static async Task BulkAssignAsync(IPage page, string[] ops, string worker)
    {
        foreach (var op in ops)
            await page.GetByRole(AriaRole.Row).Filter(new() { HasText = op }).GetByRole(AriaRole.Checkbox).CheckAsync();
        await PickAsync(page, page.GetByRole(AriaRole.Combobox, new() { Name = "Chọn công nhân" }), worker);
        await page.GetByRole(AriaRole.Button, new() { Name = "Giao việc", Exact = true }).ClickAsync();
    }

    private static readonly string[] AllOps = { "ST_AUTO_OP1", "ST_AUTO_OP2", "ST_AUTO_OP3" };
    private const string WorkerLabel = "CNMAY1";

    private static async Task<string> WorkerOptionAsync(IPage page) => await Task.FromResult(WorkerLabel);

    // ---------------------------------------------------------------- Phân công công đoạn

    [Fact]
    public async Task ST_M8_001()
    {
        CaseId = "ST_M8_001";
        var s = await SeedSewing.NewAsync(assign: false);
        try
        {
            var tl = await AsAsync("TeamDeputy");
            await OpenAssignmentsAsync(tl, s.OrderCode);
            await BulkAssignAsync(tl, AllOps, WorkerLabel);
            await SoftAsync("thiếu toast 'Đã giao 3 công đoạn.'", () => AssertToastAsync(tl, "Đã giao 3 công đoạn."));
            await tl.ReloadAsync();
            await OpenAssignmentsAsync(tl, s.OrderCode);
            await SoftAsync("phân công không giữ sau F5", () => Assertions.Expect(tl.GetByText("Đã phân công đủ 3 công đoạn")).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_002()
    {
        CaseId = "ST_M8_002";
        var s = await SeedSewing.NewAsync(assign: false);
        try
        {
            await SeedKit.CallAsync("TeamDeputy", HttpMethod.Post, "/team-leader/operation-assignments/bulk",
                new { orderId = s.OrderId, workerId = SeedSewing.WorkerId, operationIds = s.OperationIds.Take(1).ToArray() });
            var tl = await AsAsync("TeamDeputy");
            await OpenAssignmentsAsync(tl, s.OrderCode);
            await BulkAssignAsync(tl, AllOps, WorkerLabel);
            await SoftAsync("thiếu toast 'bỏ qua 1 công đoạn công nhân đang làm.'", () => AssertToastAsync(tl, "bỏ qua 1 công đoạn công nhân đang làm."));
            await BulkAssignAsync(tl, AllOps, WorkerLabel);
            await SoftAsync("thiếu toast 'Công nhân đã làm tất cả công đoạn đã chọn, không có gì thay đổi.'",
                () => AssertToastAsync(tl, "Công nhân đã làm tất cả công đoạn đã chọn, không có gì thay đổi."));
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_003()
    {
        CaseId = "ST_M8_003";
        Skip.IfNot(LocalDb.Enabled, "Đơn nguồn chép phân công phải đang chạy nhưng tổ may chỉ nhận 1 đơn đang chạy (TEAM_ORDER_BUSY) nên không dựng được 2 đơn cùng tổ qua API công khai: bỏ qua (N/A).");
        var src = await SeedSewing.NewAsync(assign: true, stopOthers: true);
        await SeedKit.StopAutoOrdersAsync();
        var dst = await SeedSewing.NewAsync(assign: false, stopOthers: false);
        // Trên DB cục bộ: cho đơn nguồn chạy lại để có hai đơn cùng chạy trong một tổ (API không cho vì TEAM_ORDER_BUSY).
        LocalDb.Query($"UPDATE CustomerOrder SET Status = 'IN_PRODUCTION' WHERE OrderCode = '{src.OrderCode}'");
        try
        {
            var tl = await AsAsync("TeamDeputy");
            await OpenAssignmentsAsync(tl, dst.OrderCode);
            await tl.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Chép từ đơn khác") }).ClickAsync();
            var dlg = Modal(tl, "Chép phân công từ đơn khác");
            await PickAsync(tl, FormCombo(dlg, tl, "Đơn nguồn"), dst.OrderCode);
            await SoftAsync("chọn chính đơn đang chọn không báo 'Đơn nguồn phải khác đơn đang chọn.'",
                () => Assertions.Expect(dlg.GetByText("Đơn nguồn phải khác đơn đang chọn.")).ToBeVisibleAsync());
            await PickAsync(tl, FormCombo(dlg, tl, "Đơn nguồn"), src.OrderCode);
            await Button(dlg, "Lưu").ClickAsync();
            await SoftAsync("thiếu toast 'Đã chép 3 phân công.'", () => AssertToastAsync(tl, "Đã chép 3 phân công."));
            await tl.ReloadAsync();
            await OpenAssignmentsAsync(tl, dst.OrderCode);
            await SoftAsync("đơn đích không có 3 phân công sau F5", () => Assertions.Expect(tl.GetByText("Đã phân công đủ 3 công đoạn")).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_004()
    {
        CaseId = "ST_M8_004";
        var s = await SeedSewing.NewAsync(assign: true);
        try
        {
            var tl = await AsAsync("TeamDeputy");
            await OpenAssignmentsAsync(tl, s.OrderCode);
            var combo = tl.GetByRole(AriaRole.Combobox, new() { Name = "Công nhân ST_AUTO_OP1" });
            await tl.Locator(".ant-select").Filter(new() { Has = combo }).Locator(".ant-select-selection-item-remove").First.ClickAsync();
            await SoftAsync("thiếu toast 'Đã bỏ phân công.'", () => AssertToastAsync(tl, "Đã bỏ phân công."));
            await tl.ReloadAsync();
            await OpenAssignmentsAsync(tl, s.OrderCode);
            await SoftAsync("dòng phân công vẫn còn sau F5", () =>
                Assertions.Expect(tl.GetByText("Còn 1/3 công đoạn chưa có người", new() { Exact = false })).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_005()
    {
        CaseId = "ST_M8_005";
        var s = await SeedSewing.NewAsync(assign: true);
        try
        {
            var tl = await AsAsync("TeamDeputy");
            await OpenAssignmentsAsync(tl, s.OrderCode);
            var search = tl.GetByPlaceholder("Tìm mã, tên");
            await search.FillAsync(new string('a', 101));
            await SoftAsync("101 ký tự không bị chặn ở 100", async () => (await search.InputValueAsync()).Length.Should().BeLessOrEqualTo(100));
            await search.FillAsync("%' <script>");
            await SoftAsync("ký tự đặc biệt làm vỡ giao diện", () => Assertions.Expect(tl.GetByText("Không có công đoạn phù hợp với bộ lọc.")).ToBeVisibleAsync());
            await SoftAsync("xuất hiện lỗi hệ thống", () => Assertions.Expect(Errors(tl)).ToHaveCountAsync(0));
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_006()
    {
        CaseId = "ST_M8_006";
        var s = await SeedSewing.NewAsync(assign: false);
        try
        {
            var other = await SeedKit.CallAsync("Admin", HttpMethod.Post, "/manager/order-line-teams/bulk", new { orderLineIds = s.OrderLineIds, teamIds = new[] { 4 } });
            await SeedKit.CallAsync("Admin", HttpMethod.Put, "/manager/order-line-teams", new { orderLineId = s.OrderLineIds[0], teamIds = new[] { 4 } });
            await SeedKit.CallAsync("Admin", HttpMethod.Put, "/manager/order-line-teams", new { orderLineId = s.OrderLineIds[1], teamIds = new[] { 4 } });
            await SeedKit.CallAsync("Admin", HttpMethod.Put, "/manager/order-line-teams", new { orderLineId = s.OrderLineIds[2], teamIds = new[] { 4 } });
            await SeedKit.CallAsync("Admin", HttpMethod.Put, "/manager/order-line-teams", new { orderLineId = s.OrderLineIds[3], teamIds = new[] { 4 } });
            var tl = await AsAsync("TeamDeputy", Assignments);
            await SoftAsync("TL MAY01 vẫn thấy đơn chia cho tổ khác", async () =>
            {
                await SelectBox(tl, "Chọn đơn hàng").ClickAsync();
                await Assertions.Expect(Options(tl).Filter(new() { HasText = s.OrderCode })).ToHaveCountAsync(0);
            });
            await SoftAsync("API gán công đoạn cho đơn của tổ khác không bị từ chối", async () =>
            {
                var token = await tl.EvaluateAsync<string>("localStorage.getItem('nxmtd.accessToken')");
                var r = await tl.Context.APIRequest.PostAsync($"{BaseUrl}/api/v1/team-leader/operation-assignments",
                    new() { Headers = new Dictionary<string, string> { ["Authorization"] = "Bearer " + token }, DataObject = new { orderId = s.OrderId, operationId = s.OperationIds[0], workerId = SeedSewing.WorkerId } });
                ((int)r.Status).Should().BeInRange(400, 499);
            });
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    // ---------------------------------------------------------------- Sản lượng cuối ca

    private async Task<ILocator> OpenOutputAsync(IPage tl, SeedSewing.Sew s, string shift = "Ca sáng")
    {
        await GoAsync(tl, Outputs);
        await PickAsync(tl, SelectBox(tl, "Ca chiều"), shift);
        await PickAsync(tl, SelectBox(tl, "Chọn đơn hàng"), s.OrderCode);
        await PickAsync(tl, SelectBox(tl, "Chọn màu - size"), "Trắng - M");
        return tl.GetByRole(AriaRole.Row).Filter(new() { HasText = "Nguyễn Thị Lan" });
    }

    private static async Task OpenGroupAsync(ILocator dlg)
    {
        var group = dlg.GetByText(new Regex("^Nhóm ")).First;
        await Assertions.Expect(group).ToBeVisibleAsync();
        var box = dlg.GetByRole(AriaRole.Spinbutton, new() { NameRegex = new Regex("^Sản lượng ST_AUTO_OP1") });
        if (!await box.IsVisibleAsync()) await group.ClickAsync();
    }

    private static async Task<ILocator> OpenWorkerOutputAsync(IPage tl)
    {
        await tl.GetByRole(AriaRole.Row).Filter(new() { HasText = "Nguyễn Thị Lan" }).GetByRole(AriaRole.Button, new() { Name = "Nhập sản lượng" }).ClickAsync();
        var dlg = tl.GetByRole(AriaRole.Dialog).First;
        await Assertions.Expect(dlg).ToBeVisibleAsync();
        await OpenGroupAsync(dlg);
        return dlg;
    }

    private async Task<SeedSewing.Sew> SewWithAllocationAsync(int qty = 100)
    {
        var s = await SeedSewing.NewFullAsync(allocate: 0, assign: true, qty: qty);
        foreach (var op in s.OperationIds) await SeedSewing.AllocateAsync(s.OrderLineIds[0], op, qty);
        await SeedSewing.ConfirmPendingAsync();
        return s;
    }

    [Fact]
    public async Task ST_M8_007()
    {
        CaseId = "ST_M8_007";
        var s = await SewWithAllocationAsync(120);
        try
        {
            var tl = await AsAsync("TeamDeputy");
            await OpenOutputAsync(tl, s);
            var dlg = await OpenWorkerOutputAsync(tl);
            await TypeAsync(dlg.GetByRole(AriaRole.Spinbutton, new() { NameRegex = new Regex("^Sản lượng ST_AUTO_OP1") }), "120");
            await dlg.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Lưu sản lượng \\(1\\)") }).ClickAsync();
            await SoftAsync("thiếu toast 'Đã lưu: thêm 1, sửa 0, xóa 0.'", () => AssertToastAsync(tl, "Đã lưu: thêm 1, sửa 0, xóa 0."));
            await tl.ReloadAsync();
            await OpenOutputAsync(tl, s);
            await SoftAsync("sản lượng 120 không giữ sau F5", () => Assertions.Expect(tl.GetByRole(AriaRole.Row).Filter(new() { HasText = "Nguyễn Thị Lan" }).GetByText("120")).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_008()
    {
        CaseId = "ST_M8_008";
        var s = await SewWithAllocationAsync(10);
        try
        {
            var tl = await AsAsync("TeamDeputy");
            await OpenOutputAsync(tl, s);
            var dlg = await OpenWorkerOutputAsync(tl);
            await SoftAsync("không đổi gì mà nút Lưu sản lượng vẫn bật", () => Assertions.Expect(dlg.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Lưu sản lượng") })).ToBeDisabledAsync());
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Hủy" }).ClickAsync();
            await SoftAsync("dòng đơn không phân công không báo 'Chưa có phân công nào cho dòng đơn này'", async () =>
            {
                await PickAsync(tl, SelectBox(tl, "Trắng - M"), "Xanh nhạt - M");
                await Assertions.Expect(tl.GetByText(new Regex("Chưa có phân công nào cho dòng đơn này|Công nhân chưa được giao việc nào"))).ToBeVisibleAsync();
            });
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_009()
    {
        CaseId = "ST_M8_009";
        var s = await SewWithAllocationAsync(100);
        try
        {
            var tl = await AsAsync("TeamDeputy");
            await OpenOutputAsync(tl, s);
            var dlg = await OpenWorkerOutputAsync(tl);
            var box = dlg.GetByRole(AriaRole.Spinbutton, new() { NameRegex = new Regex("^Sản lượng ST_AUTO_OP1") });
            await box.ClickAsync();
            await box.PressSequentiallyAsync("-5");
            await SoftAsync("số âm không bị chặn", () => Assertions.Expect(box).Not.ToHaveValueAsync(new Regex("-")));
            await TypeAsync(box, "101");
            await SoftAsync("101 vượt số giao 100 không báo lỗi BE rõ ràng", async () =>
            {
                var save = dlg.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Lưu sản lượng") });
                if (await save.IsEnabledAsync())
                {
                    await save.ClickAsync();
                    if (await tl.Locator(".ant-modal-confirm").CountAsync() > 0) await ConfirmAsync(tl);
                }
                await Assertions.Expect(Errors(tl).Or(dlg.GetByText("Chưa lưu được vì có số vượt số lần được giao")).First).ToBeVisibleAsync();
            });
            await TypeAsync(box, "99999999");
            await SoftAsync("99999999 không bị chặn", async () => (await box.InputValueAsync()).Replace(".", "").Length.Should().BeLessOrEqualTo(7));
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_010()
    {
        CaseId = "ST_M8_010";
        var s = await SewWithAllocationAsync(50);
        try
        {
            await SeedSewing.SaveOutputAsync(s, 0, 40);
            var mgr = await AsAsync("Manager", "/manager/output-records");
            await SoftAsync("không dựng được dữ liệu 'sản lượng quá hạn sửa' (không lùi được ngày/hạn sửa trên server): Manager phải sửa được kèm lý do", async () =>
            {
                await PickAsync(mgr, SelectBox(mgr, "Chọn tổ may"), "MAY1");
                await PickAsync(mgr, SelectBox(mgr, "Ca chiều"), "Ca sáng");
                await PickAsync(mgr, SelectBox(mgr, "Chọn đơn hàng"), s.OrderCode);
                await PickAsync(mgr, SelectBox(mgr, "Chọn màu - size"), "Trắng - M");
                await mgr.GetByRole(AriaRole.Row).Filter(new() { HasText = "Nguyễn Thị Lan" }).GetByRole(AriaRole.Button, new() { Name = "Nhập sản lượng" }).ClickAsync();
                var dlg = mgr.GetByRole(AriaRole.Dialog).First;
                await OpenGroupAsync(dlg);
                await TypeAsync(dlg.GetByRole(AriaRole.Spinbutton, new() { NameRegex = new Regex("^Sản lượng ST_AUTO_OP1") }), "45");
                await dlg.GetByLabel("Lý do sửa (bắt buộc)").FillAsync("ST_AUTO_ sua sau han");
                await dlg.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Lưu sản lượng") }).ClickAsync();
                await AssertToastAsync(mgr, "Đã lưu");
            });
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_011()
    {
        CaseId = "ST_M8_011";
        var s = await SewWithAllocationAsync(50);
        try
        {
            await SeedSewing.SaveOutputAsync(s, 0, 40);
            var mgr = await AsAsync("Manager", "/manager/output-records");
            await PickAsync(mgr, SelectBox(mgr, "Chọn tổ may"), "MAY1");
            await PickAsync(mgr, SelectBox(mgr, "Ca chiều"), "Ca sáng");
            await PickAsync(mgr, SelectBox(mgr, "Chọn đơn hàng"), s.OrderCode);
            await PickAsync(mgr, SelectBox(mgr, "Chọn màu - size"), "Trắng - M");
            await mgr.GetByRole(AriaRole.Row).Filter(new() { HasText = "Nguyễn Thị Lan" }).GetByRole(AriaRole.Button, new() { Name = "Nhập sản lượng" }).ClickAsync();
            var dlg = mgr.GetByRole(AriaRole.Dialog).First;
            await OpenGroupAsync(dlg);
            await TypeAsync(dlg.GetByRole(AriaRole.Spinbutton, new() { NameRegex = new Regex("^Sản lượng ST_AUTO_OP1") }), "45");
            var reason = dlg.GetByLabel("Lý do sửa (bắt buộc)");
            var save = dlg.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Lưu sản lượng") });
            await SoftAsync("bỏ trống lý do: nút Lưu không disabled", () => Assertions.Expect(save).ToBeDisabledAsync());
            await reason.FillAsync("   ");
            await SoftAsync("lý do khoảng trắng: nút Lưu không disabled", () => Assertions.Expect(save).ToBeDisabledAsync());
            await reason.FillAsync(new string('L', 501));
            await SoftAsync("lý do max+1 không bị chặn", async () => (await reason.InputValueAsync()).Length.Should().BeLessOrEqualTo(500));
            await SoftAsync("thiếu thông báo 'Quản đốc sửa sản lượng phải ghi lý do.'", async () =>
            {
                await reason.FillAsync("");
                await Assertions.Expect(dlg.GetByText("Quản đốc sửa sản lượng phải ghi lý do.")).ToBeVisibleAsync();
            });
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    // ---------------------------------------------------------------- Phiếu lỗi

    private async Task<ILocator> OpenDefectFormAsync(IPage tl)
    {
        await GoAsync(tl, Defects);
        await tl.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Ghi phiếu$") }).ClickAsync();
        var dlg = Modal(tl, "Ghi phiếu lỗi / điều chỉnh");
        await Assertions.Expect(dlg).ToBeVisibleAsync();
        return dlg;
    }

    private async Task FillDefectAsync(IPage tl, ILocator dlg, SeedSewing.Sew s, string type, string? reason = "Bỏ mũi", string? qty = "3")
    {
        await PickAsync(tl, FormCombo(dlg, tl, "Loại phiếu"), type);
        await PickAsync(tl, FormCombo(dlg, tl, "Chọn đơn hàng"), s.OrderCode);
        await PickAsync(tl, FormCombo(dlg, tl, "Dòng đơn"), "Trắng - M");
        if (type != "QA/QC làm mất") await PickAsync(tl, FormCombo(dlg, tl, "Công đoạn"), "ST_AUTO_OP1");
        await PickAsync(tl, FormCombo(dlg, tl, type == "QA/QC làm mất" ? "QA/QC làm mất" : "Công nhân gây lỗi"), type == "QA/QC làm mất" ? "" : "Nguyễn Thị Lan");
        if (qty is not null) await TypeAsync(dlg.GetByLabel("Số lượng"), qty);
        if (reason is not null && type != "Nhập sai sản lượng" && type != "QA/QC làm mất")
            await PickAsync(tl, FormCombo(dlg, tl, "Lý do"), reason);
    }

    [Fact]
    public async Task ST_M8_012()
    {
        CaseId = "ST_M8_012";
        var s = await SewWithAllocationAsync(10);
        try
        {
            await SeedSewing.SaveOutputAsync(s, 0, 10);
            var tl = await AsAsync("TeamDeputy");
            var dlg = await OpenDefectFormAsync(tl);
            await FillDefectAsync(tl, dlg, s, "Sửa lại");
            await Button(dlg, "Lưu").ClickAsync();
            await SoftAsync("thiếu toast ghi phiếu", () => AssertToastAsync(tl, "Đã ghi phiếu và thông báo cho công nhân."));
            await tl.ReloadAsync();
            await SoftAsync("phiếu không 'Còn hiệu lực' sau F5", () => Assertions.Expect(tl.GetByText("Còn hiệu lực").First).ToBeVisibleAsync());
            var w = await AsAsync("Worker", "/my-defects");
            await SoftAsync("CN01 không thấy phiếu ở /my-defects", () => Assertions.Expect(w.GetByText(new Regex("Sửa lại|Bỏ mũi")).First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_013()
    {
        CaseId = "ST_M8_013";
        var s = await SewWithAllocationAsync(10);
        try
        {
            await SeedSewing.SaveOutputAsync(s, 0, 10);
            var tl = await AsAsync("TeamDeputy");
            var dlg = await OpenDefectFormAsync(tl);
            await FillDefectAsync(tl, dlg, s, "Sửa lại", qty: "0");
            // App tự nâng 0 lên 1 (min=1) khi rời ô; đã đo trên server
            await SoftAsync("gõ 0 phải được nâng thành 1", () => Assertions.Expect(dlg.GetByLabel("Số lượng")).ToHaveValueAsync("1"));
            await SoftAsync("sau khi nâng thành 1 nút Lưu phải mở", () => Assertions.Expect(Button(dlg, "Lưu")).ToBeEnabledAsync());
            await TypeAsync(dlg.GetByLabel("Số lượng"), "1000001");
            await SoftAsync("1.000.001 không bị chặn/ báo 'Số lượng tối đa 1.000.000.'", () => Assertions.Expect(dlg.GetByText("Số lượng tối đa 1.000.000.")).ToBeVisibleAsync());
            await PickAsync(tl, FormCombo(dlg, tl, "Loại phiếu"), "Hàng hủy");
            await tl.Keyboard.PressAsync("Escape");
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_014()
    {
        CaseId = "ST_M8_014";
        var s = await SewWithAllocationAsync(10);
        try
        {
            await SeedSewing.SaveOutputAsync(s, 0, 10);
            var tl = await AsAsync("TeamDeputy");
            var dlg = await OpenDefectFormAsync(tl);
            await FillDefectAsync(tl, dlg, s, "Nhập sai sản lượng", qty: "1");
            await SoftAsync("Nhập sai sản lượng không ghi chú: không báo bắt buộc + Lưu không disabled", async () =>
            {
                await Assertions.Expect(dlg.GetByText("Vui lòng ghi rõ nhập sai thế nào.")).ToBeVisibleAsync();
                await Assertions.Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
            });
            await PickAsync(tl, FormCombo(dlg, tl, "Loại phiếu"), "Sửa lại");
            await PickAsync(tl, FormCombo(dlg, tl, "Lý do"), "Khác");
            await SoftAsync("Lý do 'Khác' không ghi chú: không báo 'Lý do \"Khác\" bắt buộc ghi chú.'", () => Assertions.Expect(dlg.GetByText("Lý do \"Khác\" bắt buộc ghi chú.")).ToBeVisibleAsync());
            await PickAsync(tl, FormCombo(dlg, tl, "Lý do"), "Bỏ mũi");
            await SoftAsync("Sửa lại + Bỏ mũi: nhãn 'Ghi chú … (không bắt buộc)' thiếu", () => Assertions.Expect(dlg.GetByLabel(new Regex("^Ghi chú"))).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_015()
    {
        CaseId = "ST_M8_015";
        var s = await SewWithAllocationAsync(50);
        try
        {
            await SeedSewing.SaveOutputAsync(s, 0, 50);
            var tl = await AsAsync("TeamDeputy");
            var dlg = await OpenDefectFormAsync(tl);
            var limit = tl.WaitForResponseAsync(r => r.Url.Contains("defect-records/limit"));
            await FillDefectAsync(tl, dlg, s, "Hàng hủy", qty: "60");
            await limit;
            await SoftAsync("thiếu dòng 'Tối đa 50'", () => Assertions.Expect(dlg.GetByText(new Regex("^Tối đa 50"))).ToBeVisibleAsync());
            await SoftAsync("60 không báo 'Vượt trần 50'", () => Assertions.Expect(dlg.GetByText(new Regex("^Vượt trần 50"))).ToBeVisibleAsync());
            await SoftAsync("60: nút Lưu không disabled", () => Assertions.Expect(Button(dlg, "Lưu")).ToBeDisabledAsync());
            await TypeAsync(dlg.GetByLabel("Số lượng"), "50");
            await SoftAsync("50 vẫn bị lỗi/ Lưu disabled", () => Assertions.Expect(Button(dlg, "Lưu")).ToBeEnabledAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    private async Task<ILocator> OpenDefectRowAsync(IPage page, string path)
    {
        await GoAsync(page, path);
        var row = page.GetByRole(AriaRole.Row).Filter(new() { HasText = "Nguyễn Thị Lan" }).First;
        await Assertions.Expect(row).ToBeVisibleAsync();
        return row;
    }

    [Fact]
    public async Task ST_M8_016()
    {
        CaseId = "ST_M8_016";
        var s = await SewWithAllocationAsync(10);
        try
        {
            await SeedSewing.SaveOutputAsync(s, 0, 10);
            await SeedSewing.NewDefectAsync(s, "Rework", 3);
            var tl = await AsAsync("TeamDeputy");
            var row = await OpenDefectRowAsync(tl, Defects);
            await row.GetByRole(AriaRole.Button, new() { Name = "Sửa phiếu" }).ClickAsync();
            var dlg = Modal(tl, "Sửa phiếu lỗi / điều chỉnh");
            await TypeAsync(dlg.GetByLabel("Số lượng"), "2");
            await SoftAsync("để trống 'Lý do sửa (không bắt buộc)' mà không lưu được", async () =>
            {
                await Button(dlg, "Lưu").ClickAsync();
                await AssertToastAsync(tl, "Đã cập nhật phiếu.");
            });
            await tl.GetByRole(AriaRole.Row).Filter(new() { HasText = "Nguyễn Thị Lan" }).First.GetByRole(AriaRole.Button, new() { Name = "Hủy phiếu" }).ClickAsync();
            var cancel = Modal(tl, "Hủy phiếu");
            await cancel.GetByRole(AriaRole.Textbox).FillAsync("ST_AUTO_ ghi sai");
            await Button(cancel, "Xác nhận").ClickAsync();
            await tl.ReloadAsync();
            await SoftAsync("sau hủy không hiện 'Phiếu đã hủy'", () => Assertions.Expect(tl.GetByText("Phiếu đã hủy").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_017()
    {
        CaseId = "ST_M8_017";
        var s = await SewWithAllocationAsync(10);
        try
        {
            await SeedSewing.SaveOutputAsync(s, 0, 10);
            await SeedSewing.NewDefectAsync(s, "Rework", 3);
            var mgr = await AsAsync("Manager");
            var row = await OpenDefectRowAsync(mgr, "/manager/defect-records");
            await row.GetByRole(AriaRole.Button, new() { Name = "Sửa phiếu" }).ClickAsync();
            var dlg = Modal(mgr, "Sửa phiếu lỗi / điều chỉnh");
            await TypeAsync(dlg.GetByLabel("Số lượng"), "2");
            await SoftAsync("thiếu lý do: không báo 'Quản đốc sửa phiếu phải nhập lý do.' / Lưu không disabled", async () =>
            {
                await Assertions.Expect(dlg.GetByText("Quản đốc sửa phiếu phải nhập lý do.")).ToBeVisibleAsync();
                await Assertions.Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
            });
            await SoftAsync("Ngày/Dòng đơn sửa được", async () =>
            {
                await Assertions.Expect(dlg.GetByLabel("Ngày")).ToBeDisabledAsync();
                await Assertions.Expect(dlg.GetByLabel("Dòng đơn")).ToBeDisabledAsync();
            });
            await dlg.GetByLabel("Lý do sửa").FillAsync("ST_AUTO_ sua so");
            await Button(dlg, "Lưu").ClickAsync();
            await SoftAsync("có lý do mà không lưu được", () => AssertToastAsync(mgr, "Đã cập nhật phiếu."));
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_018()
    {
        CaseId = "ST_M8_018";
        var tl = await AsAsync("TeamDeputy", Defects);
        var from = tl.GetByPlaceholder("Từ ngày");
        var to = tl.GetByPlaceholder("Đến ngày");
        await UiKit.DateAsync(from, DateTime.Now.AddDays(-366).ToString("dd/MM/yyyy"));
        await UiKit.DateAsync(to, DateTime.Now.ToString("dd/MM/yyyy"));
        await SoftAsync("366 ngày báo lỗi khoảng lọc", () => Assertions.Expect(tl.GetByText("Khoảng ngày lọc tối đa 366 ngày.")).ToHaveCountAsync(0));
        var calls = 0;
        tl.Request += (_, r) => { if (r.Url.Contains("/defect-records") && r.Method == "GET") calls++; };
        await UiKit.DateAsync(from, DateTime.Now.AddDays(-367).ToString("dd/MM/yyyy"));
        await SoftAsync("367 ngày không báo 'Khoảng ngày lọc tối đa 366 ngày.'", () => Assertions.Expect(tl.GetByText("Khoảng ngày lọc tối đa 366 ngày.")).ToBeVisibleAsync());
        await SoftAsync("367 ngày vẫn gọi API", () => Task.Run(() => calls.Should().Be(0)));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M8_019()
    {
        CaseId = "ST_M8_019";
        var s = await SewWithAllocationAsync(10);
        try
        {
            await SeedSewing.SaveOutputAsync(s, 0, 10);
            await SeedSewing.NewDefectAsync(s, "Scrap", 5);
            var tl = await AsAsync("TeamDeputy");
            var row = await OpenDefectRowAsync(tl, Defects);
            await row.GetByRole(AriaRole.Button, new() { Name = "Đơn cắt bù" }).ClickAsync();
            var dlg = tl.GetByRole(AriaRole.Dialog).First;
            await dlg.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Thêm chi tiết$") }).ClickAsync();
            await dlg.GetByRole(AriaRole.Combobox).First.ClickAsync();
            await tl.Keyboard.TypeAsync("Thân trước");
            await tl.Keyboard.PressAsync("Enter");
            await TypeAsync(dlg.GetByRole(AriaRole.Spinbutton).First, "5");
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Gửi đơn" }).ClickAsync();
            await SoftAsync("thiếu toast 'Đã gửi đơn cắt bù cho Quản đốc duyệt.'", () => AssertToastAsync(tl, "Đã gửi đơn cắt bù cho Quản đốc duyệt."));
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_020()
    {
        CaseId = "ST_M8_020";
        var s = await SewWithAllocationAsync(10);
        try
        {
            await SeedSewing.SaveOutputAsync(s, 0, 10);
            await SeedSewing.NewDefectAsync(s, "Scrap", 5);
            var tl = await AsAsync("TeamDeputy");
            var row = await OpenDefectRowAsync(tl, Defects);
            await row.GetByRole(AriaRole.Button, new() { Name = "Đơn cắt bù" }).ClickAsync();
            var dlg = tl.GetByRole(AriaRole.Dialog).First;
            await dlg.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Thêm chi tiết$") }).ClickAsync();
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Gửi đơn" }).ClickAsync(new() { Force = true });
            await SoftAsync("không chọn chi tiết: không báo 'Chọn chi tiết cần cắt bù.'", () => Assertions.Expect(dlg.GetByText("Chọn chi tiết cần cắt bù.")).ToBeVisibleAsync());
            var qty = dlg.GetByRole(AriaRole.Spinbutton).First;
            await TypeAsync(qty, "6");
            await SoftAsync("SL 6 (> 5) không bị chặn", () => Assertions.Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync());
            await TypeAsync(qty, "0");
            await SoftAsync("SL 0 không bị chặn", () => Assertions.Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_021()
    {
        CaseId = "ST_M8_021";
        // Trên DB cục bộ: chuyển phiếu của CNMAY1 sang người khác để dựng trạng thái "chưa có phiếu" (phiếu không xóa được qua API).
        if (LocalDb.Enabled) LocalDb.Query($"UPDATE DefectRecord SET ResponsibleWorkerId = (SELECT TOP 1 EmployeeId FROM Employee WHERE EmployeeId <> {SeedKit.WorkerEmployeeId} AND EmployeeCode LIKE 'CNMAY%') WHERE ResponsibleWorkerId = {SeedKit.WorkerEmployeeId}");
        var w = await AsAsync("Worker", "/my-defects");
        var empty = w.GetByText("Bạn chưa có phiếu nào.");
        var rows = w.GetByRole(AriaRole.Row).Filter(new() { HasText = "Hàng hủy" }).Or(w.GetByRole(AriaRole.Row).Filter(new() { HasText = "Sửa lại" }));
        await Assertions.Expect(empty.Or(rows.First)).ToBeVisibleAsync();
        // Công nhân chỉ tạo được qua dữ liệu RJ (không seed được) và phiếu lỗi không xóa được: tài khoản Worker đã có phiếu từ ca khác thì không dựng được trạng thái 'chưa có phiếu'.
        Skip.If(await empty.CountAsync() == 0, "Không dựng được công nhân chưa có phiếu (công nhân chỉ tạo qua RJ, phiếu không xóa được): bỏ qua.");
        await SoftAsync("không có phiếu mà không hiện 'Bạn chưa có phiếu nào.'", () => Assertions.Expect(empty).ToBeVisibleAsync());
        SoftVerify();
    }
    [Theory]
    [InlineData("ST_M8_022", "Worker", "/defect-records")]
    [InlineData("ST_M8_022", "Worker", "/manager/output-records")]
    [InlineData("ST_M8_022", "TeamLeaderCutting", "/output-records")]
    [InlineData("ST_M8_022", "TeamLeader", "/manager/defect-records")]
    public async Task ST_M8_022(string caseId, string role, string url)
    {
        CaseId = caseId;
        var page = await AsAsync(role);
        await page.GotoAsync(url);
        await SoftAsync($"{role} gõ {url} không redirect '/'", async () =>
        {
            await page.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/");
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M8_023()
    {
        CaseId = "ST_M8_023";
        var s = await SewWithAllocationAsync(10);
        try
        {
            foreach (var i in Enumerable.Range(0, s.OperationIds.Length)) await SeedSewing.SaveOutputAsync(s, i, 10);
            await SeedSewing.NewQcAsync(s, 5);
            var tl = await AsAsync("TeamDeputy");
            var dlg = await OpenDefectFormAsync(tl);
            await PickAsync(tl, FormCombo(dlg, tl, "Loại phiếu"), "QA/QC làm mất");
            await SoftAsync("thiếu công đoạn cố định 'Kiểm hoàn thiện (QA/QC)'", () => Assertions.Expect(dlg.Locator(".ant-form-item").Filter(new() { Has = tl.GetByText("Công đoạn", new() { Exact = true }) }).Locator("input")).ToHaveValueAsync("Kiểm hoàn thiện (QA/QC)"));
            await SoftAsync("không ẩn ô 'Lý do'", () => Assertions.Expect(dlg.Locator(".ant-form-item").Filter(new() { Has = tl.GetByText("Lý do", new() { Exact = true }) })).ToHaveCountAsync(0));
            await PickAsync(tl, FormCombo(dlg, tl, "Chọn đơn hàng"), s.OrderCode);
            await PickAsync(tl, FormCombo(dlg, tl, "Dòng đơn"), "Trắng - M");
            await dlg.Locator(".ant-form-item").Filter(new() { HasText = "QA/QC làm mất", HasNotText = "Loại phiếu" }).GetByRole(AriaRole.Combobox).First.ClickAsync();
            // Dropdown "Dòng đơn" còn đang đóng dần: bỏ qua mục của nó để không bấm nhầm.
            var qaOption = Options(tl).Filter(new() { HasNotText = "Trắng - M" }).First;
            await SoftAsync("ô 'QA/QC làm mất' không liệt kê QaQc", () => Assertions.Expect(qaOption).ToBeVisibleAsync());
            await qaOption.ClickAsync();
            await TypeAsync(dlg.GetByLabel("Số lượng"), "2");
            // Form chỉ kiểm ô lý do khi giá trị đổi (validateTrigger mặc định onChange): gõ rồi xóa để ô trống thì mới báo lỗi và khóa Lưu.
            var noteBox = dlg.GetByLabel(new Regex("^Lý do làm mất"));
            await noteBox.FillAsync("x");
            await noteBox.FillAsync("");
            await SoftAsync("thiếu 'Vui lòng ghi rõ làm mất thế nào.' + Lưu disabled", async () =>
            {
                await Assertions.Expect(dlg.GetByText("Vui lòng ghi rõ làm mất thế nào.")).ToBeVisibleAsync();
                await Assertions.Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
            });
            await dlg.GetByLabel(new Regex("^Lý do làm mất")).FillAsync("ST_AUTO_ lam mat ho so");
            await Button(dlg, "Lưu").ClickAsync();
            await SoftAsync("không ghi được phiếu QA/QC làm mất", () => AssertToastAsync(tl, "Đã ghi phiếu và thông báo cho công nhân."));
            var qa = await AsAsync("QaQc", "/qc-batches");
            await SoftAsync("QC không có Tag 'QA/QC làm mất · phiếu'", () => Assertions.Expect(qa.GetByText(new Regex("QA/QC làm mất · phiếu")).First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_024()
    {
        CaseId = "ST_M8_024";
        var s = await SewWithAllocationAsync(10);
        try
        {
            foreach (var i in Enumerable.Range(0, s.OperationIds.Length)) await SeedSewing.SaveOutputAsync(s, i, 10);
            await SeedSewing.NewQcAsync(s, 10);
            var tl = await AsAsync("TeamDeputy");
            var dlg = await OpenDefectFormAsync(tl);
            await PickAsync(tl, FormCombo(dlg, tl, "Loại phiếu"), "QA/QC làm mất");
            await PickAsync(tl, FormCombo(dlg, tl, "Chọn đơn hàng"), s.OrderCode);
            await PickAsync(tl, FormCombo(dlg, tl, "Dòng đơn"), "Trắng - M");
            await dlg.Locator(".ant-form-item").Filter(new() { HasText = "QA/QC làm mất", HasNotText = "Loại phiếu" }).GetByRole(AriaRole.Combobox).First.ClickAsync();
            await Options(tl).First.ClickAsync();
            await TypeAsync(dlg.GetByLabel("Số lượng"), "11");
            await SoftAsync("thiếu 'Tối đa 10'", () => Assertions.Expect(dlg.GetByText(new Regex("^Tối đa 10"))).ToBeVisibleAsync());
            await SoftAsync("11 không báo 'Vượt trần 10'", () => Assertions.Expect(dlg.GetByText(new Regex("^Vượt trần 10"))).ToBeVisibleAsync());
            await TypeAsync(dlg.GetByLabel("Số lượng"), "10");
            await SoftAsync("10 vẫn bị lỗi vượt trần", () => Assertions.Expect(dlg.GetByText(new Regex("^Vượt trần"))).ToHaveCountAsync(0));
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_025()
    {
        CaseId = "ST_M8_025";
        var s = await SewWithAllocationAsync(10);
        try
        {
            var tl = await AsAsync("TeamDeputy");
            var dlg = await OpenDefectFormAsync(tl);
            await PickAsync(tl, FormCombo(dlg, tl, "Loại phiếu"), "Sửa lại");
            await TypeAsync(dlg.GetByLabel("Số lượng"), "1000000");
            await SoftAsync("loại phiếu có trần null vẫn hiện 'Tối đa'", () => Assertions.Expect(dlg.GetByText(new Regex("^Tối đa [0-9.]+ ·"))).ToHaveCountAsync(0));
            await TypeAsync(dlg.GetByLabel("Số lượng"), "1000001");
            await SoftAsync("1.000.001 không bị chặn", () => Assertions.Expect(dlg.GetByText("Số lượng tối đa 1.000.000.")).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_026()
    {
        CaseId = "ST_M8_026";
        var s = await SewWithAllocationAsync(50);
        try
        {
            await SeedSewing.SaveOutputAsync(s, 0, 50);
            var tl = await AsAsync("TeamDeputy");
            var dlg = await OpenDefectFormAsync(tl);
            await FillDefectAsync(tl, dlg, s, "Hàng hủy", qty: "50");
            await SeedSewing.NewDefectAsync(s, "Scrap", 20);
            await Button(dlg, "Lưu").ClickAsync(new() { Force = true });
            await SoftAsync("BE không trả lỗi vượt trần rõ ràng", () => Assertions.Expect(Errors(tl).First).ToBeVisibleAsync());
            await SoftAsync("modal bị đóng/trắng trang", () => Assertions.Expect(dlg).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_027()
    {
        CaseId = "ST_M8_027";
        _realtime = true;
        var s = await SewWithAllocationAsync(50);
        try
        {
            await SeedSewing.SaveOutputAsync(s, 0, 40);
            var defect = await SeedSewing.NewDefectAsync(s, "Rework", 3);
            var tl = await AsAsync("TeamDeputy", Defects);
            await Assertions.Expect(tl.GetByRole(AriaRole.Row).Filter(new() { HasText = "Nguyễn Thị Lan" }).First).ToBeVisibleAsync();
            var mgr = await AsAsync("Manager", "/manager/defect-records");
            var row = mgr.GetByRole(AriaRole.Row).Filter(new() { HasText = "Nguyễn Thị Lan" }).First;
            await row.GetByRole(AriaRole.Button, new() { Name = "Sửa phiếu" }).ClickAsync();
            var dlg = Modal(mgr, "Sửa phiếu lỗi / điều chỉnh");
            await TypeAsync(dlg.GetByLabel("Số lượng"), "7");
            await dlg.GetByLabel("Lý do sửa").FillAsync("ST_AUTO_ sua realtime");
            await Button(dlg, "Lưu").ClickAsync();
            await SoftAsync("màn TL không tự cập nhật số lượng mới không reload", () => Assertions.Expect(tl.GetByRole(AriaRole.Row).Filter(new() { HasText = "Nguyễn Thị Lan" }).First.GetByText("7").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M8_028()
    {
        CaseId = "ST_M8_028";
        var s = await SewWithAllocationAsync(10);
        try
        {
            foreach (var i in Enumerable.Range(0, s.OperationIds.Length)) await SeedSewing.SaveOutputAsync(s, i, 10);
            await SeedSewing.NewQcAsync(s, 5);
            var workers = await SeedKit.CallAsync("TeamDeputy", HttpMethod.Get, "/common/hr-lookups/team-members?teamId=" + SeedSewing.SewingTeamId);
            var qcId = workers.EnumerateArray().First(m => m.GetProperty("role").GetString() == "QaQc").GetProperty("employeeId").GetInt32();
            await SeedKit.CallAsync("TeamDeputy", HttpMethod.Post, "/team-leader/defect-records", new
            {
                workDate = DateTime.Now.ToString("yyyy-MM-dd"), orderLineId = s.OrderLineIds[0], operationId = 0, responsibleWorkerId = qcId,
                defectType = "QcLoss", quantity = 2, reasonCode = "Other", reasonNote = "ST_AUTO_ lam mat",
            });
            var tl = await AsAsync("TeamDeputy", Defects);
            var row = tl.GetByRole(AriaRole.Row).Filter(new() { HasText = "QA/QC làm mất" }).First;
            await row.GetByRole(AriaRole.Button, new() { Name = "Hủy phiếu" }).ClickAsync();
            var cancel = Modal(tl, "Hủy phiếu");
            await cancel.GetByRole(AriaRole.Textbox).FillAsync("ST_AUTO_ huy phieu mat");
            await Button(cancel, "Xác nhận").ClickAsync();
            await SoftAsync("phiếu không chuyển 'Phiếu đã hủy'", () => Assertions.Expect(tl.GetByText("Phiếu đã hủy").First).ToBeVisibleAsync());
            var qa = await AsAsync("QaQc", "/qc-batches");
            await SoftAsync("Tag 'QA/QC làm mất' vẫn còn sau khi hủy phiếu", () => Assertions.Expect(qa.GetByText(new Regex("QA/QC làm mất · phiếu"))).ToHaveCountAsync(0));
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    protected override bool BlockRealtime => !(CaseId is "ST_M8_027");
}
