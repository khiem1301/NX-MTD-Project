using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright;
using static System.Tests.UiKit;

namespace System.Tests.Module11;

[TestCaseOrderer("System.Tests.AlphabeticalOrderer", "System.Tests")]
public class Module11Tests : StBase
{
    private const string Log = "/accounting/vehicle-log";
    private const string Status = "/admin/vehicles";

    private static string NewPlate() => $"{Random.Shared.Next(11, 99)}C-{Random.Shared.Next(100, 999)}.{Random.Shared.Next(10, 99)}";

    private async Task<IPage> VehiclesTabAsync()
    {
        var acc = await AsAsync("Accountant", Log);
        await acc.GetByRole(AriaRole.Tab, new() { Name = "Danh mục xe" }).ClickAsync();
        return acc;
    }

    private async Task<ILocator> OpenAddVehicleAsync(IPage acc)
    {
        await Btn(acc, "Thêm xe").ClickAsync();
        return Modal(acc, "Thêm xe");
    }

    private static async Task FillVehicleAsync(ILocator dlg, string plate, string type, string norm)
    {
        await dlg.GetByLabel("Biển số").FillAsync(plate);
        await dlg.GetByLabel("Loại xe").FillAsync(type);
        await TypeAsync(dlg.GetByLabel("Định mức (lít / 100 km)"), norm);
    }

    private async Task<ILocator> OpenTripFormAsync(IPage acc, string? plate)
    {
        await acc.GetByRole(AriaRole.Tab, new() { Name = "Chuyến xe" }).ClickAsync();
        await Btn(acc, "Ghi chuyến mới").ClickAsync();
        var dlg = Modal(acc, "Ghi chuyến mới");
        if (plate is not null) await PickAsync(acc, FormCombo(dlg, "Xe"), plate);
        return dlg;
    }

    [Fact]
    public async Task ST_M11_001()
    {
        CaseId = "ST_M11_001";
        var plate = NewPlate();
        var acc = await VehiclesTabAsync();
        var dlg = await OpenAddVehicleAsync(acc);
        await FillVehicleAsync(dlg, plate, "Tải 1,5T", "12");
        var resp = await acc.RunAndWaitForResponseAsync(() => Button(dlg, "Lưu").ClickAsync(), r => r.Url.Contains("/accountant/vehicles") && r.Request.Method == "POST");
        resp.Status.Should().BeInRange(200, 299, await resp.TextAsync());
        await SoftAsync("thiếu toast 'Đã lưu xe.'", () => AssertToastAsync(acc, "Đã lưu xe."));
        await acc.ReloadAsync();
        await acc.GetByRole(AriaRole.Tab, new() { Name = "Danh mục xe" }).ClickAsync();
        await SoftAsync("xe không có trong bảng sau F5", () => Expect(RowOf(acc, plate)).ToBeVisibleAsync());
        var wk = await AsAsync("WarehouseKeeper");
        await SoftAsync("WK không thấy xe trong danh sách xe rảnh", async () =>
        {
            var token = await wk.EvaluateAsync<string>("localStorage.getItem('nxmtd.accessToken')");
            var r = await wk.Context.APIRequest.GetAsync($"{BaseUrl}/api/v1/warehouse-keeper/vehicles/available", new() { Headers = new Dictionary<string, string> { ["Authorization"] = "Bearer " + token } });
            (await r.TextAsync()).Should().Contain(plate);
        });
        SoftVerify();
    }

    [Theory]
    [InlineData("ST_M11_002", "30F-1234", true)]
    [InlineData("ST_M11_002", "30F-12345", true)]
    [InlineData("ST_M11_002", "51LD-123.45", true)]
    [InlineData("ST_M11_002", "51c-123.45", false)]
    [InlineData("ST_M11_002", "01C-123.45", false)]
    [InlineData("ST_M11_002", "51C-12.345", false)]
    [InlineData("ST_M11_002", "   ", false)]
    public async Task ST_M11_002(string caseId, string plate, bool valid)
    {
        CaseId = caseId;
        var acc = await VehiclesTabAsync();
        var dlg = await OpenAddVehicleAsync(acc);
        await dlg.GetByLabel("Biển số").FillAsync(plate);
        await dlg.GetByLabel("Loại xe").FillAsync("ST_AUTO_ xe");
        await dlg.GetByLabel("Biển số").PressAsync("Tab");
        var err = dlg.GetByText(plate.Trim().Length == 0 ? "Vui lòng nhập thông tin này." : "Biển số không đúng định dạng (ví dụ 51C-123.45 hoặc 30F-1234).");
        if (valid) await Expect(err).ToHaveCountAsync(0);
        else
        {
            await Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
            await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
        }
        var box = dlg.GetByLabel("Biển số");
        await box.FillAsync(new string('1', 21));
        (await box.InputValueAsync()).Length.Should().BeLessOrEqualTo(20, "biển số > 20 ký tự phải bị chặn");
    }

    [Fact]
    public async Task ST_M11_003()
    {
        CaseId = "ST_M11_003";
        var acc = await VehiclesTabAsync();
        var dlg = await OpenAddVehicleAsync(acc);
        await dlg.GetByLabel("Biển số").FillAsync(NewPlate());
        await dlg.GetByLabel("Loại xe").FillAsync("ST_AUTO_ xe");
        var norm = dlg.GetByLabel("Định mức (lít / 100 km)");
        foreach (var ok in new[] { "0,1", "9999" })
        {
            await TypeAsync(norm, ok);
            await SoftAsync($"{ok} hợp lệ nhưng bị báo lỗi", () => Expect(dlg.Locator(".ant-form-item-explain-error")).ToHaveCountAsync(0));
        }
        foreach (var bad in new[] { "0,09", "9999,1" })
        {
            await TypeAsync(norm, bad);
            await SoftAsync($"{bad} không bị báo lỗi / Lưu không disabled", async () =>
            {
                await Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
                await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
            });
        }
        var type = dlg.GetByLabel("Loại xe");
        await type.FillAsync(new string('T', 51));
        await SoftAsync("Loại xe 51 ký tự không bị chặn", async () => (await type.InputValueAsync()).Length.Should().BeLessOrEqualTo(50));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M11_004()
    {
        CaseId = "ST_M11_004";
        var v = await SeedDispatch.NewVehicleAsync();
        try
        {
            var acc = await VehiclesTabAsync();
            var dlg = await OpenAddVehicleAsync(acc);
            await FillVehicleAsync(dlg, v.Plate, "ST_AUTO_ xe", "12");
            await Button(dlg, "Lưu").ClickAsync();
            await SoftAsync("không có lỗi trùng biển số rõ ràng", () => Expect(Errors(acc).First).ToBeVisibleAsync());
            await SoftAsync("modal không giữ dữ liệu", () => Expect(dlg).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedDispatch.DiscontinueVehicleAsync(v.Id); }
    }

    [Fact]
    public async Task ST_M11_005()
    {
        CaseId = "ST_M11_005";
        var v = await SeedDispatch.NewVehicleAsync();
        try
        {
            var acc = await VehiclesTabAsync();
            var row = RowOf(acc, v.Plate);
            await row.GetByRole(AriaRole.Button, new() { Name = "Ngừng dùng" }).ClickAsync();
            await ConfirmDlg(acc);
            await acc.ReloadAsync();
            await acc.GetByRole(AriaRole.Tab, new() { Name = "Danh mục xe" }).ClickAsync();
            await SoftAsync("xe không chuyển 'Ngừng dùng'", () => Expect(RowOf(acc, v.Plate).GetByText("Ngừng dùng").First).ToBeVisibleAsync());
            var dlg = await OpenTripFormAsync(acc, null);
            await FormCombo(dlg, "Xe").ClickAsync();
            await SoftAsync("xe ngừng dùng vẫn có trong Select 'Xe'", () => Expect(Options(acc).Filter(new() { HasText = v.Plate })).ToHaveCountAsync(0));
            await acc.Keyboard.PressAsync("Escape");
            await dlg.GetByRole(AriaRole.Button, new() { Name = "Hủy" }).ClickAsync();
            await acc.GetByRole(AriaRole.Tab, new() { Name = "Danh mục xe" }).ClickAsync();
            await RowOf(acc, v.Plate).GetByRole(AriaRole.Button, new() { Name = "Dùng lại" }).ClickAsync();
            await SoftAsync("sau Dùng lại xe không quay về 'Đang dùng'", () => Expect(RowOf(acc, v.Plate).GetByText("Đang dùng").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedDispatch.DiscontinueVehicleAsync(v.Id); }
    }

    [Fact]
    public async Task ST_M11_006()
    {
        CaseId = "ST_M11_006";
        var v = await SeedVehicle.WithHistoryAsync(9000, 9900);
        try
        {
            var acc = await AsAsync("Accountant", Log);
            var dlg = await OpenTripFormAsync(acc, v.Plate);
            await SoftAsync("ô Km đầu không trống", () => Expect(dlg.GetByLabel("Km đầu")).ToHaveValueAsync(""));
            await SoftAsync("thiếu gợi ý 'Km cuối chuyến trước: 9.900'", () => Expect(dlg.GetByText(new Regex("Km cuối chuyến trước: 9\\.?900"))).ToBeVisibleAsync());
            await dlg.GetByLabel("Tài xế").FillAsync("ST_AUTO_ tai xe");
            await dlg.GetByLabel("Mục đích").FillAsync("ST_AUTO_ giao hang");
            await TypeAsync(dlg.GetByLabel("Km đầu"), "10000");
            await Button(dlg, "Lưu").ClickAsync();
            await SoftAsync("thiếu toast 'Đã ghi chuyến, chờ kết thúc chuyến.'", () => AssertToastAsync(acc, "Đã ghi chuyến, chờ kết thúc chuyến."));
            var admin = await AsAsync("Admin", Status);
            await SoftAsync("Admin không thấy xe 'Đang chạy' kèm tài xế", () => Expect(RowOf(admin, v.Plate).GetByText("Đang chạy").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedDispatch.DiscontinueVehicleAsync(v.Id); }
    }

    [Fact]
    public async Task ST_M11_007()
    {
        CaseId = "ST_M11_007";
        var v = await SeedDispatch.NewVehicleAsync();
        try
        {
            var acc = await AsAsync("Accountant", Log);
            var dlg = await OpenTripFormAsync(acc, v.Plate);
            var km = dlg.GetByLabel("Km đầu");
            foreach (var ok in new[] { "0", "9999999" })
            {
                await TypeAsync(km, ok);
                await SoftAsync($"Km đầu {ok} hợp lệ nhưng bị báo lỗi", () => Expect(dlg.Locator(".ant-form-item-explain-error")).ToHaveCountAsync(0));
            }
            await TypeAsync(km, "10000000");
            await SoftAsync("Km đầu 10.000.000 không bị chặn", async () => (await km.InputValueAsync()).Replace(".", "").Length.Should().BeLessOrEqualTo(7));
            var driver = dlg.GetByLabel("Tài xế");
            await driver.FillAsync(new string('T', 101));
            await SoftAsync("Tài xế 101 không bị chặn", async () => (await driver.InputValueAsync()).Length.Should().BeLessOrEqualTo(100));
            await driver.FillAsync("   ");
            await driver.PressAsync("Tab");
            await SoftAsync("Tài xế trắng không báo required / Lưu không disabled", async () =>
            {
                await Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
                await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
            });
            var purpose = dlg.GetByLabel("Mục đích");
            await purpose.FillAsync(new string('M', 301));
            await SoftAsync("Mục đích 301 không bị chặn", async () => (await purpose.InputValueAsync()).Length.Should().BeLessOrEqualTo(300));
            SoftVerify();
        }
        finally { await SeedDispatch.DiscontinueVehicleAsync(v.Id); }
    }

    private async Task<ILocator> OpenCompleteAsync(IPage acc, string plate)
    {
        await acc.GetByRole(AriaRole.Tab, new() { Name = "Chuyến xe" }).ClickAsync();
        await RowOf(acc, plate).GetByRole(AriaRole.Button, new() { Name = "Kết thúc chuyến" }).ClickAsync();
        return Modal(acc, "Kết thúc chuyến");
    }

    [Fact]
    public async Task ST_M11_008()
    {
        CaseId = "ST_M11_008";
        var v = await SeedDispatch.NewVehicleAsync();
        try
        {
            await SeedVehicle.StartTripAsync(v.Id, 10000);
            var acc = await AsAsync("Accountant", Log);
            var dlg = await OpenCompleteAsync(acc, v.Plate);
            await TypeAsync(dlg.GetByLabel("Km cuối"), "10120");
            await TypeAsync(dlg.GetByLabel("Tiền xăng"), "300000");
            await dlg.Locator("input[type=file]").First.SetInputFilesAsync(Png);
            await Button(dlg, "Lưu").ClickAsync();
            await SoftAsync("thiếu toast 'Đã kết thúc chuyến.'", () => AssertToastAsync(acc, "Đã kết thúc chuyến."));
            await acc.ReloadAsync();
            await SoftAsync("chuyến không 'Đã kết thúc' quãng đường 120", () => Expect(RowOf(acc, v.Plate).GetByText("Đã kết thúc").First).ToBeVisibleAsync());
            var admin = await AsAsync("Admin", Status);
            await SoftAsync("Admin không thấy xe 'Rảnh'", () => Expect(RowOf(admin, v.Plate).GetByText("Rảnh").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedDispatch.DiscontinueVehicleAsync(v.Id); }
    }

    [Fact]
    public async Task ST_M11_009()
    {
        CaseId = "ST_M11_009";
        var v = await SeedDispatch.NewVehicleAsync();
        try
        {
            await SeedVehicle.StartTripAsync(v.Id, 10000);
            var acc = await AsAsync("Accountant", Log);
            var dlg = await OpenCompleteAsync(acc, v.Plate);
            await TypeAsync(dlg.GetByLabel("Km cuối"), "10000");
            await SoftAsync("10000 không báo 'Km cuối phải lớn hơn km đầu (10000).' + Lưu disabled", async () =>
            {
                await Expect(dlg.GetByText("Km cuối phải lớn hơn km đầu (10000).")).ToBeVisibleAsync();
                await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
            });
            await TypeAsync(dlg.GetByLabel("Km cuối"), "10001");
            var fuel = dlg.GetByLabel("Tiền xăng");
            await TypeAsync(fuel, "100001000");
            await SoftAsync("Tiền xăng 100.001.000 không bị chặn", () => Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync());
            await TypeAsync(fuel, "1");
            await Button(dlg, "Lưu").ClickAsync(new() { Force = true });
            await SoftAsync("có Tiền xăng nhưng 0 ảnh: thiếu cảnh báo 'Nhập tiền xăng thì phải có ít nhất một ảnh hóa đơn xăng…'",
                () => Expect(acc.GetByText(new Regex("Nhập tiền xăng thì phải có ít nhất một ảnh"))).ToBeVisibleAsync());
            await SoftAsync("ảnh thứ 6 không bị chặn", async () =>
            {
                for (var i = 0; i < 6; i++) await dlg.Locator("input[type=file]").First.SetInputFilesAsync(Png);
                await Expect(dlg.Locator(".ant-upload-list-item")).ToHaveCountAsync(5);
            });
            SoftVerify();
        }
        finally { await SeedDispatch.DiscontinueVehicleAsync(v.Id); }
    }

    [Fact]
    public async Task ST_M11_010()
    {
        CaseId = "ST_M11_010";
        var s = await SeedDispatch.NewStockAsync(100);
        var v = await SeedDispatch.NewVehicleAsync();
        try
        {
            var n = await SeedDispatch.NewNoteAsync(s, 10);
            await SeedDispatch.AttachIssuePhotoAsync(n.Id);
            var d = await SeedDispatch.DetailAsync(n.Id);
            await SeedKit.CallAsync("WarehouseKeeper", HttpMethod.Post, $"/warehouse-keeper/dispatch-notes/{n.Id}/export",
                new { rowVer = d.GetProperty("rowVer").GetString(), deliveryMethod = "COMPANY_VEHICLE", vehicleId = v.Id, driverName = "ST_AUTO_ tai xe", odometerStart = 100 });
            var acc = await AsAsync("Accountant", Log);
            await acc.GetByRole(AriaRole.Tab, new() { Name = "Chuyến xe" }).ClickAsync();
            await SoftAsync("chuyến tự sinh không 'Đang chạy' kèm mã phiếu xuất", () => Expect(RowOf(acc, n.Code).GetByText("Đang chạy").First).ToBeVisibleAsync());
            await RowOf(acc, n.Code).GetByRole(AriaRole.Button, new() { Name = "Kết thúc chuyến" }).ClickAsync();
            var dlg = Modal(acc, "Kết thúc chuyến");
            await TypeAsync(dlg.GetByLabel("Km cuối"), "200");
            await Button(dlg, "Lưu").ClickAsync();
            await SoftAsync("không kết thúc được chuyến tự sinh", () => AssertToastAsync(acc, "Đã kết thúc chuyến."));
            SoftVerify();
        }
        finally { await SeedDispatch.DiscontinueVehicleAsync(v.Id); await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M11_011()
    {
        CaseId = "ST_M11_011";
        var v = await SeedDispatch.NewVehicleAsync();
        try
        {
            await SeedVehicle.StartTripAsync(v.Id, 10000);
            var acc = await AsAsync("Accountant", Log);
            var dlg = await OpenTripFormAsync(acc, v.Plate);
            await dlg.GetByLabel("Tài xế").FillAsync("ST_AUTO_ tai xe 2");
            await TypeAsync(dlg.GetByLabel("Km đầu"), "10200");
            await Button(dlg, "Lưu").ClickAsync();
            await SoftAsync("không có lỗi BE rõ ràng khi xe đã có chuyến chưa kết thúc", () => Expect(Errors(acc).First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedDispatch.DiscontinueVehicleAsync(v.Id); }
    }

    [Fact]
    public async Task ST_M11_012()
    {
        CaseId = "ST_M11_012";
        var v = await SeedVehicle.WithHistoryAsync(10000, 10120);
        try
        {
            var acc = await AsAsync("Accountant", Log);
            var dlg = await OpenTripFormAsync(acc, v.Plate);
            await dlg.GetByLabel("Tài xế").FillAsync("ST_AUTO_ tai xe");
            await TypeAsync(dlg.GetByLabel("Km đầu"), "10500");
            await Button(dlg, "Lưu").ClickAsync();
            await AssertToastAsync(acc, "Đã ghi chuyến, chờ kết thúc chuyến.");
            var done = await OpenCompleteAsync(acc, v.Plate);
            await TypeAsync(done.GetByLabel("Km cuối"), "10600");
            await TypeAsync(done.GetByLabel("Tiền xăng"), "5000000");
            await done.Locator("input[type=file]").First.SetInputFilesAsync(Png);
            await Button(done, "Lưu").ClickAsync();
            await SoftAsync("không kết thúc được chuyến", () => AssertToastAsync(acc, "Đã kết thúc chuyến."));
            await SoftAsync("cột Cảnh báo không có 'Xăng vượt định mức'", () => Expect(RowOf(acc, v.Plate).GetByText("Xăng vượt định mức").First).ToBeVisibleAsync());
            await acc.GetByText("Chỉ chuyến có cảnh báo").ClickAsync();
            await SoftAsync("bộ lọc cảnh báo không giữ chuyến có cảnh báo", () => Expect(RowOf(acc, v.Plate)).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedDispatch.DiscontinueVehicleAsync(v.Id); }
    }

    [Fact]
    public async Task ST_M11_013()
    {
        CaseId = "ST_M11_013";
        var v = await SeedDispatch.NewVehicleAsync();
        try
        {
            var acc = await AsAsync("Accountant", Log);
            var dlg = await OpenTripFormAsync(acc, v.Plate);
            await dlg.GetByLabel("Tài xế").FillAsync("ST_AUTO_ tai xe");
            await TypeAsync(dlg.GetByLabel("Km đầu"), "100");
            await UiKit.DateAsync(dlg.GetByLabel("Ngày"), DateTime.Now.AddDays(1).ToString("dd/MM/yyyy"));
            await SoftAsync("ngày mai: không có chấp nhận hoặc lỗi rõ ràng", async () =>
            {
                await Button(dlg, "Lưu").ClickAsync(new() { Force = true });
                await Expect(Errors(acc).Or(Toast(acc, "Đã ghi chuyến")).Or(dlg.Locator(".ant-form-item-explain-error")).First).ToBeVisibleAsync();
            });
            await UiKit.DateAsync(dlg.GetByLabel("Ngày"), DateTime.Now.AddYears(-2).ToString("dd/MM/yyyy"));
            await SoftAsync("2 năm trước: trang treo", () => Expect(acc.GetByRole(AriaRole.Main)).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedDispatch.DiscontinueVehicleAsync(v.Id); }
    }

    [Fact]
    public async Task ST_M11_014()
    {
        CaseId = "ST_M11_014";
        var v = await SeedDispatch.NewVehicleAsync();
        try
        {
            await SeedVehicle.StartTripAsync(v.Id, 10000);
            var a = await AsAsync("Accountant", Log);
            var b = await AsAsync("Accountant", Log);
            var d1 = await OpenCompleteAsync(a, v.Plate);
            var d2 = await OpenCompleteAsync(b, v.Plate);
            await TypeAsync(d1.GetByLabel("Km cuối"), "10100");
            await TypeAsync(d2.GetByLabel("Km cuối"), "10300");
            await Button(d1, "Lưu").ClickAsync();
            await AssertToastAsync(a, "Đã kết thúc chuyến.");
            await Button(d2, "Lưu").ClickAsync();
            await SoftAsync("tab 2 không nhận lỗi trạng thái rõ ràng", () => Expect(Errors(b).First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedDispatch.DiscontinueVehicleAsync(v.Id); }
    }

    [Theory]
    [InlineData("ST_M11_015", "Admin", "/accounting/vehicle-log")]
    [InlineData("ST_M11_015", "Accountant", "/admin/vehicles")]
    [InlineData("ST_M11_015", "WarehouseKeeper", "/accounting/vehicle-log")]
    [InlineData("ST_M11_015", "WarehouseKeeper", "/admin/vehicles")]
    public async Task ST_M11_015(string caseId, string role, string url)
    {
        CaseId = caseId;
        var page = await AsAsync(role);
        await page.GotoAsync(url);
        await page.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/");
        if (role == "Admin")
        {
            var token = await page.EvaluateAsync<string>("localStorage.getItem('nxmtd.accessToken')");
            var r = await page.Context.APIRequest.PostAsync($"{BaseUrl}/api/v1/accountant/vehicles",
                new() { Headers = new Dictionary<string, string> { ["Authorization"] = "Bearer " + token }, DataObject = new { } });
            r.Status.Should().Be(403);
        }
    }

    [Fact]
    public async Task ST_M11_016()
    {
        CaseId = "ST_M11_016";
        var v = await SeedVehicle.WithHistoryAsync(10000, 10120);
        try
        {
            var acc = await AsAsync("Accountant", Log);
            var dlg = await OpenTripFormAsync(acc, v.Plate);
            await dlg.GetByLabel("Tài xế").FillAsync("ST_AUTO_ tai xe");
            await TypeAsync(dlg.GetByLabel("Km đầu"), "10119");
            await SoftAsync("10119 không báo 'Km đầu không được nhỏ hơn km cuối chuyến trước (10120).' + Lưu disabled", async () =>
            {
                await Expect(dlg.GetByText(new Regex("Km đầu không được nhỏ hơn km cuối chuyến trước \\(10\\.?120\\)"))).ToBeVisibleAsync();
                await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
            });
            await TypeAsync(dlg.GetByLabel("Km đầu"), "10120");
            await SoftAsync("10120 hợp lệ nhưng Lưu disabled", () => Expect(Button(dlg, "Lưu")).ToBeEnabledAsync());
            SoftVerify();
        }
        finally { await SeedDispatch.DiscontinueVehicleAsync(v.Id); }
    }

    [Fact]
    public async Task ST_M11_017()
    {
        CaseId = "ST_M11_017";
        var a = await SeedVehicle.WithHistoryAsync(10000, 10120);
        var b = await SeedVehicle.WithHistoryAsync(4000, 5000);
        try
        {
            var acc = await AsAsync("Accountant", Log);
            var dlg = await OpenTripFormAsync(acc, a.Plate);
            await TypeAsync(dlg.GetByLabel("Km đầu"), "10200");
            await PickAsync(acc, FormCombo(dlg, "Xe"), b.Plate);
            await SoftAsync("đổi xe: ô Km đầu không bị xóa", () => Expect(dlg.GetByLabel("Km đầu")).ToHaveValueAsync(""));
            await SoftAsync("gợi ý không đổi thành 5.000", () => Expect(dlg.GetByText(new Regex("Km cuối chuyến trước: 5\\.?000"))).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { await SeedDispatch.DiscontinueVehicleAsync(a.Id); await SeedDispatch.DiscontinueVehicleAsync(b.Id); }
    }

    [Fact]
    public async Task ST_M11_018()
    {
        CaseId = "ST_M11_018";
        Realtime = true;
        var s = await SeedDispatch.NewStockAsync(100);
        var v = await SeedDispatch.NewVehicleAsync();
        try
        {
            var admin = await AsAsync("Admin", Status);
            var acc = await AsAsync("Accountant", Log);
            await acc.GetByRole(AriaRole.Tab, new() { Name = "Chuyến xe" }).ClickAsync();
            var n = await SeedDispatch.NewNoteAsync(s, 10);
            await SeedDispatch.AttachIssuePhotoAsync(n.Id);
            var d = await SeedDispatch.DetailAsync(n.Id);
            await SeedKit.CallAsync("WarehouseKeeper", HttpMethod.Post, $"/warehouse-keeper/dispatch-notes/{n.Id}/export",
                new { rowVer = d.GetProperty("rowVer").GetString(), deliveryMethod = "COMPANY_VEHICLE", vehicleId = v.Id, driverName = "ST_AUTO_ tai xe", odometerStart = 100 });
            await SoftAsync("Admin không thấy xe 'Đang chạy' không reload", () => Expect(RowOf(admin, v.Plate).GetByText("Đang chạy").First).ToBeVisibleAsync());
            await SoftAsync("Accountant không thấy chuyến tự sinh không reload", () => Expect(RowOf(acc, n.Code)).ToBeVisibleAsync());
            await RowOf(acc, n.Code).GetByRole(AriaRole.Button, new() { Name = "Kết thúc chuyến" }).ClickAsync();
            var dlg = Modal(acc, "Kết thúc chuyến");
            await TypeAsync(dlg.GetByLabel("Km cuối"), "200");
            await Button(dlg, "Lưu").ClickAsync();
            await SoftAsync("Admin không thấy xe 'Rảnh' không reload", () => Expect(RowOf(admin, v.Plate).GetByText("Rảnh").First).ToBeVisibleAsync());
            SoftVerify();
        }
        finally { Realtime = false; await SeedDispatch.DiscontinueVehicleAsync(v.Id); await SeedKit.StopAutoOrdersAsync(); }
    }
}
