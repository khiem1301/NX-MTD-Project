using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.Playwright;
using static System.Tests.UiKit;
using static System.Tests.Module6.SeedWarehouse;

namespace System.Tests.Module6;

/// <summary>Phiếu cấp, phiếu trả, phiên đăng nhập (ST_M6_058–091).</summary>
public partial class Module6Tests
{
    private const string TL = "TeamLeaderCutting";
    private static string? _teamCode;

    private static async Task<string> CuttingTeamAsync() => _teamCode ??=
        (await Get("Admin", "/admin/teams?includeDiscontinued=true")).EnumerateArray()
            .First(t => t.GetProperty("teamId").GetInt32() == CuttingTeamId).GetProperty("teamCode").GetString()!;

    private async Task<(IPage, ILocator, List<string>)> IssueFormAsync(Ord o)
    {
        var team = await CuttingTeamAsync();
        var wk = await AsAsync(WK, Issues);
        await Add(wk).ClickAsync();
        var dlg = Dlg(wk);
        await ChooseAsync(wk, Combo(dlg, "Tổ nhận"), team);
        await ChooseAsync(wk, Combo(dlg, "Đơn hàng"), o.Code);
        await DateAsync(dlg.GetByLabel("Ngày cấp"), Vn());
        return (wk, dlg, TrackWrites(wk, "/material-issues"));
    }

    private static async Task<ILocator> AddIssueLineAsync(IPage p, ILocator dlg, Mat m, string? qty)
    {
        await Btn(dlg, "Thêm NVL").ClickAsync();
        var row = dlg.GetByRole(AriaRole.Row).Filter(new() { Has = p.GetByRole(AriaRole.Combobox) }).Last;
        var combo = row.GetByRole(AriaRole.Combobox).First;
        await combo.ClickAsync();
        await combo.FillAsync(m.Code);
        await Options(p).Filter(new() { HasText = m.Code }).First.ClickAsync();
        if (qty is not null) await TypeAsync(row.GetByRole(AriaRole.Spinbutton).First, qty);
        return row;
    }

    private static Task<int?> SaveIssueAsync(IPage wk, ILocator dlg) =>
        SendAsync(wk, "/material-issues", () => Button(dlg, "Lưu").ClickAsync(new() { Timeout = 3000 }));

    private static async Task<List<string>> IssuesOfAsync(string orderCode) =>
        (await Get(WK, $"/warehouse-keeper/material-issues?page=1&pageSize=20&keyword={orderCode}")).GetProperty("items")
            .EnumerateArray().Select(x => x.GetProperty("issueCode").GetString()!).ToList();

    [Fact]
    public async Task ST_M6_058()
    {
        CaseId = "ST_M6_058";
        var (m, o) = await StockAsync(500);
        var (wk, dlg, _) = await IssueFormAsync(o);
        await AddIssueLineAsync(wk, dlg, m, "50,5");
        await SaveIssueAsync(wk, dlg);
        await SoftAsync("thiếu toast 'Đã lập phiếu cấp, số lượng đã được giữ chỗ.'", () => AssertToastAsync(wk, "Đã lập phiếu cấp, số lượng đã được giữ chỗ."));
        await GoAsync(wk, Issues);
        var row = await SearchRowAsync(wk, o.Code);
        await SoftAsync("sau F5 phiếu không 'Chờ tổ nhận'", () => Expect(row).ToContainTextAsync("Chờ tổ nhận"));
        var available = await AvailableAsync(m);
        await SoftAsync($"khả dụng = {available}, kỳ vọng 449,5", () => Task.Run(() => available.Should().Be(449.5m)));
        await StockIsAsync(m, 500);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_059()
    {
        CaseId = "ST_M6_059";
        var (m, o) = await StockAsync(500);
        var (t, to) = await StockAsync(50, "TRIM");
        var (wk, dlg, sent) = await IssueFormAsync(o);
        foreach (var (mat, qty, what) in new[] { (m, "1,234", "vải 1,234"), (t, "1,5", "phụ liệu 1,5") })
        {
            ILocator row;
            try { row = await AddIssueLineAsync(wk, dlg, mat, null); }
            catch (TimeoutException) { await SoftAsync($"{what}: chọn được NVL trong ô chọn", () => throw new TimeoutException("không chọn được NVL")); continue; }
            var box = row.GetByRole(AriaRole.Spinbutton).First;
            await TypeAsync(box, qty);
            await SoftAsync($"{what} không bị chặn", async () =>
            {
                if (await box.InputValueAsync() != qty) return;
                await Expect(FieldError(dlg)).ToBeVisibleAsync(new() { Timeout = 4000 });
            });
        }
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_060()
    {
        CaseId = "ST_M6_060";
        var (m, o) = await StockAsync(500);
        var (wk, dlg, _) = await IssueFormAsync(o);
        await AddIssueLineAsync(wk, dlg, m, "600");
        var status = await SaveIssueAsync(wk, dlg);
        if (status is >= 200 and < 300) await SoftAsync("BE nhận phiếu cấp vượt khả dụng", () => Task.Run(() => status.Should().BeGreaterThanOrEqualTo(400)));
        else await SoftAsync("không có thông báo lỗi rõ", () => Expect(Errors(wk).First).ToBeVisibleAsync());
        await SoftAsync("vẫn có phiếu được tạo", async () => (await IssuesOfAsync(o.Code)).Should().BeEmpty());
        var available = await AvailableAsync(m);
        await SoftAsync($"khả dụng đổi thành {available}", () => Task.Run(() => available.Should().Be(500)));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_061()
    {
        CaseId = "ST_M6_061";
        var (m, o) = await StockAsync(500);
        var (wk, dlg, sent) = await IssueFormAsync(o);
        await AddIssueLineAsync(wk, dlg, m, "1");
        await SoftAsync("không báo 'NVL này đã có ở dòng khác.' / Lưu không disabled", async () =>
        {
            await Btn(dlg, "Thêm NVL").ClickAsync();
            var combo = dlg.GetByRole(AriaRole.Row).Filter(new() { Has = wk.GetByRole(AriaRole.Combobox) }).Last.GetByRole(AriaRole.Combobox).First;
            await combo.ClickAsync();
            await combo.FillAsync(m.Code);
            var option = Options(wk).Filter(new() { HasText = m.Code });
            if (await option.CountAsync() == 0) return;   // đã chọn rồi thì không cho chọn lại
            await option.First.ClickAsync();
            await Expect(dlg.GetByText("NVL này đã có ở dòng khác.")).ToBeVisibleAsync();
            await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
        });
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_062()
    {
        CaseId = "ST_M6_062";
        var cut = await SeedCutting.NewWorkOrderAsync(issueFabric: false);
        var wk = await AsAsync(WK, Issues);
        await Add(wk).ClickAsync();
        var dlg = Dlg(wk);
        await ChooseAsync(wk, Combo(dlg, "Lệnh cắt (nếu có)"), cut.WorkOrderCode);
        await SoftAsync("Tổ nhận / Đơn hàng không tự điền và khóa", async () =>
        {
            await Expect(Combo(dlg, "Tổ nhận")).ToBeDisabledAsync();
            await Expect(Combo(dlg, "Đơn hàng")).ToBeDisabledAsync();
            await Expect(dlg.GetByText(cut.OrderCode).First).ToBeVisibleAsync();
        });
        await DateAsync(dlg.GetByLabel("Ngày cấp"), Vn());
        await SoftAsync("'Đề xuất số cấp' không thêm dòng vải", async () =>
        {
            await Btn(dlg, "Đề xuất số cấp").ClickAsync();
            await Expect(dlg.GetByRole(AriaRole.Spinbutton).First).ToBeVisibleAsync();
        });
        await SaveIssueAsync(wk, dlg);
        await SoftAsync("không có toast thành công", () => AssertToastAsync(wk, "Đã lập phiếu cấp"));
        await GoAsync(wk, Issues);
        var row = await SearchRowAsync(wk, cut.OrderCode);
        await SoftAsync("sau F5 phiếu không gắn lệnh cắt / tổ", async () =>
        {
            await Expect(row).ToContainTextAsync(cut.WorkOrderCode);
            await Expect(row).ToContainTextAsync(await CuttingTeamAsync());
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_063()
    {
        CaseId = "ST_M6_063";
        var (m, o) = await StockAsync(100);
        var detail = await Get("Admin", $"/admin/customer-orders/{o.Id}");
        await Post("Admin", $"/admin/customer-orders/{o.Id}/start-production", new { rowVer = detail.GetProperty("rowVer").GetString() });
        var title = "ST_AUTO_ xin NVL " + Next();
        var req = await Post(TL, "/common/requests", new
        {
            requestType = "MaterialRequisition", handlerRole = "WarehouseKeeper", title, content = "ST_AUTO_", orderId = o.Id,
            lines = new[] { new { materialId = m.Id, quantity = 10 } },
        });
        var id = req.ValueKind == System.Text.Json.JsonValueKind.Number ? req.GetInt32() : req.GetProperty("requestId").GetInt32();
        var d = await Get(TL, $"/common/requests/{id}");
        if (d.GetProperty("status").GetString() == "PendingApproval")
            await ApproveRequestAsync(id, d.GetProperty("rowVer").GetString());
        var wk = await AsAsync(WK, "/requests/inbox");
        await wk.GetByRole(AriaRole.Row).Filter(new() { HasText = title }).GetByRole(AriaRole.Button, new() { Name = "Xem" }).ClickAsync();
        await Btn(Dlg(wk), "Xử lý ngay").ClickAsync();
        await SoftAsync("không điều hướng tới /warehouse/material-issues?…", () => wk.WaitForURLAsync(u => u.Contains(Issues + "?")));
        var dlg = Dlg(wk);
        await SoftAsync("modal không tự mở / Tổ, Đơn không khóa", async () =>
        {
            await Expect(dlg.GetByLabel("Ngày cấp")).ToBeVisibleAsync();
            await Expect(Combo(dlg, "Tổ nhận")).ToBeDisabledAsync();
            await Expect(Combo(dlg, "Đơn hàng")).ToBeDisabledAsync();
        });
        await DateAsync(dlg.GetByLabel("Ngày cấp"), Vn());
        if (await dlg.GetByRole(AriaRole.Spinbutton).CountAsync() == 0) await AddIssueLineAsync(wk, dlg, m, "10");
        else await TypeAsync(dlg.GetByRole(AriaRole.Spinbutton).First, "10");
        await SaveIssueAsync(wk, dlg);
        await SoftAsync("không có toast thành công", () => AssertToastAsync(wk, "Đã lập phiếu cấp"));
        var after = (await Get(TL, $"/common/requests/{id}")).GetProperty("status").GetString();
        await SoftAsync($"đơn xin chưa được xử lý (trạng thái {after})", () => Task.Run(() => after.Should().NotBe("Approved")));
        SoftVerify();
    }

    /// <summary>Duyệt đơn xin: đơn xin NVL/BTP vào hộp duyệt của chính Thủ kho (người xử lý); thử Thủ kho, Quản đốc rồi Admin nếu không thấy đơn trong hộp duyệt của họ.</summary>
    private static async Task ApproveRequestAsync(int id, string? rowVer)
    {
        foreach (var role in new[] { "WarehouseKeeper", "Manager", "Admin" })
            try { await Post(role, $"/common/request-inbox/{id}/approve", new { note = "ST_AUTO_", rowVer }); return; }
            catch (InvalidOperationException) when (role != "Admin") { }
    }

    private async Task<(IPage, ILocator, List<string>, int)> PieceRequestFormAsync()
    {
        var s = await SeedSewing.NewFullAsync(allocate: 0, assign: true, qty: 40, issueToTeam: false);
        var title = "ST_AUTO_ xin BTP " + Next();
        var lines = await Get("Admin", $"/admin/customer-orders/{s.OrderId}");
        var req = await Post("TeamDeputy", "/common/requests", new
        {
            requestType = "SemiFinishedRequisition", handlerRole = "WarehouseKeeper", title, content = "ST_AUTO_", orderId = s.OrderId,
            lines = new[] { new { orderLineId = lines.GetProperty("lines")[0].GetProperty("orderLineId").GetInt32(), quantity = 30 } },
        });
        var id = req.ValueKind == System.Text.Json.JsonValueKind.Number ? req.GetInt32() : req.GetProperty("requestId").GetInt32();
        var d = await Get("TeamDeputy", $"/common/requests/{id}");
        if (d.GetProperty("status").GetString() == "PendingApproval")
            await ApproveRequestAsync(id, d.GetProperty("rowVer").GetString());
        var wk = await AsAsync(WK, Issues);
        await Add(wk).ClickAsync();
        var dlg = Dlg(wk);
        await dlg.GetByText("Cấp BTP", new() { Exact = true }).ClickAsync();
        await ChooseAsync(wk, Combo(dlg, "Đơn Xin BTP (nếu có)"), title);
        return (wk, dlg, TrackWrites(wk, "/material-issues"), id);
    }

    [Fact]
    public async Task ST_M6_064()
    {
        CaseId = "ST_M6_064";
        var (_, dlg, sent, _) = await PieceRequestFormAsync();
        // UI mới: chọn đơn xin BTP là dòng cấp đã có sẵn (số cấp = số xin); nút "Thêm dòng đề xuất" chỉ còn ở giao diện cũ
        if (await Btn(dlg, "Thêm dòng đề xuất").CountAsync() > 0) await Btn(dlg, "Thêm dòng đề xuất").ClickAsync();
        var box = dlg.GetByRole(AriaRole.Spinbutton).First;
        await Expect(box).ToBeVisibleAsync();
        await TypeAsync(box, "31");
        await SoftAsync("31 > đơn xin 30: không báo lỗi chặn / Lưu không disabled", async () =>
        {
            await Expect(FieldError(dlg)).ToBeVisibleAsync();
            await Expect(Button(dlg, "Lưu")).ToBeDisabledAsync();
        });
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_065()
    {
        CaseId = "ST_M6_065";
        var o = await OrderAsync();
        var (wk, dlg, sent) = await IssueFormAsync(o);
        await dlg.GetByText("Cấp BTP", new() { Exact = true }).ClickAsync();
        await Button(dlg, "Lưu").ClickAsync();
        await SoftAsync("thiếu thông báo yêu cầu nhập số cấp", () => Expect(wk.GetByText(new Regex("Nhập số cấp cho ít nhất một loại")).First).ToBeVisibleAsync());
        await SoftAsync("thông báo sai ngữ cảnh BTP (ghi 'loại vải')", () => Expect(wk.GetByText("Nhập số cấp cho ít nhất một loại vải.")).ToHaveCountAsync(0, new() { Timeout = 1000 }));
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_066()
    {
        CaseId = "ST_M6_066";
        var o = await OrderAsync();
        var mats = new List<Mat>();
        var codes = new List<(Mat, decimal, decimal)>();
        for (var i = 0; i < 50; i++) codes.Add((await MaterialAsync("TRIM", "R"), 1, 1));
        var stock = await OrderAsync(codes.ToArray());
        var receipt = await Post(WK, "/warehouse-keeper/material-receipts", new
        {
            orderId = stock.Id, source = "CUSTOMER", receiptDate = Iso(), note = "ST_AUTO_",
            lines = stock.OmIds.Select(id => new { orderMaterialId = id, acceptedQty = 1 }),
        });
        var receiptId = receipt.GetProperty("materialReceiptId").GetInt32();
        await SeedCutting.AttachAsync(WK, "MaterialReceipt", receiptId, "DocumentPhoto");
        await ConfirmReceiptAsync(receiptId);
        var (wk, dlg, _) = await IssueFormAsync(stock);
        var add = Btn(dlg, "Thêm NVL");
        await SoftAsync("không thêm được 50 dòng", async () =>
        {
            for (var i = 0; i < 50; i++) await AddIssueLineAsync(wk, dlg, codes[i].Item1, "1");
        });
        await SoftAsync("đến dòng 50 nút 'Thêm NVL' không disabled", () => Expect(add).ToBeDisabledAsync());
        var status = await SaveIssueAsync(wk, dlg);
        if (status is >= 200 and < 300)
        {
            var code = (await IssuesOfAsync(stock.Code)).First();
            var detail = await OpenDocAsync(wk, Issues, code);
            await SoftAsync("sau F5 phiếu không đủ 50 dòng", () => Expect(detail.GetByText(new Regex(@"/ 50 dòng"))).ToBeVisibleAsync());
        }
        else await SoftAsync("không lưu được phiếu 50 dòng", () => Task.Run(() => status.Should().BeInRange(200, 299)));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_067()
    {
        CaseId = "ST_M6_067";
        var (m, o) = await StockAsync(100);
        var (wk, dlg, _) = await IssueFormAsync(o);
        await AddIssueLineAsync(wk, dlg, m, "1");
        await DateAsync(dlg.GetByLabel("Ngày cấp"), "31/12/2027");
        var status = await SaveIssueAsync(wk, dlg);
        if (status is >= 200 and < 300) await SoftAsync("lệch pha: BE nhận ngày cấp tương lai 31/12/2027", () => Task.Run(() => status.Should().BeGreaterThanOrEqualTo(400)));
        else await SoftAsync("không có toast lỗi rõ", () => Expect(Errors(wk).First).ToBeVisibleAsync());
        SoftVerify();
    }

    private async Task<(Mat, Doc)> PendingIssueAsync(decimal qty = 50.5m)
    {
        var (m, o) = await StockAsync(500);
        return (m, await IssueAsync(o, CuttingTeamId, (m, qty)));
    }

    private async Task<(IPage, ILocator)> ReceiveFormAsync(Doc issue, string role = TL)
    {
        var tl = await AsAsync(role);
        var dlg = await OpenDocAsync(tl, Issues, issue.Code);
        await Expect(Btn(dlg, "Xác nhận nhận")).ToBeVisibleAsync();
        return (tl, dlg);
    }

    private static async Task ReceiveAsync(IPage p, ILocator dlg)
    {
        await Btn(dlg, "Xác nhận nhận").ClickAsync();
        await ConfirmIfAskedAsync(p);
    }

    private static async Task RejectAsync(IPage p, ILocator dlg, string reason)
    {
        await Btn(dlg, "Từ chối").ClickAsync();
        var ask = p.GetByRole(AriaRole.Dialog).Filter(new() { Has = p.GetByLabel("Lý do", new() { Exact = true }) }).Last;
        await ask.GetByLabel("Lý do", new() { Exact = true }).FillAsync(reason);
        await Button(ask, "Xác nhận").ClickAsync();
    }

    [Fact]
    public async Task ST_M6_068()
    {
        CaseId = "ST_M6_068";
        var (m, issue) = await PendingIssueAsync();
        var (tl, dlg) = await ReceiveFormAsync(issue);
        await SoftAsync("Số thực nhận không giữ 50,5", () => Expect(dlg.GetByRole(AriaRole.Spinbutton).First).ToHaveValueAsync("50,5"));
        await ReceiveAsync(tl, dlg);
        await SoftAsync("thiếu toast 'Đã xác nhận nhận hàng.'", () => AssertToastAsync(tl, "Đã xác nhận nhận hàng."));
        await RowStatusAsync(tl, Issues, issue.Code, "Đã nhận");
        var wk = await AsAsync(WK);
        await RowStatusAsync(wk, Issues, issue.Code, "Đã nhận");
        await StockIsAsync(m, 449.5m);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_069()
    {
        CaseId = "ST_M6_069";
        var (_, issue) = await PendingIssueAsync();
        var (tl, dlg) = await ReceiveFormAsync(issue);
        var sent = TrackWrites(tl, "/material-issues");
        var box = dlg.GetByRole(AriaRole.Spinbutton).First;
        await TypeAsync(box, "48");
        // Đã đo: lỗi hiện ngay khi gõ và nút "Xác nhận nhận" bị khóa (không cần bấm)
        await SoftAsync("thiếu 'Số nhận khác số cấp, vui lòng nhập lý do.' / nút nhận không khóa", async () =>
        {
            await Expect(dlg.GetByText("Số nhận khác số cấp, vui lòng nhập lý do.")).ToBeVisibleAsync();
            await Expect(Btn(dlg, "Xác nhận nhận")).ToBeDisabledAsync();
        });
        await TypeAsync(box, "51");
        await SoftAsync("51 > số cấp 50,5 không báo lỗi / nút nhận không khóa", async () =>
        {
            await Expect(dlg.GetByText("Không được vượt quá 50,5.").First).ToBeVisibleAsync();
            await Expect(Btn(dlg, "Xác nhận nhận")).ToBeDisabledAsync();
        });
        await MustNotSendAsync(sent);
        var wk = await AsAsync(WK);
        await RowStatusAsync(wk, Issues, issue.Code, "Chờ tổ nhận");
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_070()
    {
        CaseId = "ST_M6_070";
        var (m, issue) = await PendingIssueAsync();
        var (tl, dlg) = await ReceiveFormAsync(issue);
        await TypeAsync(dlg.GetByRole(AriaRole.Spinbutton).First, "48");
        await dlg.GetByRole(AriaRole.Row).GetByRole(AriaRole.Textbox).First.FillAsync("ST_AUTO_ Thiếu 2,5m");
        await ReceiveAsync(tl, dlg);
        await SoftAsync("không có toast thành công", () => AssertToastAsync(tl, "Đã xác nhận nhận hàng."));
        await RowStatusAsync(tl, Issues, issue.Code, "Đã nhận");
        var again = await OpenDocAsync(tl, Issues, issue.Code);
        await SoftAsync("sau F5 không có số nhận 48 / lý do", async () =>
        {
            await Expect(again).ToContainTextAsync("48");
            await Expect(again).ToContainTextAsync("Thiếu 2,5m");
        });
        await StockIsAsync(m, 452);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_071()
    {
        CaseId = "ST_M6_071";
        var (m, issue) = await PendingIssueAsync();
        var (td, dlg) = await ReceiveFormAsync(issue, "TeamDeputyCutting");
        await RejectAsync(td, dlg, "ST_AUTO_ Sai màu");
        await SoftAsync("thiếu toast 'Đã từ chối phiếu cấp.'", () => AssertToastAsync(td, "Đã từ chối phiếu cấp."));
        await RowStatusAsync(td, Issues, issue.Code, "Bị từ chối");
        var wk = await AsAsync(WK);
        await RowStatusAsync(wk, Issues, issue.Code, "Bị từ chối");
        var available = await AvailableAsync(m);
        await SoftAsync($"khả dụng không được trả lại ({available})", () => Task.Run(() => available.Should().Be(500)));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_072()
    {
        CaseId = "ST_M6_072";
        var (_, issue) = await PendingIssueAsync();
        var other = await AsAsync("TeamLeader", Issues);
        await SearchRowAsync(other, issue.Code);
        await SoftAsync("danh sách tổ khác có phiếu của TC", () => Expect(other.GetByRole(AriaRole.Row).Filter(new() { HasText = issue.Code })).ToHaveCountAsync(0));
        var status = await ApiStatusAsync(other, $"/team-leader/material-issues/{issue.Id}");
        await SoftAsync($"truy cập trực tiếp chi tiết phiếu tổ khác trả {status}", () => Task.Run(() => status.Should().BeOneOf(403, 404)));
        SoftVerify();
    }

    private static async Task<int> ApiStatusAsync(IPage page, string path)
    {
        var token = await page.EvaluateAsync<string>("localStorage.getItem('nxmtd.accessToken')");
        var r = await page.Context.APIRequest.GetAsync($"{BaseUrl}/api/v1{path}",
            new() { Headers = new Dictionary<string, string> { ["Authorization"] = "Bearer " + token } });
        return r.Status;
    }

    [Fact]
    public async Task ST_M6_073()
    {
        CaseId = "ST_M6_073";
        var (m, issue) = await PendingIssueAsync();
        var (td, dlgTd) = await ReceiveFormAsync(issue, "TeamDeputyCutting");
        var (tl, dlg) = await ReceiveFormAsync(issue);
        await ReceiveAsync(tl, dlg);
        await AssertToastAsync(tl, "Đã xác nhận nhận hàng.");
        await SoftAsync("TD không nhận toast lỗi", async () =>
        {
            await RejectAsync(td, dlgTd, "ST_AUTO_ tu choi tre");
            await Expect(td.Locator(".ant-message-error").First).ToBeVisibleAsync();
        });
        await NoToastErrorAsync(td);
        await RowStatusAsync(td, Issues, issue.Code, "Đã nhận");
        await StockIsAsync(m, 449.5m);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_074()
    {
        CaseId = "ST_M6_074";
        var (m, o) = await StockAsync(100);
        Realtime = true;
        try
        {
            var tl = await AsAsync(TL, Issues);
            var wk = await AsAsync(WK, Issues);
            await Expect(tl.Locator(".app-page")).ToBeVisibleAsync();
            var issue = await IssueAsync(o, CuttingTeamId, (m, 10));
            var row = tl.GetByRole(AriaRole.Row).Filter(new() { HasText = issue.Code });
            await SoftAsync("phiếu không tự xuất hiện ở màn TL", () => Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 }));
            await GoAsync(wk, Issues);
            var wkRow = wk.GetByRole(AriaRole.Row).Filter(new() { HasText = issue.Code });
            await Expect(wkRow).ToBeVisibleAsync(new() { Timeout = 15000 });
            var detail = await Get(TL, $"/team-leader/material-issues/{issue.Id}");
            await Post(TL, $"/team-leader/material-issues/{issue.Id}/confirm", new
            {
                lines = detail.GetProperty("lines").EnumerateArray()
                    .Select(l => new { materialIssueLineId = l.GetProperty("materialIssueLineId").GetInt32(), confirmedQty = l.GetProperty("issuedQty").GetDecimal() }),
            });
            await SoftAsync("màn WK không tự đổi 'Đã nhận'", () => Expect(wkRow).ToContainTextAsync("Đã nhận", new() { Timeout = 15000 }));
            SoftVerify();
        }
        finally { Realtime = false; }
    }

    [Fact]
    public async Task ST_M6_075()
    {
        CaseId = "ST_M6_075";
        var (_, issue) = await PendingIssueAsync(1);
        var wk = await AsAsync(WK);
        await DownloadExcelAsync(wk, Issues, issue.Code, $"PhieuCap_{issue.Code}.xlsx");
        SoftVerify();
    }

    // ---------------------------------------------------------------- trả hàng về kho

    private async Task<(IPage, ILocator, SeedCutting.Cut, List<string>)> ReturnFormAsync()
    {
        var cut = await CutWithFabricAsync();
        var tl = await AsAsync(TL, Returns);
        await Btn(tl, "Lập phiếu trả").ClickAsync();
        var dlg = Dlg(tl);
        var combo = dlg.GetByRole(AriaRole.Combobox).First;
        await combo.ClickAsync();
        await combo.FillAsync(cut.WorkOrderCode);
        await Options(tl).Filter(new() { HasText = cut.WorkOrderCode }).First.ClickAsync();
        await Expect(dlg.GetByRole(AriaRole.Spinbutton).First).ToBeVisibleAsync();
        return (tl, dlg, cut, TrackWrites(tl, "/material-returns"));
    }

    private static async Task<ILocator> AskReturnAsync(IPage tl, ILocator dlg)
    {
        await Button(dlg, "Xác nhận").ClickAsync();
        var ask = tl.Locator(".ant-modal-confirm").Filter(new() { HasText = "Lập phiếu trả hàng về kho?" });
        await Expect(ask).ToBeVisibleAsync();
        return ask;
    }

    [Fact]
    public async Task ST_M6_077()
    {
        CaseId = "ST_M6_077";
        var scrap = await MaterialAsync("SCRAP", "SC");
        var (tl, dlg, cut, _) = await ReturnFormAsync();
        await SoftAsync("không điền sẵn 10,5", () => Expect(dlg.GetByRole(AriaRole.Spinbutton).First).ToHaveValueAsync("10,5"));
        await Btn(dlg, "Thêm phế phẩm").ClickAsync();
        var combo = dlg.GetByRole(AriaRole.Combobox, new() { Name = "Chọn NVL phế phẩm" });
        await combo.ClickAsync();
        await combo.FillAsync(scrap.Code);
        await Options(tl).Filter(new() { HasText = scrap.Code }).First.ClickAsync();
        await TypeAsync(dlg.GetByRole(AriaRole.Spinbutton, new() { Name = "Trả lần này" }).Last, "3");
        var ask = await AskReturnAsync(tl, dlg);
        await ask.Locator(".ant-modal-confirm-btns").GetByRole(AriaRole.Button).Last.ClickAsync();
        await SoftAsync("thiếu toast 'Đã lập phiếu trả, chờ Thủ kho nhận.'", () => AssertToastAsync(tl, "Đã lập phiếu trả, chờ Thủ kho nhận."));
        await GoAsync(tl, Returns);
        var row = await SearchRowAsync(tl, cut.WorkOrderCode);
        await SoftAsync("sau F5 phiếu không 'Chờ kho nhận'", () => Expect(row).ToContainTextAsync("Chờ kho nhận"));
        await SoftAsync("chi tiết không đủ 2 dòng đúng số", async () =>
        {
            await row.GetByRole(AriaRole.Button, new() { Name = "Xem" }).ClickAsync();
            var detail = Dlg(tl);
            await Expect(detail.GetByRole(AriaRole.Row).Filter(new() { HasText = "10,5" }).First).ToBeVisibleAsync();
            await Expect(detail.GetByRole(AriaRole.Row).Filter(new() { HasText = scrap.Code })).ToContainTextAsync("3");
        });
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_078()
    {
        CaseId = "ST_M6_078";
        var (tl, dlg, _, sent) = await ReturnFormAsync();
        foreach (var box in await dlg.GetByRole(AriaRole.Spinbutton).AllAsync()) await TypeAsync(box, "");
        await SoftAsync("hộp 'Lập phiếu trả hàng về kho?' không hiện trước", async () =>
        {
            var ask = await AskReturnAsync(tl, dlg);
            await ask.Locator(".ant-modal-confirm-btns").GetByRole(AriaRole.Button).Last.ClickAsync();
        });
        await SoftAsync("thiếu warning 'Nhập số lượng trả ít nhất một dòng.'", () => AssertToastAsync(tl, "Nhập số lượng trả ít nhất một dòng."));
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_079()
    {
        CaseId = "ST_M6_079";
        var (_, dlg, _, sent) = await ReturnFormAsync();
        var box = dlg.GetByRole(AriaRole.Spinbutton).First;
        foreach (var bad in new[] { "11", "1,2345" })
        {
            await TypeAsync(box, bad);
            await SoftAsync($"trả {bad} không bị chặn", async () =>
            {
                if (await box.InputValueAsync() != bad) return;
                await Expect(FieldError(dlg)).ToBeVisibleAsync(new() { Timeout = 4000 });
            });
        }
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_080()
    {
        CaseId = "ST_M6_080";
        var (tl, dlg, _, sent) = await ReturnFormAsync();
        await Btn(dlg, "Thêm phế phẩm").ClickAsync();
        await SoftAsync("thiếu 'Vui lòng nhập thông tin này.'", async () =>
        {
            var ask = await AskReturnAsync(tl, dlg);
            await ask.Locator(".ant-modal-confirm-btns").GetByRole(AriaRole.Button).Last.ClickAsync();
            await Expect(dlg.GetByText("Vui lòng nhập thông tin này.").First).ToBeVisibleAsync();
        });
        await MustNotSendAsync(sent);
        SoftVerify();
    }

    private async Task<(SeedCutting.Cut, Doc)> PendingReturnAsync()
    {
        var cut = await CutWithFabricAsync();
        return (cut, await ReturnAsync(cut));
    }

    [Fact]
    public async Task ST_M6_081()
    {
        CaseId = "ST_M6_081";
        var (_, ret) = await PendingReturnAsync();
        var tl = await AsAsync(TL);
        var dlg = await OpenDocAsync(tl, Returns, ret.Code);
        await Btn(dlg, "Rút phiếu").ClickAsync();
        await ConfirmIfAskedAsync(tl);
        await SoftAsync("thiếu toast 'Đã rút phiếu trả.'", () => AssertToastAsync(tl, "Đã rút phiếu trả."));
        await RowStatusAsync(tl, Returns, ret.Code, "Đã rút");
        var wk = await AsAsync(WK);
        var detail = await OpenDocAsync(wk, Returns, ret.Code);
        await SoftAsync("WK vẫn có nút 'Nhận vào kho'", () => Expect(Btn(detail, "Nhận vào kho")).ToHaveCountAsync(0));
        SoftVerify();
    }

    private async Task<(IPage, ILocator, SeedCutting.Cut, Doc)> ReceiveReturnFormAsync()
    {
        var (cut, ret) = await PendingReturnAsync();
        var wk = await AsAsync(WK);
        var dlg = await OpenDocAsync(wk, Returns, ret.Code);
        await Expect(Btn(dlg, "Nhận vào kho")).ToBeVisibleAsync();
        return (wk, dlg, cut, ret);
    }

    private static async Task<decimal> OnHandByIdAsync(int materialId)
    {
        var data = await Get(WK, "/warehouse-keeper/inventories?warehouseType=MATERIAL&page=1&pageSize=100&keyword=ST_AUTO_V-KATE");
        return data.GetProperty("items").EnumerateArray().First(x => x.GetProperty("materialId").GetInt32() == materialId).GetProperty("onHandQty").GetDecimal();
    }

    private async Task ReturnStockAsync(SeedCutting.Cut cut, decimal before, decimal delta)
    {
        var after = await OnHandByIdAsync(cut.FabricIds[0]);
        await SoftAsync($"tồn vải đổi {after - before}, kỳ vọng {delta}", () => Task.Run(() => (after - before).Should().Be(delta)));
    }

    [Fact]
    public async Task ST_M6_082()
    {
        CaseId = "ST_M6_082";
        var (wk, dlg, cut, ret) = await ReceiveReturnFormAsync();
        var before = await OnHandByIdAsync(cut.FabricIds[0]);
        await Btn(dlg, "Nhận vào kho").ClickAsync();
        await ConfirmIfAskedAsync(wk);
        await SoftAsync("thiếu toast 'Đã nhận hàng trả vào kho.'", () => AssertToastAsync(wk, "Đã nhận hàng trả vào kho."));
        await RowStatusAsync(wk, Returns, ret.Code, "Kho đã nhận");
        var tl = await AsAsync(TL);
        await RowStatusAsync(tl, Returns, ret.Code, "Kho đã nhận");
        await ReturnStockAsync(cut, before, 10.5m);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_083()
    {
        CaseId = "ST_M6_083";
        var (wk, dlg, _, ret) = await ReceiveReturnFormAsync();
        var sent = TrackWrites(wk, "/material-returns");
        var box = dlg.GetByRole(AriaRole.Spinbutton).First;
        await TypeAsync(box, "9");
        // Đã đo: lỗi hiện ngay khi gõ và nút "Nhận vào kho" bị khóa (không cần bấm)
        await SoftAsync("thiếu 'Số đếm khác số trả, vui lòng nhập lý do.' / nút nhận không khóa", async () =>
        {
            await Expect(dlg.GetByText("Số đếm khác số trả, vui lòng nhập lý do.")).ToBeVisibleAsync();
            await Expect(Btn(dlg, "Nhận vào kho")).ToBeDisabledAsync();
        });
        await TypeAsync(box, "12");
        await SoftAsync("12 > số trả 10,5 không báo lỗi / nút nhận không khóa", async () =>
        {
            await Expect(dlg.GetByText("Không được vượt quá 10,5.").First).ToBeVisibleAsync();
            await Expect(Btn(dlg, "Nhận vào kho")).ToBeDisabledAsync();
        });
        await MustNotSendAsync(sent);
        await RowStatusAsync(wk, Returns, ret.Code, "Chờ kho nhận");
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_084()
    {
        CaseId = "ST_M6_084";
        var (wk, dlg, cut, ret) = await ReceiveReturnFormAsync();
        var before = await OnHandByIdAsync(cut.FabricIds[0]);
        await RejectAsync(wk, dlg, "ST_AUTO_ Sai lệnh cắt");
        await SoftAsync("thiếu toast 'Đã từ chối phiếu trả.'", () => AssertToastAsync(wk, "Đã từ chối phiếu trả."));
        var tl = await AsAsync(TL);
        await RowStatusAsync(tl, Returns, ret.Code, "Bị từ chối");
        await ReturnStockAsync(cut, before, 0);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_085()
    {
        CaseId = "ST_M6_085";
        var (wk, dlg, cut, ret) = await ReceiveReturnFormAsync();
        var before = await OnHandByIdAsync(cut.FabricIds[0]);
        await Post(TL, $"/team-leader/material-returns/{ret.Id}/cancel");
        await SoftAsync("WK không nhận toast lỗi", async () =>
        {
            await Btn(dlg, "Nhận vào kho").ClickAsync(new() { Timeout = 4000 });
            await ConfirmIfAskedAsync(wk);
            await Expect(wk.Locator(".ant-message-error").First).ToBeVisibleAsync();
        });
        await NoToastErrorAsync(wk);
        await RowStatusAsync(wk, Returns, ret.Code, "Đã rút");
        await ReturnStockAsync(cut, before, 0);
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_087()
    {
        CaseId = "ST_M6_087";
        var cut = await CutWithFabricAsync();
        Realtime = true;
        try
        {
            var wk = await AsAsync(WK, Returns);
            await Expect(wk.Locator(".app-page")).ToBeVisibleAsync();
            var ret = await ReturnAsync(cut);
            var row = wk.GetByRole(AriaRole.Row).Filter(new() { HasText = ret.Code });
            await SoftAsync("phiếu trả không tự hiện ở màn WK", () => Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 }));
            await wk.ReloadAsync();
            await SoftAsync("sau F5 không thấy phiếu", () => Expect(row).ToBeVisibleAsync(new() { Timeout = 15000 }));
            SoftVerify();
        }
        finally { Realtime = false; }
    }

    // ---------------------------------------------------------------- phiên đăng nhập

    /// <summary>Phiên đăng nhập riêng cho ca đăng xuất / mất token, không đụng phiên đã cache.</summary>
    private async Task<IPage> OwnSessionAsync(string role)
    {
        var page = await NewAnonymousPageAsync();
        var (u, p) = GetAccount(role);
        await LoginUiAsync(page, u, p);
        return page;
    }

    [Fact]
    public async Task ST_M6_088()
    {
        CaseId = "ST_M6_088";
        var wk = await OwnSessionAsync(WK);
        await GoAsync(wk, Receipts);
        await wk.GetByRole(AriaRole.Banner).GetByText("Thủ kho", new() { Exact = true }).ClickAsync();
        await wk.GetByRole(AriaRole.Menuitem, new() { NameRegex = new Regex("Đăng xuất") }).ClickAsync();
        await ConfirmIfAskedAsync(wk);
        await wk.WaitForURLAsync(u => u.Contains("/login"));
        var leaked = new List<string>();
        wk.Response += (_, r) => { if (r.Ok && r.Url.Contains("/material-receipts")) leaked.Add(r.Url); };
        await wk.GoBackAsync();
        await SoftAsync("Back không đưa về trang đăng nhập", () => wk.WaitForURLAsync(u => u.Contains("/login"), new() { Timeout = 5000 }));
        await SoftAsync("vẫn hiện bảng phiếu", () => Expect(wk.GetByRole(AriaRole.Row)).ToHaveCountAsync(0));
        await SoftAsync("API trả dữ liệu sau đăng xuất", () => Task.Run(() => leaked.Should().BeEmpty()));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_089()
    {
        CaseId = "ST_M6_089";
        var p = await NewAnonymousPageAsync();
        var leaked = new List<string>();
        p.Response += (_, r) => { if (r.Ok && r.Url.Contains("incoming-materials") && r.Url.Contains("/api/")) leaked.Add(r.Url); };
        await p.GotoAsync(Incoming);
        await SoftAsync("không chuyển tới trang đăng nhập", () => p.WaitForURLAsync(u => u.Contains("/login")));
        await SoftAsync("không có form đăng nhập", () => Expect(p.GetByLabel("Tên đăng nhập")).ToBeVisibleAsync());
        await SoftAsync("có dữ liệu trả về", () => Task.Run(() => leaked.Should().BeEmpty()));
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_090()
    {
        CaseId = "ST_M6_090";
        var o = await OrderAsync((await MaterialAsync(), 20, 20));
        var wk = await OwnSessionAsync(WK);
        await GoAsync(wk, Receipts);
        await Add(wk).ClickAsync();
        var dlg = Dlg(wk);
        await ChooseAsync(wk, Combo(dlg, "Đơn hàng"), o.Code);
        await Expect(dlg.GetByRole(AriaRole.Spinbutton).First).ToBeVisibleAsync();
        await wk.Context.ClearCookiesAsync();
        await wk.EvaluateAsync("localStorage.clear(); sessionStorage.clear();");
        await Button(dlg, "Lưu").ClickAsync();
        await SoftAsync("không về đăng nhập / không báo hết phiên", () => Expect(wk.GetByLabel("Tên đăng nhập").Or(wk.GetByText(new Regex("hết phiên|đăng nhập lại", RegexOptions.IgnoreCase))).First).ToBeVisibleAsync());
        await SoftAsync("có phiếu nửa vời", async () => (await ReceiptsOfAsync(o.Code)).Should().BeEmpty());
        SoftVerify();
    }

    [Fact]
    public async Task ST_M6_091()
    {
        CaseId = "ST_M6_091";
        var m = await MaterialAsync();
        var o = await OrderAsync((m, 1234.5m, 1234.5m));
        var r = await ReceiptAsync(o, 1234.5m);
        foreach (var (role, url, code, status) in new[] { (WK, Receipts, r.Code, "Chờ xác nhận"), ("Manager", Receipts, r.Code, "Chờ xác nhận") })
        {
            var page = await OwnSessionAsync(role);
            var dlg = await OpenDocAsync(page, url, code);
            await SoftAsync($"{role}: số lượng không hiện '1.234,5'", () => Expect(dlg.GetByText("1.234,5").First).ToBeVisibleAsync());
            await SoftAsync($"{role}: ngày không đúng dd/mm/yyyy", () => Expect(dlg.GetByText(Vn()).First).ToBeVisibleAsync());
            await SoftAsync($"{role}: trạng thái không đúng '{status}'", () => Expect(dlg.GetByText(status).First).ToBeVisibleAsync());
        }
        await ConfirmReceiptAsync(r.Id);
        var issue = await IssueAsync(o, CuttingTeamId, (m, 1234.5m));
        var tl = await OwnSessionAsync(TL);
        await GoAsync(tl, Issues);
        var row = await SearchRowAsync(tl, issue.Code);
        await SoftAsync("TL: danh sách cấp sai ngày / trạng thái", async () =>
        {
            await Expect(row).ToContainTextAsync(Vn());
            await Expect(row).ToContainTextAsync("Chờ tổ nhận");
        });
        SoftVerify();
    }
}
