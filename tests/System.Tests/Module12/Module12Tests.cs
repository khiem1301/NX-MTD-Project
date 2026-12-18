using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright;
using static System.Tests.UiKit;

namespace System.Tests.Module12;

[TestCaseOrderer("System.Tests.AlphabeticalOrderer", "System.Tests")]
[Collection("SequentialState")]
public class Module12Tests : StBase
{
    private async Task<ILocator> OpenRequestAsync(IPage page, string url, string title)
    {
        await GoAsync(page, url);
        var search = page.GetByPlaceholder("Tìm theo mã, tên...");
        if (await search.CountAsync() > 0) { await search.FillAsync(title); await search.PressAsync("Enter"); }
        await RowOf(page, title).GetByRole(AriaRole.Button).First.ClickAsync();
        var dlg = page.GetByRole(AriaRole.Dialog).First;
        await Expect(dlg).ToBeVisibleAsync();
        return dlg;
    }

    private async Task<int> ApiStatusAsync(IPage page, string method, string path, object? data = null)
    {
        var token = await page.EvaluateAsync<string>("localStorage.getItem('nxmtd.accessToken')");
        var r = await page.Context.APIRequest.FetchAsync($"{BaseUrl}/api/v1{path}",
            new() { Method = method, Headers = new Dictionary<string, string> { ["Authorization"] = "Bearer " + token }, DataObject = data });
        return r.Status;
    }

    /// <summary>Một ngày đã qua trong tháng hiện tại, đổi giữa các lần chạy để không đụng bản chấm công cũ.</summary>
    private static DateTime PastDay()
    {
        var t = DateTime.Today;
        return new DateTime(t.Year, t.Month, 1 + int.Parse(UiKit.Next()) % Math.Max(1, t.Day - 1));
    }

    private async Task CreateFromRjAsync(string? grade)
    {
        var rj = await SeedKit.CallAsync("Admin", HttpMethod.Get, "/accountant/attendance/rj-employees?onlyUnmapped=true");
        var pick = rj.EnumerateArray().First();
        var code = pick.GetProperty("attendanceCode").GetInt32().ToString();
        var name = pick.GetProperty("fullName").GetString()!;
        var admin = await AsAsync("Admin", "/attendance");
        await admin.GetByRole(AriaRole.Tab, new() { Name = "Nhân viên" }).ClickAsync();
        await admin.GetByRole(AriaRole.Checkbox, new() { Name = "Chỉ hiện chưa tạo trên hệ thống" }).CheckAsync();
        var row = admin.GetByRole(AriaRole.Row).Filter(new() { Has = admin.GetByRole(AriaRole.Cell, new() { Name = code, Exact = true }) });
        await row.GetByRole(AriaRole.Button).ClickAsync();
        var dlg = admin.GetByRole(AriaRole.Dialog);
        await Expect(dlg).ToBeVisibleAsync();
        await SoftAsync("tiêu đề/nút của modal không phải 'Tạo hồ sơ …'", () => Expect(dlg.GetByText(new Regex("^Tạo hồ sơ")).First).ToBeVisibleAsync(new() { Timeout = 3000 }));
        await SoftAsync("modal thiếu họ tên + mã chấm công", async () =>
        {
            await Expect(dlg).ToContainTextAsync(name);
            await Expect(dlg).ToContainTextAsync(code);
        });
        await SoftAsync("ô bậc thợ không có placeholder 'Chưa đặt bậc'", () => Expect(dlg.GetByText("Chưa đặt bậc")).ToBeVisibleAsync());
        if (grade is not null)
        {
            await dlg.GetByRole(AriaRole.Combobox).ClickAsync();
            await admin.Locator($".ant-select-item-option[title='{grade}']").ClickAsync();
        }
        var resp = await admin.RunAndWaitForResponseAsync(() => dlg.Locator(".ant-modal-footer").GetByRole(AriaRole.Button).Last.ClickAsync(),
            r => r.Url.Contains("/employees/from-rj") && r.Request.Method == "POST");
        resp.Status.Should().BeInRange(200, 299, await resp.TextAsync());
        resp.Request.PostData.Should().Contain(grade is null ? "\"gradeCode\":null" : $"\"gradeCode\":\"{grade}\"");
        await SoftAsync("không hiện mật khẩu tạm", () => Expect(admin.GetByRole(AriaRole.Dialog).Filter(new() { HasText = "Mật khẩu tạm" })).ToBeVisibleAsync());
        var list = await SeedKit.CallAsync("Admin", HttpMethod.Get, "/accountant/attendance/rj-employees");
        var made = list.EnumerateArray().First(e => e.GetProperty("attendanceCode").GetInt32().ToString() == code);
        var employeeId = made.GetProperty("employeeId").GetInt32();
        var employee = await SeedKit.CallAsync("Admin", HttpMethod.Get, $"/admin/employees/{employeeId}");
        await SoftAsync("hồ sơ sau khi tạo sai họ tên / mã chấm công / bậc", () => Task.Run(() =>
        {
            employee.GetProperty("fullName").GetString().Should().Be(name);
            employee.GetProperty("attendanceCode").GetInt32().ToString().Should().Be(code);
            employee.GetProperty("currentGradeCode").GetString().Should().Be(grade);
        }));
        // Dọn: cho nghỉ việc qua giao diện tài khoản vừa tạo
        try { await AccountKit.ResignAsync(admin, employee.GetProperty("employeeCode").GetString()!); }
        catch (Exception) { }
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_001()
    {
        CaseId = "ST_M12_001";
        foreach (var (role, hasSync) in new[] { ("Admin", true), ("Manager", false), ("Accountant", false) })
        {
            var p = await AsAsync(role, "/attendance");
            var tabs = p.GetByRole(AriaRole.Tab);
            await SoftAsync($"{role}: số tab/ tab 'Đồng bộ' không đúng ({(hasSync ? "4 tab gồm Đồng bộ" : "không có Đồng bộ")})", async () =>
            {
                await Expect(p.GetByRole(AriaRole.Tab, new() { Name = "Đồng bộ" })).ToHaveCountAsync(hasSync ? 1 : 0);
                if (hasSync) await Expect(tabs).ToHaveCountAsync(4);
            });
            if (role == "Manager")
                await SoftAsync("Manager (được phép theo thiết kế) không gọi được sync-health 200", async () => (await ApiStatusAsync(p, "GET", "/accountant/attendance/sync-health")).Should().Be(200));
        }
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_002()
    {
        CaseId = "ST_M12_002";
        await SeedKit.ImportPunchAsync(5678, PastDay());   // mã chưa gắn nhân viên
        var admin = await AsAsync("Admin", "/attendance");
        await SoftAsync("không có tab Đồng bộ", async () => await admin.GetByRole(AriaRole.Tab, new() { Name = "Đồng bộ" }).ClickAsync());
        await SoftAsync("đã nhập lượt quẹt mã 5678 nhưng không có danh sách mã chưa khớp / nút 'Gán mã chấm công' để gán", () => Expect(admin.GetByText("5678")).ToBeVisibleAsync(new() { Timeout = 5000 }));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_003()
    {
        CaseId = "ST_M12_003";
        var admin = await AsAsync("Admin", "/attendance");
        await SoftAsync("không có nút 'Gán mã chấm công' trên giao diện (danh sách mã chưa khớp không được hiển thị)", async () =>
        {
            await admin.GetByRole(AriaRole.Tab, new() { Name = "Đồng bộ" }).ClickAsync();
            await Btn(admin, "Gán mã chấm công").First.ClickAsync(new() { Timeout = 4000 });
            var dlg = Modal(admin, "Gán mã chấm công");
            await Button(dlg, "Lưu").ClickAsync(new() { Force = true });
            await Expect(dlg.GetByText("Vui lòng chọn nhân viên.")).ToBeVisibleAsync();
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_004()
    {
        CaseId = "ST_M12_004";
        var day = PastDay();
        var title = await SeedKit.ApprovedAttendanceRequestAsync(day);
        var reason = "ST_AUTO_ cham ho " + UiKit.Next();
        var acc = await AsAsync("Accountant", "/attendance");
        await acc.GetByRole(AriaRole.Tab, new() { Name = "Chấm công hộ" }).ClickAsync();
        await Btn(acc, "Chấm công hộ").Last.ClickAsync();
        var dlg = Modal(acc, "Chấm công hộ");
        await PickAsync(acc, FormCombo(dlg, "Loại chấm bù"), "đơn");
        await PickAsync(acc, dlg.Locator(".ant-form-item").Filter(new() { HasText = "Nhân viên" }).GetByRole(AriaRole.Combobox).Nth(0), "MAY1");
        var emp = dlg.Locator(".ant-form-item").Filter(new() { HasText = "Nhân viên" }).GetByRole(AriaRole.Combobox).Nth(1);
        await emp.FillAsync("CNMAY1 -");
        await Options(acc).Filter(new() { HasText = "CNMAY1 -" }).First.ClickAsync();
        await DateAsync(dlg.GetByLabel("Ngày công"), day.ToString("dd/MM/yyyy"));
        await SoftAsync("công nhân không tạo được đơn 'Chấm công bù' trên giao diện (/requests không có loại này cho vai trò nào)", async () =>
        {
            var cn = await AsAsync("Worker", "/requests");
            await Btn(cn, "Tạo đơn").ClickAsync(new() { Timeout = 3000 });
            await cn.GetByRole(AriaRole.Dialog).GetByRole(AriaRole.Combobox).First.ClickAsync(new() { Timeout = 3000 });
            await Expect(Options(cn).Filter(new() { HasText = "Chấm công bù" })).ToBeVisibleAsync(new() { Timeout = 3000 });
        });
        await SoftAsync("đơn đã duyệt không chọn được", async () =>
        {
            var combo = FormCombo(dlg, "Đơn xin chấm bù đã duyệt");
            await combo.ClickAsync();
            await combo.FillAsync(title);
            await Options(acc).Filter(new() { HasText = title }).First.ClickAsync();
        });
        await dlg.GetByLabel("Lý do").FillAsync(reason);
        await SoftAsync("không lưu được chấm công hộ kèm requestId", async () =>
        {
            var resp = await acc.RunAndWaitForResponseAsync(() => Button(dlg, "Lưu").ClickAsync(),
                r => r.Url.Contains("/attendance/adjustments") && r.Request.Method == "POST", new() { Timeout = 10000 });
            resp.Request.PostData.Should().Contain("\"requestId\"");
            resp.Status.Should().BeInRange(200, 299, await resp.TextAsync());
        });
        var w = await AsAsync("Worker", "/my/attendance");
        await SoftAsync("công nhân không thấy ngày công vừa chấm hộ", () => Expect(w.GetByText(day.ToString("dd/MM/yyyy")).First).ToBeVisibleAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_005()
    {
        CaseId = "ST_M12_005";
        var acc = await AsAsync("Accountant", "/attendance");
        await acc.GetByRole(AriaRole.Tab, new() { Name = "Chấm công hộ" }).ClickAsync();
        await Btn(acc, "Chấm công hộ").Last.ClickAsync();
        var dlg = Modal(acc, "Chấm công hộ");
        await SoftAsync("bỏ trống: không báo required / nút xác nhận không disabled", async () =>
        {
            await Button(dlg, "Lưu").ClickAsync(new() { Force = true });
            await Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
            await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
        });
        await SoftAsync("Lý do khoảng trắng không báo required", async () =>
        {
            await dlg.GetByLabel("Lý do").FillAsync("   ");
            await Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_006()
    {
        CaseId = "ST_M12_006";
        var day = PastDay();
        var admin = await AsAsync("Admin", "/attendance");
        await admin.GetByRole(AriaRole.Tab, new() { Name = "Đồng bộ" }).ClickAsync();
        await admin.Locator("input[type=file]").First.SetInputFilesAsync(new FilePayload
        {
            Name = "st_auto_chamcong.xlsx", MimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            Buffer = SeedKit.PunchWorkbook(SeedKit.WorkerAttendanceCode, day),
        });
        await Btn(admin, "Xem trước").ClickAsync();
        await SoftAsync("xem trước không hiện số dòng / số lượt quẹt", async () =>
        {
            await Expect(admin.GetByText("Số dòng đọc được")).ToBeVisibleAsync();
            await Expect(admin.GetByText("Số lượt quẹt hợp lệ")).ToBeVisibleAsync();
        });
        await SoftAsync("xác nhận nhập không hiện kết quả", async () =>
        {
            await Btn(admin, "Nhập dữ liệu").ClickAsync();
            await ConfirmDlg(admin);
            await AssertToastAsync(admin, "Đã nhập file Excel");
        });
        await GoAsync(admin, "/attendance");
        await SoftAsync("bảng công ngày không cập nhật sau F5", async () =>
        {
            await Expect(admin.GetByRole(AriaRole.Row).Filter(new() { HasText = "CNMAY1" }).Filter(new() { HasText = day.ToString("dd/MM/yyyy") }).First)
                .ToBeVisibleAsync();
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_007()
    {
        CaseId = "ST_M12_007";
        var admin = await AsAsync("Admin", "/attendance");
        await admin.GetByRole(AriaRole.Tab, new() { Name = "Đồng bộ" }).ClickAsync();
        var input = admin.Locator("input[type=file]").First;
        await SoftAsync("accept không giới hạn .xlsx/.xls", async () => (await input.GetAttributeAsync("accept") ?? "").Should().Contain(".xls"));
        await input.SetInputFilesAsync(new FilePayload { Name = "st_auto.csv", MimeType = "text/csv", Buffer = System.Text.Encoding.UTF8.GetBytes("a,b\n1,2") });
        await SoftAsync("file .csv không bị chặn", () => Expect(Errors(admin).First).ToBeVisibleAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_008()
    {
        CaseId = "ST_M12_008";
        var tl = await AsAsync("TeamLeader", "/team/attendance");
        await SoftAsync("TL không vào được /team/attendance", async () => PathOf(tl).Should().Be("/team/attendance"));
        var admin = await AsAsync("Admin");
        await admin.GotoAsync("/my/attendance");
        await SoftAsync("Admin gõ /my/attendance không redirect '/'", () => admin.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/"));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_009()
    {
        CaseId = "ST_M12_009";
        await SeedKit.ImportPunchAsync(SeedKit.WorkerAttendanceCode, DateTime.Now);   // Worker quẹt vân tay hôm nay (qua import chấm công công khai)
        var w = await AsAsync("Worker", "/my/meals");
        await SoftAsync("không có tick ăn (Worker chưa quẹt vân tay hôm nay: không dựng được dữ liệu máy chấm công)", () => Expect(w.GetByRole(AriaRole.Checkbox).First).ToBeVisibleAsync(new() { Timeout = 3000 }));
        var tl = await AsAsync("TeamLeader", "/team/meals");
        await SoftAsync("không có nút 'Xác nhận đã rà soát'", () => Expect(Btn(tl, "Xác nhận đã rà soát")).ToBeVisibleAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_010()
    {
        CaseId = "ST_M12_010";
        var w = await AsAsync("Worker", "/my/meals");
        // Lượt quẹt đã nhập (vd ST_M12_009) không xóa được và dùng chung tài khoản Worker: không dựng lại được trạng thái 'chưa quẹt'
        Skip.If(await w.GetByRole(AriaRole.Checkbox).CountAsync() > 0, "Worker đã có lượt quẹt hôm nay (do ST_M12_009 dựng, không xóa được): không kiểm được trạng thái chưa quẹt.");
        await SoftAsync("Worker chưa quẹt mà vẫn hiện tick (hoặc ngược lại: không có thông báo trạng thái)", () => Expect(w.GetByRole(AriaRole.Checkbox)).ToHaveCountAsync(0));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_011()
    {
        CaseId = "ST_M12_011";
        var acc = await AsAsync("Accountant", "/meals/summary");
        // Ô nằm ở tab "Suất khách", đơn giá ở tab "Đơn giá" (mặc định mở tab "Tổng hợp")
        await acc.GetByRole(AriaRole.Tab, new() { Name = "Suất khách" }).ClickAsync();
        var guest = acc.GetByLabel("Số suất khách");
        Skip.If(await guest.IsDisabledAsync(), "Suất ăn hôm nay đã quá giờ chốt nên ô nhập khách bị khóa (phụ thuộc giờ chạy): bỏ qua (N/A).");
        await SoftAsync("không có ô 'Số suất khách'", () => Expect(guest).ToBeVisibleAsync());
        await SoftAsync("bỏ trống không báo 'Vui lòng nhập số suất khách.'", async () =>
        {
            await TypeAsync(guest, "");
            await Btn(acc, "Lưu suất khách").ClickAsync(new() { Force = true });
            await Expect(acc.GetByText("Vui lòng nhập số suất khách.")).ToBeVisibleAsync();
        });
        await SoftAsync("−1 không bị chặn", async () =>
        {
            await guest.ClickAsync(); await guest.PressSequentiallyAsync("-1");
            await Expect(guest).Not.ToHaveValueAsync(new Regex("-"));
        });
        await SoftAsync("0 không lưu được", async () =>
        {
            await TypeAsync(guest, "0");
            await Btn(acc, "Lưu suất khách").ClickAsync();
            await AssertToastAsync(acc, "Đã lưu");
        });
        var note = acc.GetByLabel(new Regex("^Ghi chú"));
        await SoftAsync("ghi chú 301 không bị chặn", async () => { await note.FillAsync(new string('N', 301)); (await note.InputValueAsync()).Length.Should().BeLessOrEqualTo(300); });
        await acc.GetByRole(AriaRole.Tab, new() { Name = "Đơn giá" }).ClickAsync();
        await SoftAsync("Đơn giá nhập được trước giờ chốt", () => Expect(acc.GetByLabel("Đơn giá một suất")).ToBeDisabledAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_012()
    {
        CaseId = "ST_M12_012";
        var admin = await AsAsync("Admin", "/admin/system-settings");
        var cutoff = admin.GetByLabel("Giờ chốt suất ăn");
        await SoftAsync("không có ô 'Giờ nhắc xác nhận'/'Giờ chốt suất ăn'", async () =>
        {
            await Expect(admin.GetByLabel("Giờ nhắc xác nhận")).ToBeVisibleAsync();
            await Expect(cutoff).ToBeVisibleAsync();
        });
        await SoftAsync("giờ chốt ngoài khoảng không báo cutoffRange có giá trị thật", async () =>
        {
            await cutoff.ClickAsync(); await cutoff.FillAsync("23:59"); await cutoff.PressAsync("Enter");
            await Expect(admin.GetByText(new Regex("Giờ chốt.*từ \\d{2}:\\d{2}.*đến \\d{2}:\\d{2}|\\{from\\}")).First).ToBeVisibleAsync();
        });
        SoftVerify();
    }

    private async Task<ILocator> OpenCreateRequestAsync(IPage page)
    {
        await GoAsync(page, "/requests");
        await Btn(page, "Tạo đơn").ClickAsync();
        return Modal(page, "Tạo đơn");
    }

    [Fact]
    public async Task ST_M12_013()
    {
        CaseId = "ST_M12_013";
        var tl = await AsAsync("TeamLeaderCutting");
        var dlg = await OpenCreateRequestAsync(tl);
        var title = "ST_AUTO_ xin nvl " + Next();
        await PickAsync(tl, dlg.GetByRole(AriaRole.Combobox, new() { Name = "Loại đơn" }), "Xin NVL");
        await SoftAsync("không chọn được 'Người xử lý' WK", async () => await PickAsync(tl, dlg.GetByRole(AriaRole.Combobox, new() { Name = "Người xử lý" }), "Thủ kho"));
        await dlg.GetByLabel("Tiêu đề").FillAsync(title);
        await SoftAsync("không có dòng hàng + Số lượng để nhập 2 dòng (tổ cắt cần chọn lệnh cắt có vải còn xin được)", async () =>
        {
            await Expect(dlg.GetByRole(AriaRole.Spinbutton).First).ToBeVisibleAsync(new() { Timeout = 3000 });
        });
        await Button(dlg, "Lưu").ClickAsync(new() { Force = true });
        await SoftAsync("thiếu toast 'Đã gửi đơn, đang chờ xử lý.'", () => AssertToastAsync(tl, "Đã gửi đơn, đang chờ xử lý."));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_014()
    {
        CaseId = "ST_M12_014";
        var tl = await AsAsync("TeamLeader");
        var dlg = await OpenCreateRequestAsync(tl);
        await PickAsync(tl, dlg.GetByRole(AriaRole.Combobox, new() { Name = "Loại đơn" }), "Khác");
        var title = dlg.GetByLabel("Tiêu đề");
        await title.FillAsync(new string('T', 201));
        await SoftAsync("Tiêu đề 201 không bị chặn", async () => (await title.InputValueAsync()).Length.Should().BeLessOrEqualTo(200));
        await SoftAsync("loại Khác vẫn có dòng chi tiết", () => Expect(dlg.GetByRole(AriaRole.Spinbutton)).ToHaveCountAsync(0));
        await SoftAsync("loại Khác: thiếu Người xử lý không báo required / nút gửi không disabled", async () =>
        {
            await Button(dlg, "Lưu").ClickAsync(new() { Force = true });
            await Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
            await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_015()
    {
        CaseId = "ST_M12_015";
        var rq = await SeedRequest.CreateOtherAsync();
        var mgr = await AsAsync("Manager");
        var dlg = await OpenRequestAsync(mgr, "/requests/inbox", rq.Title);
        await Btn(dlg, "Từ chối").ClickAsync();
        var reject = Modal(mgr, "Từ chối");
        await SoftAsync("bỏ trống lý do: không báo required / OK không disabled", async () =>
        {
            await Button(reject, "Xác nhận").ClickAsync(new() { Force = true });
            await Expect(reject.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
        });
        await reject.GetByLabel("Lý do").FillAsync("ST_AUTO_ khong hop le");
        await Button(reject, "Xác nhận").ClickAsync();
        await SoftAsync("thiếu toast 'Đã từ chối đơn.'", () => AssertToastAsync(mgr, "Đã từ chối đơn."));
        var tl = await AsAsync("TeamLeader", "/requests");
        await SoftAsync("người tạo không thấy 'Bị từ chối'", () => Expect(RowOf(tl, rq.Title).GetByText("Bị từ chối")).ToBeVisibleAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_016()
    {
        CaseId = "ST_M12_016";
        var rq = await SeedRequest.CreateOtherAsync();
        var mgr = await AsAsync("Manager");
        var dlg = await OpenRequestAsync(mgr, "/requests/inbox", rq.Title);
        await Btn(dlg, "Duyệt").ClickAsync();
        var ap = Modal(mgr, "Duyệt");
        await Button(ap, "Xác nhận").ClickAsync();
        await SoftAsync("thiếu toast 'Đã duyệt đơn.'", () => AssertToastAsync(mgr, "Đã duyệt đơn."));
        var wk = await AsAsync("WarehouseKeeper");
        await wk.GotoAsync("/requests/inbox?fromRequest=999999&requestType=MaterialRequisition");
        await SoftAsync("id không tồn tại: không có thông báo rõ ràng", () => Expect(Errors(wk).Or(wk.GetByText(new Regex("không tìm thấy|không tồn tại", RegexOptions.IgnoreCase))).First).ToBeVisibleAsync());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_017()
    {
        CaseId = "ST_M12_017";
        var a = await SeedRequest.CreateOtherAsync();
        await SeedRequest.ApproveAsync("Manager", a.Id);
        var mgr = await AsAsync("Manager");
        var dlg = await OpenRequestAsync(mgr, "/requests/inbox", a.Title);
        await Btn(dlg, "Hoàn thành").Last.ClickAsync();
        await SoftAsync("thiếu toast 'Đã hoàn thành đơn.'", async () =>
        {
            if (await mgr.Locator(".ant-modal-confirm").CountAsync() > 0) await ConfirmDlg(mgr);
            await AssertToastAsync(mgr, "Đã hoàn thành đơn.");
        });
        var b = await SeedRequest.CreateOtherAsync();
        await SeedRequest.ApproveAsync("Manager", b.Id);
        var d2 = await OpenRequestAsync(mgr, "/requests/inbox", b.Title);
        await Btn(d2, "Không hoàn thành").ClickAsync();
        var nc = Modal(mgr, "Không hoàn thành");
        await SoftAsync("thiếu lý do: không bị chặn", async () =>
        {
            await Button(nc, "Xác nhận").ClickAsync(new() { Force = true });
            await Expect(nc.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
        });
        await nc.GetByLabel("Lý do").FillAsync("ST_AUTO_ khong lam duoc");
        await Button(nc, "Xác nhận").ClickAsync();
        await SoftAsync("thiếu toast 'Đã ghi nhận đơn không hoàn thành.'", () => AssertToastAsync(mgr, "Đã ghi nhận đơn không hoàn thành."));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_018()
    {
        CaseId = "ST_M12_018";
        var rq = await SeedRequest.CreateOtherAsync();
        var tl = await AsAsync("TeamLeader");
        var dlg = await OpenRequestAsync(tl, "/requests", rq.Title);
        await SeedRequest.ApproveAsync("Manager", rq.Id);
        await Btn(dlg, "Hủy đơn").ClickAsync();
        await SoftAsync("hủy đơn đã duyệt: không nhận lỗi BE rõ ràng", async () =>
        {
            if (await tl.Locator(".ant-modal-confirm").CountAsync() > 0) await ConfirmDlg(tl);
            else await Button(Modal(tl, "Hủy"), "Xác nhận").ClickAsync();
            await Expect(Errors(tl).First).ToBeVisibleAsync();
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_019()
    {
        CaseId = "ST_M12_019";
        var tl = await AsAsync("TeamLeader");
        var dlg = await OpenCreateRequestAsync(tl);
        await PickAsync(tl, dlg.GetByRole(AriaRole.Combobox, new() { Name = "Loại đơn" }), "Khác");
        await PickAsync(tl, dlg.GetByRole(AriaRole.Combobox, new() { Name = "Người xử lý" }), "Quản đốc");
        await dlg.GetByLabel("Tiêu đề").FillAsync("ST_AUTO_ ngay qua khu");
        await dlg.GetByLabel("Nội dung").FillAsync("ST_AUTO_");
        await UiKit.DateAsync(dlg.GetByLabel("Ngày cần"), "01/01/2020");
        await Button(dlg, "Lưu").ClickAsync(new() { Force = true });
        await SoftAsync("không có phản hồi (chấp nhận hoặc lỗi rõ ràng)", () => Expect(Errors(tl).Or(Toast(tl, "Đã gửi đơn")).Or(dlg.Locator(".ant-form-item-explain-error")).First).ToBeVisibleAsync());
        SoftVerify();
    }

    [Theory]
    [InlineData("ST_M12_020", "Worker", "/requests/inbox")]
    [InlineData("ST_M12_020", "Worker", "/attendance")]
    [InlineData("ST_M12_020", "Worker", "/team/meals")]
    [InlineData("ST_M12_020", "Accountant", "/admin/system-settings")]
    public async Task ST_M12_020(string caseId, string role, string url)
    {
        CaseId = caseId;
        var p = await AsAsync(role);
        await p.GotoAsync(url);
        await p.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/");
        await Expect(p.GetByRole(AriaRole.Main)).ToBeVisibleAsync();
    }


    [Theory]
    [InlineData("ST_M12_021", "Admin")]
    [InlineData("ST_M12_021", "Manager")]
    public async Task ST_M12_021(string caseId, string role)
    {
        CaseId = caseId;
        var p = await AsAsync(role);
        await p.GotoAsync("/admin/meal-settings");
        await p.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/");
        await Expect(p.GetByRole(AriaRole.Main)).ToBeVisibleAsync();
        await Expect(p.GetByText("Giờ chốt suất ăn", new() { Exact = true })).ToHaveCountAsync(0);
    }
    [Fact]
    public async Task ST_M12_022()
    {
        CaseId = "ST_M12_022";
        var acc = await AsAsync("Accountant", "/attendance");
        var reqs = new List<string>();
        acc.Request += (_, r) => { if (r.Url.Contains("timesheets")) reqs.Add(r.Url); };
        var header = acc.GetByRole(AriaRole.Columnheader, new() { Name = "Ngày" }).First;
        await SoftAsync("không có cột 'Ngày' để sắp xếp", async () =>
        {
            await header.ClickAsync(); await header.ClickAsync();
            await Expect(acc.GetByRole(AriaRole.Main)).ToBeVisibleAsync();
        });
        await SoftAsync("request không mang sortBy/sortDir", async () => { reqs.Any(u => u.Contains("sortBy") && u.Contains("sortDir")).Should().BeTrue(); });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_023()
    {
        CaseId = "ST_M12_023";
        await CreateFromRjAsync(grade: "B");   // server không có bậc B3: dùng bậc B đang dùng
    }

    [Fact]
    public async Task ST_M12_024()
    {
        CaseId = "ST_M12_024";
        await CreateFromRjAsync(grade: null);
    }

    [Fact]
    public async Task ST_M12_025()
    {
        CaseId = "ST_M12_025";
        var tl = await AsAsync("TeamLeaderCutting");
        var dlg = await OpenCreateRequestAsync(tl);
        await PickAsync(tl, dlg.GetByRole(AriaRole.Combobox, new() { Name = "Loại đơn" }), "Xin NVL");
        await SoftAsync("không có Select lệnh cắt", async () =>
        {
            await FormCombo(dlg, "Lệnh cắt").ClickAsync(new() { Timeout = 4000 });
            await Expect(Options(tl).First).ToBeVisibleAsync();
        });
        await SoftAsync("danh sách lệnh cắt chứa lệnh đã hủy", async () => (await Options(tl).AllInnerTextsAsync()).Count(t => t.Contains("CANCELLED")).Should().Be(0));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M12_026()
    {
        CaseId = "ST_M12_026";
        var c = await SeedCutting.NewWorkOrderAsync();
        try
        {
            var tl = await AsAsync("TeamLeaderCutting");
            var dlg = await OpenCreateRequestAsync(tl);
            await PickAsync(tl, dlg.GetByRole(AriaRole.Combobox, new() { Name = "Loại đơn" }), "Xin NVL");
            await SoftAsync("không chọn được lệnh cắt vừa lập để tự điền dòng vải", async () =>
            {
                await PickAsync(tl, FormCombo(dlg, "Lệnh cắt"), c.WorkOrderCode);
                await Expect(dlg.GetByRole(AriaRole.Spinbutton).First).ToBeVisibleAsync();
            });
            await SoftAsync("số lượng vượt còn xin được không báo lỗi inline / nút gửi không disabled", async () =>
            {
                await TypeAsync(dlg.GetByRole(AriaRole.Spinbutton).First, "9999999");
                await Expect(dlg.Locator(".ant-form-item-explain-error").First).ToBeVisibleAsync();
                await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
            });
            SoftVerify();
        }
        finally { await SeedKit.StopAutoOrdersAsync(); }
    }

    [Fact]
    public async Task ST_M12_027()
    {
        CaseId = "ST_M12_027";
        Realtime = true;
        try
        {
            var rq = await SeedRequest.CreateOtherAsync();
            var tl = await AsAsync("TeamLeader", "/requests");
            await Expect(RowOf(tl, rq.Title)).ToBeVisibleAsync();
            await SeedRequest.ApproveAsync("Manager", rq.Id);
            await SoftAsync("màn người tạo không tự đổi trạng thái đơn không reload", () => Expect(RowOf(tl, rq.Title).GetByText("Chờ xử lý")).ToBeVisibleAsync());
            await SoftAsync("không dựng được 'TL xác nhận rà soát suất ăn' để kiểm cập nhật suất ăn của Accountant", () => Expect(Btn(tl, "Xác nhận đã rà soát")).ToBeVisibleAsync(new() { Timeout = 1500 }));
            SoftVerify();
        }
        finally { Realtime = false; }
    }

    [Fact]
    public async Task ST_M12_028()
    {
        CaseId = "ST_M12_028";
        var ctx = await Browser.NewContextAsync(new() { BaseURL = BaseUrl, ViewportSize = new() { Width = 390, Height = 844 }, Locale = "vi-VN" });
        var p = await ctx.NewPageAsync();
        var (u, pw) = GetAccount("Worker");
        await p.GotoAsync("/login");
        await FillLoginAsync(p, u, pw);
        await p.WaitForURLAsync(x => !x.Contains("/login"));
        await GoAsync(p, "/my/attendance");
        await SoftAsync("trang cuộn ngang trên điện thoại", async () =>
        {
            var overflow = await p.EvaluateAsync<bool>("document.documentElement.scrollWidth > window.innerWidth + 1");
            overflow.Should().BeFalse();
        });
        await SoftAsync("không có dữ liệu bảng công dạng card", () => Expect(p.GetByRole(AriaRole.Main)).ToBeVisibleAsync());
        await ctx.CloseAsync();
        SoftVerify();
    }
}
