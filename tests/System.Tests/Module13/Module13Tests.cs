using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright;
using static System.Tests.UiKit;

namespace System.Tests.Module13;

[TestCaseOrderer("System.Tests.AlphabeticalOrderer", "System.Tests")]
[Collection("SequentialState")]
public class Module13Tests : StBase
{
    private const string Payrolls = "/payrolls";
    private const string Approval = "/payrolls/approval";
    private const string Debts = "/accounting/order-payments";

    private static FilePayload Xlsx(byte[] bytes) => new() { Name = "st_auto_luong.xlsx", MimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", Buffer = bytes };
    private static ILocator PayrollRow(IPage page, string status) =>
        page.GetByRole(AriaRole.Row).Filter(new() { Has = page.GetByRole(AriaRole.Cell, new() { Name = SeedKit.PayrollMonthUi, Exact = true }) }).Filter(new() { HasText = status });

    private static ILocator PayslipItem(IPage page) => page.GetByRole(AriaRole.Listitem).Filter(new() { HasText = "Tháng " + SeedKit.PayrollMonthUi });

    private async Task OpenPayrollAsync(IPage admin, string status)
    {
        await PayrollRow(admin, status).GetByRole(AriaRole.Button).First.ClickAsync();
        await Expect(admin.GetByRole(AriaRole.Dialog).First).ToBeVisibleAsync();
    }

    // Hộp xác nhận là confirm modal hoặc popconfirm: bấm nút đồng ý nếu có hiện
    private static async Task ConfirmIfAskedAsync(IPage page)
    {
        var ok = page.Locator(".ant-modal-confirm-btns, .ant-popconfirm-buttons").GetByRole(AriaRole.Button).Last;
        try { await ok.ClickAsync(new() { Timeout = 3000 }); }
        catch (TimeoutException) { }
    }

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

    private async Task<byte[]?> ExportAsync(IPage acc, string mm)
    {
        await PickMonthAsync(acc, mm);
        var dl = await acc.RunAndWaitForDownloadAsync(() => Btn(acc, "Xuất dữ liệu tính lương").ClickAsync());
        var path = await dl.PathAsync();
        return path is null ? null : await File.ReadAllBytesAsync(path);
    }

    [Fact]
    public async Task ST_M13_001()
    {
        CaseId = "ST_M13_001";
        var acc = await AsAsync("Accountant", Payrolls);
        await PickMonthAsync(acc, "10/2026");
        var dl = await acc.RunAndWaitForDownloadAsync(() => Btn(acc, "Xuất dữ liệu tính lương").ClickAsync());
        await SoftAsync("tên file không phải BangLuong_2026-10.xlsx", () => Task.Run(() => dl.SuggestedFilename.Should().Be("BangLuong_2026-10.xlsx")));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M13_002()
    {
        CaseId = "ST_M13_002";
        var acc = await AsAsync("Accountant", Payrolls);
        await PickMonthAsync(acc, "01/2020");
        await SoftAsync("thiếu 'Tháng này chưa có bảng lương'", () => Expect(acc.GetByText(new Regex("Tháng này chưa có bảng lương"))).ToBeVisibleAsync());
        await SoftAsync("có lỗi API", () => Expect(Errors(acc)).ToHaveCountAsync(0));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M13_003()
    {
        CaseId = "ST_M13_003";
        await SeedKit.PayrollUnlockAsync();
        var acc = await AsAsync("Accountant", Payrolls);
        await PickMonthAsync(acc, SeedKit.PayrollMonthUi); // 11/2026: đang Nháp, nút "Nhập từ Excel" bật
        await Btn(acc, "Nhập từ Excel").First.ClickAsync();
        await acc.Locator("input[type=file]").First.SetInputFilesAsync(Xlsx(SeedKit.PayrollWorkbook()));
        // UI mới: chọn file là xem trước ngay (không còn nút "Xem trước").
        var dlg = acc.GetByRole(AriaRole.Dialog).First;
        await SoftAsync("xem trước không có Hợp lệ/Lỗi/Trùng", async () =>
        {
            foreach (var t in new[] { "Hợp lệ", "Lỗi", "Trùng" }) await Expect(dlg.GetByText(t).First).ToBeVisibleAsync();
        });
        await SoftAsync("bảng xem trước thiếu cột Sheet/Dòng/SLĐ/Họ tên/Số công/Thực lĩnh", async () =>
        {
            foreach (var t in new[] { "Sheet", "Dòng", "SLĐ", "Họ tên", "Số công", "Thực lĩnh" })
                await Expect(dlg.GetByRole(AriaRole.Columnheader, new() { NameRegex = new Regex(t) }).First).ToBeVisibleAsync();
        });
        await SoftAsync("không nhập được bảng lương", async () =>
        {
            await Btn(dlg, "Nhập bảng lương").ClickAsync();
            await ConfirmDlg(acc);
            await Expect(dlg).ToBeHiddenAsync();
        });
        await acc.ReloadAsync();
        await PickMonthAsync(acc, SeedKit.PayrollMonthUi);
        await SoftAsync("sau F5 không phải trạng thái Nháp", () => Expect(acc.GetByText("Nháp").First).ToBeVisibleAsync());
        await SoftAsync("không có nút 'Tải file gốc'", () => Expect(Btn(acc, "Tải file gốc")).ToBeVisibleAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M13_004()
    {
        CaseId = "ST_M13_004";
        var acc = await AsAsync("Accountant", Payrolls);
        await Btn(acc, "Nhập từ Excel").First.ClickAsync();
        var input = acc.Locator("input[type=file]").First;
        await SoftAsync("accept không chặn .csv", async () => (await input.GetAttributeAsync("accept") ?? "").Should().NotContain("csv"));
        await input.SetInputFilesAsync(new FilePayload { Name = "st_auto.csv", MimeType = "text/csv", Buffer = System.Text.Encoding.UTF8.GetBytes("a,b") });
        await SoftAsync("file .csv không bị chặn", () => Expect(Errors(acc).First).ToBeVisibleAsync());
        SoftVerify();
    }

    private async Task<ILocator> PayrollRowAsync(IPage admin, string status)
    {
        await GoAsync(admin, Approval);
        return RowOf(admin, status);
    }

    [Fact]
    public async Task ST_M13_005()
    {
        CaseId = "ST_M13_005";
        await SeedKit.PayrollAsync(submit: false);
        var acc = await AsAsync("Accountant", Payrolls);
        await PickMonthAsync(acc, SeedKit.PayrollMonthUi);
        await SoftAsync("Gửi duyệt không chuyển sang 'Chờ duyệt'", async () =>
        {
            await Btn(acc, "Gửi duyệt").ClickAsync();
            await ConfirmIfAskedAsync(acc);
            await Expect(acc.GetByText("Chờ duyệt").First).ToBeVisibleAsync();
        });
        var admin = await AsAsync("Admin", Approval);
        await SoftAsync("Duyệt không chuyển sang 'Đã duyệt' / modal không đóng", async () =>
        {
            await OpenPayrollAsync(admin, "Chờ duyệt");
            await Btn(admin, "Duyệt").ClickAsync();
            await ConfirmIfAskedAsync(admin);
            await Expect(Btn(admin, "Duyệt")).ToBeHiddenAsync();
            await Expect(PayrollRow(admin, "Đã duyệt")).ToBeVisibleAsync();
        });
        var w = await AsAsync("Worker", "/my/payslips");
        await SoftAsync("Worker không thấy phiếu lương tháng đã duyệt", () => Expect(PayslipItem(w)).ToBeVisibleAsync());
        await SoftAsync("Thực nhận không khớp file (5.000.000)", () => Expect(PayslipItem(w)).ToContainTextAsync("5.000.000"));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M13_006()
    {
        CaseId = "ST_M13_006";
        await SeedKit.PayrollAsync(submit: true);
        var admin = await AsAsync("Admin", Approval);
        await OpenPayrollAsync(admin, "Chờ duyệt");
        await Btn(admin, "Từ chối").ClickAsync();
        var dlg = admin.GetByRole(AriaRole.Dialog).Filter(new() { Has = admin.GetByRole(AriaRole.Textbox) });
        await Expect(dlg).ToBeVisibleAsync();
        var reason = dlg.GetByRole(AriaRole.Textbox);
        await SoftAsync("bỏ trống lý do không bị chặn", async () =>
        {
            await Button(dlg, "Xác nhận").ClickAsync(new() { Force = true });
            await Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
        });
        await SoftAsync("lý do 5000 ký tự không bị chặn", async () =>
        {
            await reason.FillAsync(new string('L', 5000));
            (await reason.InputValueAsync()).Length.Should().BeLessThan(5000);
        });
        var text = "ST_AUTO_ tu choi " + UiKit.Next();
        await SoftAsync("không từ chối được với lý do hợp lệ", async () =>
        {
            await reason.FillAsync(text);
            await Button(dlg, "Xác nhận").ClickAsync();
            await Expect(PayrollRow(admin, "Từ chối")).ToBeVisibleAsync();
        });
        var acc = await AsAsync("Accountant", Payrolls);
        await PickMonthAsync(acc, SeedKit.PayrollMonthUi);
        await SoftAsync("Accountant không thấy 'Từ chối' + lý do", () => Expect(acc.GetByText(text).First).ToBeVisibleAsync());
        await SoftAsync("Accountant không nhập lại được", () => Expect(Btn(acc, "Nhập từ Excel")).ToBeEnabledAsync());
        var w = await AsAsync("Worker", "/my/payslips");
        await SoftAsync("Worker thấy phiếu tháng bị từ chối", () => Expect(PayslipItem(w)).ToHaveCountAsync(0));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M13_007()
    {
        CaseId = "ST_M13_007";
        var admin = await AsAsync("Admin", Approval);
        await SoftAsync("không có bảng lương 'Đã duyệt' để mở lại về Nháp", async () =>
        {
            await RowOf(admin, "Đã duyệt").GetByRole(AriaRole.Button).First.ClickAsync(new() { Timeout = 3000 });
            await Expect(Btn(admin, "Mở lại về Nháp")).ToBeVisibleAsync();
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M13_008()
    {
        CaseId = "ST_M13_008";
        var acc = await AsAsync("Accountant", Payrolls);
        await PickMonthAsync(acc, "10/2026"); // tháng 10 đã duyệt (khóa) có sẵn trên server
        await SoftAsync("không có tháng đã duyệt (khóa) để nhập lại", () => Expect(acc.GetByText("Đã duyệt").First).ToBeVisibleAsync());
        await SoftAsync("tháng đã khóa vẫn cho nhập lại", () => Expect(Btn(acc, "Nhập từ Excel")).ToBeDisabledAsync());
        await SoftAsync("không có giải thích vì sao không nhập được", () => Expect(acc.GetByText(new Regex("không nhập lại được"))).ToBeVisibleAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M13_009()
    {
        CaseId = "ST_M13_009";
        await SeedKit.PayrollAsync(submit: true);
        var admin = await AsAsync("Admin");
        await admin.RouteAsync(new Regex(@"/admin/payrolls/\d+/approve"), r => r.FulfillAsync(new() { Status = 500, Body = "{}" }));
        await GoAsync(admin, Approval);
        await OpenPayrollAsync(admin, "Chờ duyệt");
        await Btn(admin, "Duyệt").ClickAsync();
        await ConfirmIfAskedAsync(admin);
        await SoftAsync("không hiện thông báo lỗi", () => Expect(Errors(admin).First).ToBeVisibleAsync());
        await SoftAsync("modal bị đóng khi duyệt lỗi", () => Expect(Btn(admin, "Duyệt")).ToBeVisibleAsync());
        await admin.ReloadAsync();
        await SoftAsync("trạng thái không giữ 'Chờ duyệt'", () => Expect(PayrollRow(admin, "Chờ duyệt")).ToBeVisibleAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M13_010()
    {
        CaseId = "ST_M13_010";
        var s = await SeedSewing.NewWithOutputAsync(10);
        try
        {
            var w = await AsAsync("Worker", "/my/estimated-pay");
            foreach (var card in new[] { "Tạm tính", "Sản lượng", "Thành tiền", "Chủ nhật", "Phế phẩm" })
                await SoftAsync($"thiếu thẻ '{card}'", () => Expect(w.GetByText(card).First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M13_011()
    {
        CaseId = "ST_M13_011";
        var w = await AsAsync("Worker", "/my/payslips");
        await SoftAsync("tháng Nháp (2026-11) lộ phiếu: API không trả 404/403", async () => (await ApiStatusAsync(w, "GET", "/common/my-payslips/2026-11")).Should().BeOneOf(400, 403, 404));
        SoftVerify();
    }

    private async Task<(SeedDispatch.Note N, IPage Acc)> OpenDebtAsync()
    {
        var n = await SeedDelivery.DeliveredAsync();
        var acc = await AsAsync("Accountant", Debts);
        var search = acc.GetByPlaceholder("Tìm theo mã đơn hoặc khách hàng");
        await search.FillAsync(n.S.OrderCode);
        await search.PressAsync("Enter");
        await RowOf(acc, n.S.OrderCode).GetByRole(AriaRole.Button).First.ClickAsync();
        return (n, acc);
    }

    [Fact]
    public async Task ST_M13_012()
    {
        CaseId = "ST_M13_012";
        var (n, acc) = await OpenDebtAsync();
        try
        {
            await SoftAsync("thiếu 'Chốt giá trị đơn hàng trước khi ghi nhận thanh toán.'", () => Expect(acc.GetByText("Chốt giá trị đơn hàng trước khi ghi nhận thanh toán.")).ToBeVisibleAsync());
            await SoftAsync("vẫn bấm được 'Thêm lần thanh toán' trước khi chốt", () => Expect(Btn(acc, "Thêm lần thanh toán")).ToBeDisabledAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    // Ghi giá trị chốt / thanh toán đều hiện hộp xác nhận trước khi lưu
    private static Task ConfirmAmountAsync(IPage acc) =>
        acc.Locator(".ant-modal-confirm-btns:visible").GetByRole(AriaRole.Button).Last.ClickAsync(new() { Timeout = 5000 });

    private static async Task FinalizeAsync(IPage acc, string amount, string reason = "ST_AUTO_ chot gia tri")
    {
        await acc.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("(Nhập|Sửa) giá trị thực tế") }).ClickAsync();
        var dlg = acc.GetByRole(AriaRole.Dialog).Last;
        await TypeAsync(dlg.GetByLabel(new Regex("^Giá trị")), amount);
        if (await dlg.GetByLabel("Lý do").CountAsync() > 0) await dlg.GetByLabel("Lý do").FillAsync(reason);
        await Button(dlg, "Lưu").ClickAsync();
        // Hộp xác nhận giá trị chốt hiện trước khi lưu
        await acc.Locator(".ant-modal-confirm-btns:visible").GetByRole(AriaRole.Button).Last.ClickAsync(new() { Timeout = 5000 });
    }

    [Fact]
    public async Task ST_M13_013()
    {
        CaseId = "ST_M13_013";
        var (n, acc) = await OpenDebtAsync();
        try
        {
            await FinalizeAsync(acc, "50000000");
            await SoftAsync("thiếu toast 'Đã lưu giá trị chốt.'", () => AssertToastAsync(acc, "Đã lưu giá trị chốt."));
            await acc.ReloadAsync();
            await SoftAsync("giá trị 50.000.000 không giữ sau F5", () => Expect(RowOf(acc, n.S.OrderCode)).ToContainTextAsync("50.000.000"));
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M13_014()
    {
        CaseId = "ST_M13_014";
        var (n, acc) = await OpenDebtAsync();
        try
        {
            await FinalizeAsync(acc, "50000000");
            await AssertToastAsync(acc, "Đã lưu giá trị chốt.");
            await Btn(acc, "Thêm lần thanh toán").ClickAsync();
            var dlg = Modal(acc, "Thêm lần thanh toán");
            var amount = dlg.GetByLabel("Số tiền");
            await TypeAsync(amount, "0");
            await SoftAsync("0 không báo 'Nhập số tiền khác 0.'", () => Expect(dlg.GetByText("Nhập số tiền khác 0.")).ToBeVisibleAsync());
            await TypeAsync(amount, "50000001");
            await SoftAsync("50.000.001 không bị chặn / Lưu không disabled", async () =>
            {
                await Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
                await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
            });
            var note = dlg.GetByLabel(new Regex("^Ghi chú"));
            await note.FillAsync(new string('N', 501));
            await SoftAsync("ghi chú 501 không bị chặn", async () => (await note.InputValueAsync()).Length.Should().BeLessOrEqualTo(500));
            await TypeAsync(amount, "20000000");
            await note.FillAsync("");
            await dlg.Locator("input[type=file]").First.SetInputFilesAsync(Png);   // bản mới bắt buộc ảnh chứng từ (DEV-ALL-237)
            await Button(dlg, "Lưu").ClickAsync();
            await ConfirmModalIfAskedAsync(acc);
            await SoftAsync("thiếu toast 'Đã ghi nhận lần thanh toán.'", () => AssertToastAsync(acc, "Đã ghi nhận lần thanh toán."));
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M13_015()
    {
        CaseId = "ST_M13_015";
        var (n, acc) = await OpenDebtAsync();
        try
        {
            await FinalizeAsync(acc, "50000000");
            await AssertToastAsync(acc, "Đã lưu giá trị chốt.");
            await Btn(acc, "Thêm lần thanh toán").ClickAsync();
            var pay = Modal(acc, "Thêm lần thanh toán");
            await TypeAsync(pay.GetByLabel("Số tiền"), "20000000");
            await pay.Locator("input[type=file]").First.SetInputFilesAsync(Png);   // bản mới bắt buộc ảnh chứng từ (DEV-ALL-237)
            await Button(pay, "Lưu").ClickAsync();
            await ConfirmAmountAsync(acc);
            await ConfirmModalIfAskedAsync(acc);
            await AssertToastAsync(acc, "Đã ghi nhận lần thanh toán.");
            await acc.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("(Nhập|Sửa) giá trị thực tế") }).ClickAsync();
            var dlg = acc.GetByRole(AriaRole.Dialog).Last;
            var value = dlg.GetByLabel(new Regex("^Giá trị"));
            await TypeAsync(value, "19999999");
            await SoftAsync("19.999.999 không báo 'Tổng đã thanh toán phải nằm giữa 0 và giá trị chốt của đơn hàng.' / Lưu không disabled", async () =>
            {
                await Expect(dlg.GetByText("Tổng đã thanh toán phải nằm giữa 0 và giá trị chốt của đơn hàng.")).ToBeVisibleAsync();
                await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
            });
            await TypeAsync(value, "20000000");
            await SoftAsync("20.000.000 vẫn bị lỗi", () => Expect(dlg.GetByText("Tổng đã thanh toán phải nằm giữa 0 và giá trị chốt của đơn hàng.")).ToHaveCountAsync(0));
            await SoftAsync("bỏ trống Lý do không báo 'Vui lòng nhập lý do sửa.'", async () =>
            {
                await dlg.GetByLabel("Lý do").FillAsync("   ");
                await Expect(dlg.GetByText("Vui lòng nhập lý do sửa.")).ToBeVisibleAsync();
            });
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M13_016()
    {
        CaseId = "ST_M13_016";
        var (n, acc) = await OpenDebtAsync();
        try
        {
            await FinalizeAsync(acc, "50000000");
            await AssertToastAsync(acc, "Đã lưu giá trị chốt.");
            await Btn(acc, "Thêm lần thanh toán").ClickAsync();
            var pay = Modal(acc, "Thêm lần thanh toán");
            await TypeAsync(pay.GetByLabel("Số tiền"), "20000000");
            await pay.Locator("input[type=file]").First.SetInputFilesAsync(Png);   // bản mới bắt buộc ảnh chứng từ (DEV-ALL-237)
            await Button(pay, "Lưu").ClickAsync();
            await ConfirmAmountAsync(acc);
            await ConfirmModalIfAskedAsync(acc);
            await AssertToastAsync(acc, "Đã ghi nhận lần thanh toán.");
            await Btn(acc, "Sửa lần thanh toán").First.ClickAsync();
            var edit = Modal(acc, "Sửa lần thanh toán");
            await TypeAsync(edit.GetByLabel("Số tiền"), "25000000");
            await SoftAsync("thiếu lý do sửa: không bị chặn", async () =>
            {
                await Button(edit, "Lưu").ClickAsync(new() { Force = true });
                await Expect(edit.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
            });
            await edit.GetByLabel(new Regex("Lý do")).FillAsync("ST_AUTO_ sua so tien");
            await Button(edit, "Lưu").ClickAsync();
            await ConfirmModalIfAskedAsync(acc);
            await SoftAsync("thiếu toast 'Đã sửa lần thanh toán.'", () => AssertToastAsync(acc, "Đã sửa lần thanh toán."));
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M13_017()
    {
        CaseId = "ST_M13_017";
        var (n, a) = await OpenDebtAsync();
        try
        {
            await FinalizeAsync(a, "50000000");
            await AssertToastAsync(a, "Đã lưu giá trị chốt.");
            var b = await AsAsync("Accountant", Debts);
            await b.GetByPlaceholder("Tìm theo mã đơn hoặc khách hàng").FillAsync(n.S.OrderCode);
            await b.GetByPlaceholder("Tìm theo mã đơn hoặc khách hàng").PressAsync("Enter");
            await RowOf(b, n.S.OrderCode).GetByRole(AriaRole.Button).First.ClickAsync();
            foreach (var p in new[] { a, b })
            {
                await Btn(p, "Thêm lần thanh toán").ClickAsync();
                await TypeAsync(Modal(p, "Thêm lần thanh toán").GetByLabel("Số tiền"), "30000000");
            }
            await Button(Modal(a, "Thêm lần thanh toán"), "Lưu").ClickAsync();
            await ConfirmModalIfAskedAsync(a);
            await SoftAsync("tab 1 ghi nhận lần thanh toán phải có toast (M13_017)", () => AssertToastAsync(a, "Đã ghi nhận lần thanh toán."));
            await Button(Modal(b, "Thêm lần thanh toán"), "Lưu").ClickAsync(new() { Force = true });
            await SoftAsync("tab 2 không nhận lỗi BE rõ ràng", () => Expect(Errors(b).First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Theory]
    [InlineData("ST_M13_018", "Worker", "/payrolls")]
    [InlineData("ST_M13_018", "Accountant", "/payrolls/approval")]
    [InlineData("ST_M13_018", "Admin", "/accounting/order-payments")]
    [InlineData("ST_M13_018", "Manager", "/my/estimated-pay")]
    public async Task ST_M13_018(string caseId, string role, string url)
    {
        CaseId = caseId;
        var p = await AsAsync(role);
        await p.GotoAsync(url);
        await p.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/");
        if (role == "Accountant")
            (await ApiStatusAsync(p, "POST", "/admin/payrolls/1/approve")).Should().Be(403);
    }

    [Fact]
    public async Task ST_M13_019()
    {
        CaseId = "ST_M13_019";
        await SeedKit.PayrollAsync(submit: true);
        var acc = await AsAsync("Accountant", Payrolls);
        await PickMonthAsync(acc, SeedKit.PayrollMonthUi);
        await SoftAsync("không có nút 'Hủy gửi duyệt' khi 'Chờ duyệt'", () => Expect(Btn(acc, "Hủy gửi duyệt")).ToBeVisibleAsync());
        await Btn(acc, "Hủy gửi duyệt").ClickAsync();
        await ConfirmIfAskedAsync(acc);
        await SoftAsync("thiếu toast 'Đã hủy gửi duyệt, bảng lương về trạng thái Nháp.'", () => AssertToastAsync(acc, "Đã hủy gửi duyệt, bảng lương về trạng thái Nháp."));
        await GoAsync(acc, Payrolls);
        await PickMonthAsync(acc, SeedKit.PayrollMonthUi);
        await SoftAsync("sau F5 không giữ trạng thái Nháp", () => Expect(acc.GetByText("Nháp").First).ToBeVisibleAsync());
        await SoftAsync("ở Nháp vẫn còn 'Hủy gửi duyệt'", () => Expect(Btn(acc, "Hủy gửi duyệt")).ToHaveCountAsync(0));
        await SoftAsync("ở Nháp không có 'Gửi duyệt'", () => Expect(Btn(acc, "Gửi duyệt")).ToBeVisibleAsync());
        var admin = await AsAsync("Admin", Approval);
        await SoftAsync("Admin vẫn thấy bảng trong hàng chờ", () => Expect(PayrollRow(admin, "Chờ duyệt")).ToHaveCountAsync(0));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M13_020()
    {
        CaseId = "ST_M13_020";
        Realtime = true;
        try
        {
            var id = await SeedKit.PayrollAsync(submit: true);
            var admin = await AsAsync("Admin", Approval);
            await OpenPayrollAsync(admin, "Chờ duyệt");
            await Expect(Btn(admin, "Duyệt")).ToBeVisibleAsync();
            await SeedKit.CallAsync("Accountant", HttpMethod.Post, $"/accountant/payrolls/{id}/withdraw", new { });
            var approve = Btn(admin, "Duyệt");
            try
            {
                await approve.ClickAsync(new() { Timeout = 3000 });
                await ConfirmIfAskedAsync(admin);
                await SoftAsync("bấm Duyệt sau khi đã hủy gửi: không báo lỗi rõ ràng", () => Expect(Errors(admin).First).ToBeVisibleAsync());
            }
            catch (TimeoutException) { /* màn đã tự cập nhật, không còn nút Duyệt */ }
            await SoftAsync("danh sách Admin vẫn còn dòng 'Chờ duyệt' (không tự cập nhật)", () => Expect(PayrollRow(admin, "Chờ duyệt")).ToHaveCountAsync(0));
            var acc = await AsAsync("Accountant", Payrolls);
            await PickMonthAsync(acc, SeedKit.PayrollMonthUi);
            await SoftAsync("bảng lương không ở Nháp", () => Expect(acc.GetByText("Nháp").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { Realtime = false; }
    }

    [Fact]
    public async Task ST_M13_021()
    {
        CaseId = "ST_M13_021";
        var id = await SeedKit.PayrollAsync(submit: true);
        var acc = await AsAsync("Accountant", Payrolls);
        await PickMonthAsync(acc, SeedKit.PayrollMonthUi);
        await Expect(Btn(acc, "Hủy gửi duyệt")).ToBeVisibleAsync();
        await SeedKit.CallAsync("Admin", HttpMethod.Post, $"/admin/payrolls/{id}/approve", new { });
        await Btn(acc, "Hủy gửi duyệt").ClickAsync();
        await ConfirmIfAskedAsync(acc);
        await SoftAsync("không báo lỗi rõ ràng", () => Expect(Errors(acc).First).ToBeVisibleAsync());
        await acc.ReloadAsync();
        await PickMonthAsync(acc, SeedKit.PayrollMonthUi);
        await SoftAsync("trạng thái không giữ 'Đã duyệt'", () => Expect(acc.GetByText("Đã duyệt").First).ToBeVisibleAsync());
        await SoftAsync("tháng không còn khóa", () => Expect(Btn(acc, "Nhập từ Excel")).ToBeDisabledAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M13_022()
    {
        CaseId = "ST_M13_022";
        var ctx = await Browser.NewContextAsync(new() { BaseURL = BaseUrl, ViewportSize = new() { Width = 390, Height = 844 }, Locale = "vi-VN" });
        var p = await ctx.NewPageAsync();
        var (u, pw) = GetAccount("Worker");
        await p.GotoAsync("/login");
        await FillLoginAsync(p, u, pw);
        await p.WaitForURLAsync(x => !x.Contains("/login"));
        foreach (var url in new[] { "/my/payslips", "/my/estimated-pay" })
        {
            await GoAsync(p, url);
            await SoftAsync($"{url} cuộn ngang trên điện thoại", async () => (await p.EvaluateAsync<bool>("document.documentElement.scrollWidth > window.innerWidth + 1")).Should().BeFalse());
        }
        await GoAsync(p, "/my/payslips");
        await SoftAsync("không có phiếu lương đã duyệt để kiểm 'Thực nhận'", async () =>
        {
            await p.GetByText(new Regex(@"^Tháng \d\d/\d{4}$")).First.ClickAsync();
            await Expect(p.GetByText("Thực nhận").First).ToBeVisibleAsync();
        });
        await ctx.CloseAsync();
        SoftVerify();
    }
}
