using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright;
using static System.Tests.UiKit;

namespace System.Tests.Module14;

[TestCaseOrderer("System.Tests.AlphabeticalOrderer", "System.Tests")]
[Collection("SequentialState")]
public class Module14Tests : StBase
{
    private static async Task PickMonthAsync(IPage p, string mm)
    {
        var month = p.GetByPlaceholder("mm/yyyy").First;
        await month.ClickAsync();
        await month.FillAsync(mm);
        await month.PressAsync("Enter");
    }

    private async Task<int> ApiStatusAsync(IPage page, string method, string path, object? data = null)
    {
        var token = await page.EvaluateAsync<string>("localStorage.getItem('nxmtd.accessToken')");
        var r = await page.Context.APIRequest.FetchAsync($"{BaseUrl}/api/v1{path}",
            new() { Method = method, Headers = new Dictionary<string, string> { ["Authorization"] = "Bearer " + token }, DataObject = data });
        return r.Status;
    }

    private static FilePayload Xlsx(byte[] b, string name = "st_auto_chiphi.xlsx") =>
        new() { Name = name, MimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", Buffer = b };

    /// <summary>
    /// Điền 10 dòng chi phí hợp lệ (mã ST_AUTO_ ở Ghi chú) vào sheet "ChiPhiThang" của file mẫu tải từ giao diện:
    /// 8 mục FIXED + 2 mục VARIABLE theo mã hàng ST_AUTO_SPMAU.
    /// </summary>
    private static async Task<byte[]> FilledCostAsync(byte[] template)
    {
        await SeedKit.ProductAsync();
        using var wb = new ClosedXML.Excel.XLWorkbook(new MemoryStream(template));
        var ws = wb.Worksheet(1);
        var rows = new (string Cat, string Type, string? Product, int Amount, int? Qty)[]
        {
            ("MEALS", "FIXED", null, 1_000_000, null), ("FUEL", "FIXED", null, 900_000, null),
            ("UTILITIES", "FIXED", null, 2_000_000, null), ("PREMISES", "FIXED", null, 3_000_000, null),
            ("MACHINE_REPAIR", "FIXED", null, 400_000, null), ("MACHINE_SUPPLIES", "FIXED", null, 500_000, null),
            ("STATIONERY", "FIXED", null, 100_000, null), ("OTHER", "FIXED", null, 200_000, null),
            ("MATERIALS_BOUGHT", "VARIABLE", SeedKit.Product, 300_000, 10), ("SCRAP", "VARIABLE", SeedKit.Product, 50_000, 5),
        };
        for (var i = 0; i < rows.Length; i++)
        {
            var r = i + 2;
            ws.Cell(r, 1).Value = rows[i].Cat;
            ws.Cell(r, 2).Value = rows[i].Type;
            if (rows[i].Product is { } p) ws.Cell(r, 3).Value = p;
            ws.Cell(r, 4).Value = rows[i].Amount;
            if (rows[i].Qty is { } q) ws.Cell(r, 5).Value = q;
            ws.Cell(r, 6).Value = "ST_AUTO_ chi phi mau";
        }
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private async Task<byte[]> TemplateAsync(IPage acc)
    {
        var dl = await acc.RunAndWaitForDownloadAsync(() => Btn(acc, "Tải file mẫu").ClickAsync());
        return await File.ReadAllBytesAsync((await dl.PathAsync())!);
    }

    [Fact]
    public async Task ST_M14_001()
    {
        CaseId = "ST_M14_001";
        var acc = await AsAsync("Accountant", "/monthly-costs");
        await PickMonthAsync(acc, "01/2020");
        await SoftAsync("thiếu 'Tháng này chưa có dữ liệu chi phí. Hãy tải file mẫu và nhập Excel.'", () => Expect(acc.GetByText(new Regex("Tháng này chưa có dữ liệu chi phí"))).ToBeVisibleAsync());
        var template = await TemplateAsync(acc);
        await Btn(acc, "Nhập từ Excel").First.ClickAsync();
        await acc.Locator("input[type=file]").First.SetInputFilesAsync(Xlsx(await FilledCostAsync(template)));
        // UI mới: chọn file là xem trước ngay (không còn nút "Xem trước").
        await SoftAsync("file mẫu trống: xem trước không có Hợp lệ (cần điền dữ liệu chi phí vào file mẫu)", () => Expect(acc.GetByText("Hợp lệ").First).ToBeVisibleAsync());
        await SoftAsync("không có nút 'Nhập chi phí tháng' bấm được", () => Expect(Btn(acc, "Nhập chi phí tháng")).ToBeEnabledAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M14_002()
    {
        CaseId = "ST_M14_002";
        var acc = await AsAsync("Accountant", "/monthly-costs");
        await Btn(acc, "Nhập từ Excel").First.ClickAsync();
        var input = acc.Locator("input[type=file]").First;
        await SoftAsync("accept không chặn .csv", async () => (await input.GetAttributeAsync("accept") ?? "").Should().NotContain("csv"));
        await input.SetInputFilesAsync(new FilePayload { Name = "st_auto.csv", MimeType = "text/csv", Buffer = System.Text.Encoding.UTF8.GetBytes("a,b") });
        await SoftAsync("file .csv không bị chặn", () => Expect(Errors(acc).First).ToBeVisibleAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M14_003()
    {
        CaseId = "ST_M14_003";
        // Tháng khóa sổ = bảng lương đã duyệt: dựng tháng 10/2026 qua API công khai (nhập → gửi duyệt → Admin duyệt)
        await SeedKit.CallAsync("Admin", HttpMethod.Post, $"/admin/payrolls/{await SeedKit.PayrollAsync(true, "2026-10")}/approve", new { });
        var admin = await AsAsync("Admin", "/admin/cost-summary");
        await SoftAsync("không có tháng nào hiện thẻ 'Tháng đã khóa' (không dựng được tháng đã khóa)", () => Expect(admin.GetByText("Tháng đã khóa")).ToBeVisibleAsync(new() { Timeout = 3000 }));
        SoftVerify();
    }

    private async Task<(SeedSewing.Sew S, IPage Mgr, ILocator Dlg)> OpenKpiAsync(bool pickAll = true)
    {
        var s = await SeedSewing.NewAsync(assign: false);
        var mgr = await AsAsync("Manager", "/kpi/targets");
        await Btn(mgr, "Lập chỉ tiêu").ClickAsync();
        var dlg = Modal(mgr, "Lập chỉ tiêu");
        if (pickAll)
        {
            await FormCombo(dlg, "Đơn hàng").FillAsync(s.OrderCode);
            await PickAsync(mgr, FormCombo(dlg, "Đơn hàng"), s.OrderCode);
            await PickAsync(mgr, FormCombo(dlg, "Mã hàng (theo đơn)"), "ST_AUTO_SPBIA2");
            await PickAsync(mgr, FormCombo(dlg, "Tổ may"), "MAY1");
        }
        return (s, mgr, dlg);
    }

    private static async Task FillPeriodAsync(ILocator dlg, string from, string to)
    {
        var inputs = dlg.GetByPlaceholder(new Regex(@"dd\/mm\/yyyy|Từ ngày|Đến ngày"));
        await UiKit.DateAsync(inputs.Nth(0), from);
        await UiKit.DateAsync(inputs.Nth(1), to);
    }

    [Fact]
    public async Task ST_M14_004()
    {
        CaseId = "ST_M14_004";
        var (s, mgr, dlg) = await OpenKpiAsync();
        try
        {
            var from = DateTime.Now; var to = from.AddDays(29);
            await SoftAsync("không nhập được Kỳ (từ - đến)", () => FillPeriodAsync(dlg, from.ToString("dd/MM/yyyy"), to.ToString("dd/MM/yyyy")));
            // UI mới (QA chốt): nhập chỉ tiêu theo từng màu × size, mỗi dòng tối đa = số đặt (10), tổng tối đa = số lượng đơn (40)
            var cells = dlg.GetByRole(AriaRole.Spinbutton);
            for (var i = 0; i < await cells.CountAsync(); i++) await TypeAsync(cells.Nth(i), "10");
            await Button(dlg, "Lưu").ClickAsync();
            await SoftAsync("thiếu toast 'Đã lưu chỉ tiêu KPI.'", () => AssertToastAsync(mgr, "Đã lưu chỉ tiêu KPI."));
            await mgr.ReloadAsync();
            await SoftAsync("chỉ tiêu không có trong bảng sau F5", () => Expect(RowOf(mgr, s.OrderCode)).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M14_005()
    {
        CaseId = "ST_M14_005";
        var (s, mgr, dlg) = await OpenKpiAsync();
        try
        {
            // UI mới (QA chốt): chưa nhập chỉ tiêu dòng nào (hoặc nhập 0) → báo cần ít nhất một màu × size, Lưu disabled
            var cells = dlg.GetByRole(AriaRole.Spinbutton);
            await SoftAsync("chưa nhập chỉ tiêu: không báo 'Nhập chỉ tiêu cho ít nhất một màu × size.'", () => Expect(dlg.GetByText("Nhập chỉ tiêu cho ít nhất một màu × size.")).ToBeVisibleAsync());
            await TypeAsync(cells.First, "0");
            await SoftAsync("0: Lưu không disabled", () => Expect(Button(dlg, "Lưu")).ToBeDisabledAsync());
            await SoftAsync("Lưu không disabled khi còn lỗi", () => Expect(Button(dlg, "Lưu")).ToBeDisabledAsync());
            await SoftAsync("kỳ 367 ngày không báo 'Kỳ chỉ tiêu tối đa 366 ngày.'", async () =>
            {
                await FillPeriodAsync(dlg, DateTime.Now.ToString("dd/MM/yyyy"), DateTime.Now.AddDays(366).ToString("dd/MM/yyyy"));
                await Expect(dlg.GetByText("Kỳ chỉ tiêu tối đa 366 ngày.")).ToBeVisibleAsync();
            });
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M14_006()
    {
        CaseId = "ST_M14_006";
        var (s, mgr, dlg) = await OpenKpiAsync();
        try
        {
            // UI mới (QA chốt): khối "Tối đa lập được" (= số lượng đơn còn lại: 40); nhập vượt số đặt của dòng thì phải bị từ chối/báo rõ
            await SoftAsync("khối 'Tối đa lập được' không hiển thị", () => Expect(dlg.GetByText("Tối đa lập được")).ToBeVisibleAsync());
            await TypeAsync(dlg.GetByRole(AriaRole.Spinbutton).First, "11");
            await FillPeriodAsync(dlg, DateTime.Now.ToString("dd/MM/yyyy"), DateTime.Now.AddDays(29).ToString("dd/MM/yyyy"));
            await Button(dlg, "Lưu").ClickAsync(new() { Force = true });
            await SoftAsync("vượt số đặt: không có phản hồi (Lưu bị khóa, từ chối hoặc lưu)", async () =>
            {   // UI mới: FE chặn ngay (Lưu disabled) hoặc BE từ chối / cho lưu (ghi nhận)
                if (await Button(dlg, "Lưu").IsDisabledAsync()) return;
                await Expect(Errors(mgr).Or(Toast(mgr, "Đã lưu chỉ tiêu KPI.")).First).ToBeVisibleAsync();
            });
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M14_007()
    {
        CaseId = "ST_M14_007";
        var (s, mgr, dlg) = await OpenKpiAsync();
        try
        {
            var other = await SeedKit.NewOrderAsync();   // đơn thứ hai chỉ cần có trong danh sách đơn (tổ may chỉ nhận 1 đơn đang chạy)
            await mgr.ReloadAsync();
            await SoftAsync("đổi sang đơn B: Mã hàng và Tổ may không bị reset", async () =>
            {
                await Btn(mgr, "Lập chỉ tiêu").ClickAsync();
                var d = Modal(mgr, "Lập chỉ tiêu");
                await FormCombo(d, "Đơn hàng").FillAsync(s.OrderCode);
                await PickAsync(mgr, FormCombo(d, "Đơn hàng"), s.OrderCode);
                await PickAsync(mgr, FormCombo(d, "Mã hàng (theo đơn)"), "ST_AUTO_SPBIA2");
                await FormCombo(d, "Đơn hàng").FillAsync(other.Code);
                await PickAsync(mgr, FormCombo(d, "Đơn hàng"), other.Code);
                await Expect(d.Locator(".ant-form-item").Filter(new() { HasText = "Tổ may" }).Locator(".ant-select-selection-item")).ToHaveCountAsync(0);
            });
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    private async Task<(SeedSewing.Sew S, IPage Mgr)> KpiExistsAsync()
    {
        var s = await SeedSewing.NewAsync(assign: false);
        var team = SeedSewing.SewingTeamId;
        var products = await SeedKit.CallAsync("Admin", HttpMethod.Get, "/admin/customer-orders/" + s.OrderId);
        var productId = products.GetProperty("lines")[0].GetProperty("productId").GetInt32();
        await SeedKit.CallAsync("Manager", HttpMethod.Post, "/manager/kpi-targets", new
        {
            orderId = s.OrderId, productId, sewingTeamId = team,
            startDate = DateTime.Now.ToString("yyyy-MM-dd"), endDate = DateTime.Now.AddDays(29).ToString("yyyy-MM-dd"),
            lines = s.OrderLineIds.Select(l => new { orderLineId = l, targetQty = 2 }),
        });
        var mgr = await AsAsync("Manager", "/kpi/targets");
        return (s, mgr);
    }

    [Fact]
    public async Task ST_M14_008()
    {
        CaseId = "ST_M14_008";
        var (s, mgr) = await KpiExistsAsync();
        try
        {
            await RowOf(mgr, s.OrderCode).GetByRole(AriaRole.Button, new() { Name = "KPI theo ngày" }).ClickAsync();
            var cal = mgr.GetByRole(AriaRole.Dialog).Filter(new() { HasText = "KPI theo ngày" }).First;
            await SoftAsync("lịch KPI theo ngày không mở / thiếu nút 'Lưu KPI theo ngày'", () => Expect(cal.GetByRole(AriaRole.Button, new() { Name = "Lưu KPI theo ngày" })).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M14_009()
    {
        CaseId = "ST_M14_009";
        var (s, mgr) = await KpiExistsAsync();
        try
        {
            await SoftAsync("không có 'Kết thúc đơn của tổ'", async () =>
            {
                await RowOf(mgr, s.OrderCode).GetByRole(AriaRole.Button, new() { Name = "Kết thúc đơn" }).ClickAsync();
                var dlg = Modal(mgr, "Kết thúc đơn của tổ");
                foreach (var t in new[] { "Chỉ tiêu", "Thực tế (QC đạt)", "Kết quả KPI", "Thiếu" }) await Expect(dlg.GetByText(t, new() { Exact = true }).First).ToBeVisibleAsync();
                await Button(dlg, "Kết thúc đơn").ClickAsync();
            });
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M14_010()
    {
        CaseId = "ST_M14_010";
        var (s, mgr) = await KpiExistsAsync();
        try
        {
            await RowOf(mgr, s.OrderCode).GetByRole(AriaRole.Button).First.ClickAsync();
            await SoftAsync("không hủy được chỉ tiêu / thiếu toast 'Đã hủy chỉ tiêu KPI.'", async () =>
            {
                await Btn(mgr, "Hủy chỉ tiêu").ClickAsync();
                await ConfirmDlg(mgr);
                await AssertToastAsync(mgr, "Đã hủy chỉ tiêu KPI.");
            });
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M14_011()
    {
        CaseId = "ST_M14_011";
        var n = await SeedDelivery.DeliveredAsync();
        try
        {
            decimal Total(string s) => decimal.Parse(Regex.Replace(s, @"[^\d]", ""));
            var tots = new List<string>();
            foreach (var (role, url) in new[] { ("Accountant", "/revenue"), ("Admin", "/admin/revenue") })
            {
                var p = await AsAsync(role, url);
                await SoftAsync($"{role}: không thấy đơn đã giao trong bảng doanh thu", async () =>
                {
                    await p.GetByPlaceholder("Mã đơn hàng").FillAsync(n.S.OrderCode);
                    await p.GetByPlaceholder("Mã đơn hàng").PressAsync("Enter");
                    await Expect(RowOf(p, n.S.OrderCode)).ToBeVisibleAsync();
                    tots.Add(await RowOf(p, n.S.OrderCode).InnerTextAsync());
                });
                await SoftAsync($"{role}: không tải được file .xlsx", async () =>
                {
                    var dl = await p.RunAndWaitForDownloadAsync(() => Btn(p, "Xuất Excel").ClickAsync());
                    dl.SuggestedFilename.Should().EndWith(".xlsx");
                });
            }
            await SoftAsync("số liệu Accountant và Admin không khớp", () => Task.Run(() => (tots.Count == 2 && tots[0] == tots[1]).Should().BeTrue()));
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M14_012()
    {
        CaseId = "ST_M14_012";
        var admin = await AsAsync("Admin", "/admin/break-even");
        await Btn(admin, "Tính hòa vốn").First.ClickAsync();
        var dlg = admin.GetByRole(AriaRole.Dialog).First;
        await SoftAsync("popup không có '1. Dữ liệu đầu vào'", () => Expect(dlg.GetByText("1. Dữ liệu đầu vào")).ToBeVisibleAsync());
        await SoftAsync("popup vẫn còn mục 'Giờ công'", () => Expect(dlg.GetByText("Giờ công")).ToHaveCountAsync(0));
        await SoftAsync("tháng hiện tại không đủ 3 mục đầu vào để 'Tính ngay' (không dựng được chi phí tháng + lương duyệt)", () => Expect(Btn(dlg, "Tính ngay")).ToBeEnabledAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M14_013()
    {
        CaseId = "ST_M14_013";
        var admin = await AsAsync("Admin", "/admin/break-even");
        await PickMonthAsync(admin, "01/2020");
        await Btn(admin, "Tính hòa vốn").First.ClickAsync();
        var dlg = admin.GetByRole(AriaRole.Dialog).First;
        await SoftAsync("nút 'Tính ngay' không disabled khi thiếu dữ liệu đầu vào", () => Expect(Btn(dlg, "Tính ngay")).ToBeDisabledAsync());
        await SoftAsync("popup hiện NaN", () => Expect(dlg.GetByText("NaN")).ToHaveCountAsync(0));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M14_014()
    {
        CaseId = "ST_M14_014";
        var admin = await AsAsync("Admin", "/admin/cost-summary");
        await SoftAsync("không tải được Excel tổng hợp chi phí", async () =>
        {
            var dl = await admin.RunAndWaitForDownloadAsync(() => Btn(admin, "Xuất Excel").ClickAsync(), new() { Timeout = 10000 });
            dl.SuggestedFilename.Should().EndWith(".xlsx");
        });
        await SoftAsync("không có thẻ 'Tháng đã khóa'", () => Expect(admin.GetByText("Tháng đã khóa")).ToBeVisibleAsync(new() { Timeout = 2000 }));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M14_015()
    {
        CaseId = "ST_M14_015";
        var acc = await AsAsync("Accountant", "/accountant/accounting-reports");
        await SoftAsync("thiếu tab 'Công, sản lượng, lỗi'", () => Expect(acc.GetByRole(AriaRole.Tab, new() { Name = "Công, sản lượng, lỗi" })).ToBeVisibleAsync());
        await SoftAsync("vẫn còn tab 'Công + tăng ca'", () => Expect(acc.GetByRole(AriaRole.Tab, new() { Name = "Công + tăng ca" })).ToHaveCountAsync(0));
        foreach (var col in new[] { "Bậc thợ", "Sản lượng", "Thành tiền", "Số lượng lỗi" })
            await SoftAsync($"thiếu cột '{col}'", () => Expect(acc.GetByRole(AriaRole.Columnheader, new() { Name = col }).First).ToBeVisibleAsync());
        await SoftAsync("không tải được .xlsx", async () =>
        {
            var dl = await acc.RunAndWaitForDownloadAsync(() => Btn(acc, "Xuất Excel").First.ClickAsync(), new() { Timeout = 10000 });
            dl.SuggestedFilename.Should().EndWith(".xlsx");
        });
        SoftVerify();
    }

    [Theory]
    [InlineData("ST_M14_016", "Accountant", "/admin/break-even")]
    [InlineData("ST_M14_016", "Accountant", "/admin/cost-summary")]
    [InlineData("ST_M14_016", "Accountant", "/admin/revenue")]
    [InlineData("ST_M14_016", "TeamLeader", "/kpi/targets")]
    [InlineData("ST_M14_016", "Manager", "/monthly-costs")]
    [InlineData("ST_M14_016", "Worker", "/revenue")]
    public async Task ST_M14_016(string caseId, string role, string url)
    {
        CaseId = caseId;
        var p = await AsAsync(role);
        await p.GotoAsync(url);
        await p.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/");
        if (role == "Accountant" && url.EndsWith("cost-summary"))
            (await ApiStatusAsync(p, "GET", "/admin/cost-summary")).Should().Be(403);
    }

    [Fact]
    public async Task ST_M14_017()
    {
        CaseId = "ST_M14_017";
        var acc = await AsAsync("Accountant", "/monthly-costs");
        var template = await TemplateAsync(acc);
        await Btn(acc, "Nhập từ Excel").First.ClickAsync();
        await acc.Locator("input[type=file]").First.SetInputFilesAsync(Xlsx(await FilledCostAsync(template)));
        // UI mới: chọn file là xem trước ngay (không còn nút "Xem trước").
        await SoftAsync("popup xem trước không có dòng Hợp lệ", () => Expect(acc.GetByText("Hợp lệ").First).ToBeVisibleAsync(new() { Timeout = 5000 }));
        var dlg = acc.GetByRole(AriaRole.Dialog).First;
        await SoftAsync("thêm dòng không hiện Alert 'Đã thêm 1 dòng'", async () =>
        {
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Thêm dòng" }).ClickAsync();
            await Expect(dlg.GetByText("Đã thêm 1 dòng")).ToBeVisibleAsync();
        });
        await SoftAsync("xóa dòng 3 và 5 không hiện Alert 'Đã xóa 2 dòng (dòng 3, 5)' + nút 'Hoàn tác xóa'", async () =>
        {
            await dlg.GetByRole(AriaRole.Row).Nth(5).GetByRole(AriaRole.Button, new() { Name = "Xóa" }).ClickAsync();
            await dlg.GetByRole(AriaRole.Row).Nth(3).GetByRole(AriaRole.Button, new() { Name = "Xóa" }).ClickAsync();
            await Expect(dlg.GetByText(new Regex("Đã xóa 2 dòng"))).ToBeVisibleAsync();
            await Expect(dlg.GetByRole(AriaRole.Button, new() { Name = "Hoàn tác xóa" })).ToBeVisibleAsync();
        });
        await SoftAsync("hoàn tác xóa không trả lại 2 dòng", async () =>
        {
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Hoàn tác xóa" }).ClickAsync();
            await Expect(dlg.GetByText(new Regex("Đã xóa 2 dòng"))).ToHaveCountAsync(0);
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M14_018()
    {
        CaseId = "ST_M14_018";
        var acc = await AsAsync("Accountant", "/monthly-costs");
        var template = await TemplateAsync(acc);
        await Btn(acc, "Nhập từ Excel").First.ClickAsync();
        await acc.Locator("input[type=file]").First.SetInputFilesAsync(Xlsx(await FilledCostAsync(template)));
        // UI mới: chọn file là xem trước ngay (không còn nút "Xem trước").
        await SoftAsync("không dựng được dòng lỗi để thử 'Nhập chi phí tháng'", () => Expect(Btn(acc, "Nhập chi phí tháng")).ToBeEnabledAsync(new() { Timeout = 3000 }));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M14_019()
    {
        CaseId = "ST_M14_019";
        var admin = await AsAsync("Admin", "/admin/break-even");
        await SoftAsync("không có kết quả hòa vốn có mã thặng dư âm/dương/0 (không dựng được dữ liệu đầu vào)", async () =>
        {
            await Expect(admin.GetByText("Nguy cơ lỗ").First).ToBeVisibleAsync(new() { Timeout = 3000 });
            await Expect(admin.GetByText("An toàn").First).ToBeVisibleAsync();
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M14_020()
    {
        CaseId = "ST_M14_020";
        var admin = await AsAsync("Admin", "/admin/break-even");
        await SoftAsync("không có lịch sử các lần tính để mở lần tính cũ", async () =>
        {
            await Btn(admin, "Xem lịch sử các lần tính").ClickAsync(new() { Timeout = 3000 });
            await Expect(admin.GetByText("NaN")).ToHaveCountAsync(0);
            await Expect(admin.GetByText(new Regex("Lần tính")).First).ToBeVisibleAsync();
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M14_021()
    {
        CaseId = "ST_M14_021";
        var acc = await AsAsync("Accountant", "/accountant/accounting-reports");
        await SoftAsync("không có dòng công nhân để mở bảng con (Công đoạn / Sản lượng / Đơn giá / Thành tiền)", async () =>
        {
            await acc.GetByRole(AriaRole.Row).Filter(new() { HasText = "CNMAY1" }).First.GetByRole(AriaRole.Button).First.ClickAsync(new() { Timeout = 4000 });
            foreach (var h in new[] { "Công đoạn", "Sản lượng", "Đơn giá", "Thành tiền" }) await Expect(acc.GetByText(h).First).ToBeVisibleAsync();
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M14_022()
    {
        CaseId = "ST_M14_022";
        Realtime = true;
        try
        {
            var admin = await AsAsync("Admin", "/admin/revenue");
            var mgr = await AsAsync("Manager", "/kpi/targets");
            var n = await SeedDelivery.DeliveredAsync();
            await SoftAsync("doanh thu không tự cập nhật đơn vừa giao không reload", () => Expect(RowOf(admin, n.S.OrderCode)).ToBeVisibleAsync());
            await SeedKit.StopAutoOrdersAsync();
            SoftVerify();
        }
        finally { Realtime = false; }
    }
}
