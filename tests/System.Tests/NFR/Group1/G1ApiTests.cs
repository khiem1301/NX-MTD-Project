using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using ClosedXML.Excel;
using NBomber.CSharp;
using NBomber.Contracts;

namespace System.Tests.NFR.Group1;

/// <summary>TC-PERF-002/003/005..015: tải API (NBomber) và đo tuần tự. Chỉ chạy trên localhost.</summary>
[Collection("NFR_G1")]
public sealed class G1ApiTests : G1Base
{
    private static readonly TimeSpan D60 = TimeSpan.FromSeconds(60), W10 = TimeSpan.FromSeconds(10);

    private static string? ItemsOk(byte[] b, int min = 0, int max = int.MaxValue)
    {
        var d = Data(b);
        if (d is null) return "thiếu data";
        var n = Items(d).Count;
        return n < min || n > max ? $"số dòng {n} ngoài [{min},{max}]" : null;
    }

    private static string Cut(string s, int n) => s.Length <= n ? s : s[..n];

    private static string? DataOk(byte[] b) => Data(b) is null ? "thiếu data" : null;

    // ------------------------------------------------------------------ 002
    [Fact]
    public async Task NFR_G1_002_Upload5Mb()
    {
        const string tc = "TC-PERF-002";
        var admin = await Tok("Admin");
        var month = await FirstMonthOk("Admin", "admin/cost-summary?periodMonth={m}", Months) ?? throw new InvalidOperationException("THIẾU SEED: không có kỳ kế toán");
        using var costReq = await Req("Admin", HttpMethod.Get, $"admin/cost-summary?periodMonth={month}");
        var periodId = Data((await One(costReq)).Body)!["periodId"]!.GetValue<int>();
        var png = Png(5 * 1024 * 1024);
        var created = new ConcurrentBag<long>();
        RegisterCleanup("xóa tệp đính kèm 5MB", async () =>
        {
            foreach (var id in created) { using var d = await Req("Admin", HttpMethod.Delete, $"common/attachments/{id}"); await One(d); }
        });

        HttpContent Form()
        {
            var f = new MultipartFormDataContent { { new StringContent("ACCOUNTING_PERIOD"), "ownerType" }, { new StringContent(periodId.ToString()), "ownerId" }, { new StringContent("PHOTO"), "purpose" } };
            var file = new ByteArrayContent(png);
            file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            f.Add(file, "file", "nfr_auto_5mb.png");
            return f;
        }

        // đọc lại được
        using var first = await Req("Admin", HttpMethod.Post, "common/attachments", Form());
        var (st, body, _, _) = await One(first);
        var readBack = "";
        if (st is >= 200 and < 300 && Data(body)?["attachmentId"] is { } idn)
        {
            var id = idn.GetValue<long>();
            created.Add(id);
            using var get = await Req("Admin", HttpMethod.Get, $"common/attachments/{id}/content");
            var (gs, gb, _, _) = await One(get);
            readBack = gs == 200 && gb.Length == png.Length ? "đọc lại đủ 5MB" : $"đọc lại lỗi (HTTP {gs}, {gb.Length}B)";
        }
        else readBack = $"upload thử HTTP {st}: {Cut(System.Text.Encoding.UTF8.GetString(body), 120)}";

        ScenarioProps Up(string name, int copies) =>
            Scenario.Create(name, async ctx =>
            {
                var w = Stopwatch.StartNew();
                try
                {
                    using var req = new HttpRequestMessage(HttpMethod.Post, Api1("common/attachments")) { Content = Form() };
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
                    using var res = await Perf.SendAsync(req);
                    var bytes = await res.Content.ReadAsByteArrayAsync();
                    var ms = w.Elapsed.TotalMilliseconds;
                    var code = ((int)res.StatusCode).ToString();
                    if (!res.IsSuccessStatusCode) return Response.Fail(statusCode: code, message: "HTTP " + code, customLatencyMs: ms);
                    if (Data(bytes)?["attachmentId"] is { } i)
                    {
                        using var del = new HttpRequestMessage(HttpMethod.Delete, Api1($"common/attachments/{i.GetValue<long>()}"));
                        del.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
                        using var dres = await Perf.SendAsync(del);
                        if (!dres.IsSuccessStatusCode) created.Add(i.GetValue<long>());
                    }
                    return (IResponse)Response.Ok(statusCode: code, sizeBytes: png.Length, customLatencyMs: ms);
                }
                catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { return Response.Fail(statusCode: "0", message: e.GetType().Name); }
            }).WithLoadSimulations(Simulation.KeepConstant(copies, D60));

        var n1 = Run(CaseId(tc) + "_1vu", Up("up_1vu", 1));
        var s1 = StatOf(n1, "up_1vu");
        var n3 = Run(CaseId(tc) + "_3vu", Up("up_3vu", 3));
        var s3 = StatOf(n3, "up_3vu");
        Metric(tc, 3, n3, s3, "upload 5MB, 3 VU");
        var maxAll = Math.Max(s1.Max, s3.Max);
        var pass = maxAll < 10_000 && s1.Fail + s3.Fail == 0 && readBack.StartsWith("đọc lại đủ");
        Finish(tc, $"1 VU: p95 = {s1.P95:0} ms, max = {s1.Max:0} ms | 3 VU: p95 = {s3.P95:0} ms, max = {s3.Max:0} ms, err = {s3.ErrPct:0.##}%", pass,
            $"1VU: {s1.Line}. 3VU: {s3.Line}. {readBack}. Tệp PNG hợp lệ đệm đủ 5MiB (endpoint chỉ nhận ảnh JPG/PNG/WEBP, không nhận PDF/XLSX). Lỗi top: {(s1.TopError + " " + s3.TopError).Trim()}", "Upload 5MB vượt ngưỡng 10 s hoặc lỗi");
        Assert.True(pass, $"1VU {s1.Line} | 3VU {s3.Line} | {readBack}");
    }

    // ------------------------------------------------------------------ 003 / 015 tải hỗn hợp
    private static async Task<Func<long, (HttpRequestMessage, string)>> MixAsync()
    {
        var worker = await Tok("Worker");
        var admin = await Tok("Admin");
        return i => (i % 10) switch
        {
            < 4 => (new HttpRequestMessage(HttpMethod.Get, Api1("worker/home")), worker),
            < 7 => (new HttpRequestMessage(HttpMethod.Get, Api1("common/my-estimated-pay")), worker),
            _ => (new HttpRequestMessage(HttpMethod.Get, Api1("admin/employees?page=1&pageSize=20")), admin),
        };
    }

    [Fact]
    public async Task NFR_G1_003_Load20Users()
    {
        const string tc = "TC-PERF-003";
        var mix = await MixAsync();
        using var probe = new ServerProbe();
        var n = Run(CaseId(tc), HttpMix("mix20", 20, TimeSpan.FromSeconds(30), W10, mix));
        var s = StatOf(n, "mix20");
        Metric(tc, 20, n, s);
        var pass = s.P95 < 800 && s.ErrPct < 1;
        Finish(tc, $"20 VUs: p95 = {s.P95:0} ms (p50 = {s.P50:0} ms), err = {s.ErrPct:0.##}%", pass,
            $"{s.Line}. Tỉ lệ 40% worker/home, 30% my-estimated-pay, 30% admin/employees. {probe.Summary()}. Lỗi top: {s.TopError}", "p95 vượt 800 ms hoặc lỗi ≥ 1% ở 20 VUs");
        Assert.True(pass, s.Line);
    }

    [Fact]
    public async Task NFR_G1_015_Spike50Users()
    {
        const string tc = "TC-PERF-015";
        var mix = await MixAsync();
        using var probe = new ServerProbe();
        var a = Run(CaseId(tc) + "_p1", HttpMix("p1_20vu", 20, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(5), mix));
        var b = Run(CaseId(tc) + "_p2", HttpMix("p2_50vu", 50, TimeSpan.FromSeconds(30), TimeSpan.Zero, mix));
        var c = Run(CaseId(tc) + "_p3", HttpMix("p3_5vu", 5, TimeSpan.FromSeconds(10), TimeSpan.Zero, mix));
        var sa = StatOf(a, "p1_20vu"); var sb = StatOf(b, "p2_50vu"); var sc = StatOf(c, "p3_5vu");
        Metric(tc, 50, b, sb, $"đột biến 50 VUs; hồi phục p95={sc.P95:0}ms");
        var pass = sb.P95 < 2000 && sb.ErrPct < 1 && sc.P95 < 800;
        Finish(tc, $"50 VUs: p95 = {sb.P95:0} ms, err = {sb.ErrPct:0.##}%; hồi phục 5 VUs: p95 = {sc.P95:0} ms", pass,
            $"20VU: {sa.Line}. 50VU: {sb.Line}. 5VU hồi phục: {sc.Line}. {probe.Summary()}. Lỗi top: {sb.TopError}", "Spike 50 VUs vượt SLA hoặc không hồi phục");
        Assert.True(pass, $"50VU {sb.Line} | hồi phục {sc.Line}");
    }

    // ------------------------------------------------------------------ 005
    [Fact]
    public async Task NFR_G1_005_DashboardApi()
    {
        const string tc = "TC-PERF-005";
        var n = Run(CaseId(tc),
            Http("admin_home", 5, D60, W10, () => new(HttpMethod.Get, Api1("admin/home")), await Tok("Admin"), DataOk),
            Http("worker_home", 5, D60, W10, () => new(HttpMethod.Get, Api1("worker/home")), await Tok("Worker"), DataOk));
        var a = StatOf(n, "admin_home"); var w = StatOf(n, "worker_home");
        Metric(tc, 5, n, a, $"worker/home: {w.Line}");
        var pass = a.P95 < 400 && w.P95 < 400 && a.Fail + w.Fail == 0;
        Finish(tc, $"admin/home p95 = {a.P95:0} ms (p50 = {a.P50:0} ms); worker/home p95 = {w.P95:0} ms (p50 = {w.P50:0} ms)", pass,
            $"admin/home: {a.Line}. worker/home: {w.Line}.", "Dashboard p95 vượt 400 ms");
        Assert.True(pass, $"admin {a.Line} | worker {w.Line}");
    }

    // ------------------------------------------------------------------ 006
    [Fact]
    public async Task NFR_G1_006_EmployeeSearchMaxPage()
    {
        const string tc = "TC-PERF-006";
        var vol = await Volume("Admin", "admin/employees?page=1&pageSize=20", "nhân viên");
        var n = Run(CaseId(tc), Http("emp100", 5, D60, TimeSpan.Zero, () => new(HttpMethod.Get, Api1("admin/employees?page=1&pageSize=100&keyword=a")), await Tok("Admin"), b => ItemsOk(b, 1, 100)));
        var s = StatOf(n, "emp100");
        Metric(tc, 5, n, s);
        using var over = await Req("Admin", HttpMethod.Get, "admin/employees?page=1&pageSize=101&keyword=a");
        var (st, body, _, _) = await One(over);
        var cap = st == 400 ? "pageSize=101 bị chặn (HTTP 400)" : st == 200 && Items(Data(body)!).Count <= 100 ? "pageSize=101 bị ép về ≤ 100" : $"pageSize=101 KHÔNG bị chặn (HTTP {st}, {(st == 200 ? Items(Data(body)!).Count : 0)} dòng)";
        var capOk = st == 400 || (st == 200 && Items(Data(body)!).Count <= 100);
        var pass = s.P95 < 500 && s.Fail == 0 && capOk;
        Finish(tc, $"p95 = {s.P95:0} ms (p50 = {s.P50:0} ms), err = {s.ErrPct:0.##}%; {cap}", pass, $"{s.Line}. {cap}. Dữ liệu: {vol}.", "Tìm kiếm NV pageSize=100 vượt 500 ms hoặc không chặn pageSize>100");
        Assert.True(pass, $"{s.Line} | {cap}");
    }

    // ------------------------------------------------------------------ 007
    [Fact]
    public async Task NFR_G1_007_PayrollTimesheetList()
    {
        const string tc = "TC-PERF-007";
        var pm = await FirstMonthOk("Accountant", "accountant/payrolls?periodMonth={m}&page=1&pageSize=20", "2026-10", "2026-09", "2026-11") ?? "2026-10";
        var vol = await Volume("Accountant", "accountant/attendance/timesheets?fromDate=2026-11-01&toDate=2026-11-30&page=1&pageSize=100", "dòng bảng công 11/2026");
        var tok = await Tok("Accountant");
        var n = Run(CaseId(tc),
            Http("payrolls", 5, D60, TimeSpan.Zero, () => new(HttpMethod.Get, Api1($"accountant/payrolls?periodMonth={pm}&page=1&pageSize=20")), tok, DataOk),
            Http("timesheets", 5, D60, TimeSpan.Zero, () => new(HttpMethod.Get, Api1("accountant/attendance/timesheets?fromDate=2026-11-01&toDate=2026-11-30&page=1&pageSize=100")), tok, DataOk));
        var p = StatOf(n, "payrolls"); var t = StatOf(n, "timesheets");
        Metric(tc, 5, n, t, $"payrolls: {p.Line}");
        var pass = p.P95 < 500 && t.P95 < 500 && p.Fail + t.Fail == 0;
        Finish(tc, $"payrolls p95 = {p.P95:0} ms; timesheets p95 = {t.P95:0} ms (p50 = {t.P50:0} ms)", pass,
            $"payrolls (kỳ {pm}; API bắt buộc periodMonth): {p.Line}. timesheets 11/2026: {t.Line}. Dữ liệu: {vol}.", "Danh sách lương/bảng công vượt 500 ms");
        Assert.True(pass, $"payrolls {p.Line} | timesheets {t.Line}");
    }

    // ------------------------------------------------------------------ 008
    [Fact]
    public async Task NFR_G1_008_SummaryReports()
    {
        const string tc = "TC-PERF-008";
        var cm = await FirstMonthOk("Admin", "admin/cost-summary?periodMonth={m}", Months) ?? "2026-11";
        var n = Run(CaseId(tc),
            Http("ts_summary", 3, D60, W10, () => new(HttpMethod.Get, Api1("accountant/attendance/timesheets/summary?fromDate=2026-11-01&toDate=2026-11-30")), await Tok("Accountant"), DataOk),
            Http("cost_summary", 3, D60, W10, () => new(HttpMethod.Get, Api1($"admin/cost-summary?periodMonth={cm}")), await Tok("Admin"), DataOk));
        var a = StatOf(n, "ts_summary"); var c = StatOf(n, "cost_summary");
        Metric(tc, 3, n, c, $"timesheets/summary: {a.Line}");
        var pass = a.P95 < 1000 && c.P95 < 1000 && a.Fail + c.Fail == 0;
        Finish(tc, $"timesheets/summary p95 = {a.P95:0} ms; cost-summary p95 = {c.P95:0} ms", pass,
            $"timesheets/summary: {a.Line}. cost-summary (kỳ {cm}; 2026-11 chưa có dữ liệu chi phí): {c.Line}.", "Báo cáo tổng hợp vượt 1.000 ms");
        Assert.True(pass, $"summary {a.Line} | cost {c.Line}");
    }

    // ------------------------------------------------------------------ 009
    [Fact]
    public async Task NFR_G1_009_RevenueAndNxt()
    {
        const string tc = "TC-PERF-009";
        using var o = await Req("Admin", HttpMethod.Get, "admin/customer-orders?page=1&pageSize=1");
        var orderId = Items(Data((await One(o)).Body)!)[0]!["orderId"]!.GetValue<int>();
        var matVol = await Volume("Admin", "admin/materials?page=1&pageSize=20", "NVL");
        var tok = await Tok("Admin");
        var nxt = $"admin/inventories/nxt-report?warehouseType=MATERIAL&orderId={orderId}&fromDate=2026-01-01&toDate=2026-12-31&page=1&pageSize=50";
        var n = Run(CaseId(tc),
            Http("revenue", 3, D60, W10, () => new(HttpMethod.Get, Api1("admin/revenue?periodMonth=2026-11&page=1&pageSize=50")), tok, DataOk),
            Http("nxt", 3, D60, W10, () => new(HttpMethod.Get, Api1(nxt)), tok, DataOk));
        var r = StatOf(n, "revenue"); var x = StatOf(n, "nxt");
        Metric(tc, 3, n, x, $"revenue: {r.Line}");
        var pass = r.P95 < 1000 && x.P95 < 1000 && r.Fail + x.Fail == 0;
        Finish(tc, $"revenue p95 = {r.P95:0} ms; nxt-report p95 = {x.P95:0} ms", pass,
            $"revenue: {r.Line}. nxt-report (orderId động={orderId}, MATERIAL, cả năm 2026): {x.Line}. Dữ liệu: {matVol}.", "Báo cáo doanh thu/NXT vượt 1.000 ms");
        Assert.True(pass, $"revenue {r.Line} | nxt {x.Line}");
    }

    // ------------------------------------------------------------------ 010
    [Fact]
    public async Task NFR_G1_010_BreakEvenCalculate()
    {
        const string tc = "TC-PERF-010";
        string? month = null;
        foreach (var m in new[] { "2026-11", "2026-10", "2026-09" })
        {
            using var r = await Req("Admin", HttpMethod.Post, "admin/break-even/calculate", Json(new { periodMonth = m }));
            if ((await One(r)).Status == 200) { month = m; break; }
        }
        if (month is null)
        {
            Finish(tc, "Không đo được: không có kỳ đủ điều kiện tính hòa vốn", false, "POST calculate trả 409 BREAK_EVEN_NOT_READY ở 2026-09/10/11 (cần bảng lương đã duyệt + chi phí tháng).", "");
            Assert.Fail("Không có kỳ đủ điều kiện");
        }
        var tok = await Tok("Admin");
        ScenarioProps Calc(string name, int vu) => Http(name, vu, D60, TimeSpan.Zero, () => new(HttpMethod.Post, Api1("admin/break-even/calculate")) { Content = Json(new { periodMonth = month }) }, tok);
        using var probe1 = new ServerProbe();
        var n1 = Run(CaseId(tc) + "_1vu", Calc("calc_1vu", 1));
        var sum1 = probe1.Summary();
        var s1 = StatOf(n1, "calc_1vu");
        Metric(tc, 1, n1, s1, "batch 1 VU lặp lại");
        var pass = s1.P95 < 3000 && s1.Fail == 0;
        Finish(tc, $"1 VU lặp lại 60 s ({s1.Ok} lần): p95 = {s1.P95:0} ms (p50 = {s1.P50:0} ms), err = {s1.ErrPct:0.##}%", pass,
            $"Kỳ {month} (2026-11 chưa đủ điều kiện). Đo batch 1 VU lặp lại để không chạm khóa chống tính trùng cùng tháng (lượt chạy trước với 3 VUs song song cùng tháng nhận 25,6% HTTP 409, không đo lại). {s1.Line} [{sum1}]. Lỗi top: {s1.TopError}", "Tính hòa vốn vượt 3 s hoặc lỗi");
        Assert.True(pass, s1.Line);
    }

    // ------------------------------------------------------------------ tuần tự
    private static async Task<List<(NfrSample Sample, byte[] Body, string? Type)>> Seq(int times, Func<Task<HttpRequestMessage>> make)
    {
        var list = new List<(NfrSample, byte[], string?)>();
        for (var i = 0; i < times; i++)
        {
            using var req = await make();
            try
            {
                var (st, body, ms, ct) = await One(req);
                list.Add((new NfrSample(ms, st is >= 200 and < 300, st), body, ct));
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
            {
                list.Add((new NfrSample(Perf.Timeout.TotalMilliseconds, false, 0), [], null));
            }
        }
        return list;
    }

    private static (double P50, double P95, double Max, int Fail) Sum(IEnumerable<NfrSample> s)
    {
        var l = s.Select(x => x.LatencyMs).Order().ToArray();
        double P(double p) => l.Length == 0 ? 0 : l[Math.Max(0, (int)Math.Ceiling(p * l.Length) - 1)];
        return (P(0.5), P(0.95), l.LastOrDefault(), s.Count(x => !x.Ok));
    }

    private static string Seq3(string name, (double P50, double P95, double Max, int Fail) t) =>
        $"{name}: p50={t.P50:0}ms p95={t.P95:0}ms max={t.Max:0}ms lỗi={t.Fail}/10";

    private static byte[] AttendanceXlsx(int rows)
    {
        var data = new object[rows][];
        for (var i = 0; i < rows; i++)
            data[i] = [(i % 200) + 1, new DateTime(2026, 11, 1).AddDays((i / 200) % 30), new TimeSpan(7, 30 + i % 20, 0), new TimeSpan(17, i % 40, 0)];
        return Xlsx(["Mã chấm công", "Ngày", "Giờ vào", "Giờ ra"], data);
    }

    private static async Task<byte[]> MonthlyCostXlsx(int rows)
    {
        using var t = await Req("Accountant", HttpMethod.Get, "accountant/monthly-costs/template");
        var (st, bytes, _, _) = await One(t);
        string[] headers = ["Loại chi phí", "Kiểu", "Mã hàng", "Số tiền", "Số lượng", "Ghi chú"];
        object[] sample = ["Fuel", "FIXED", "", 1000000, "", "NFR_AUTO"];
        if (st == 200)
        {
            using var wb = new XLWorkbook(new MemoryStream(bytes));
            var ws = wb.Worksheets.First();
            var hr = ws.RowsUsed().FirstOrDefault(r => r.CellsUsed().Any(c => c.GetString().Contains("Số tiền", StringComparison.OrdinalIgnoreCase)));
            if (hr is not null)
            {
                headers = hr.CellsUsed().Select(c => c.GetString()).ToArray();
                var dr = ws.Row(hr.RowNumber() + 1);
                if (!dr.IsEmpty()) sample = Enumerable.Range(1, headers.Length).Select(i => (object)dr.Cell(i).GetString()).ToArray();
            }
        }
        return Xlsx(headers, Enumerable.Range(0, rows).Select(_ => sample).ToArray());
    }

    // ------------------------------------------------------------------ 011
    [Fact]
    public async Task NFR_G1_011_ImportPreview()
    {
        const string tc = "TC-PERF-011";
        var att = AttendanceXlsx(5000);
        var cost = await MonthlyCostXlsx(500);
        var attRes = await Seq(10, () => Req("Admin", HttpMethod.Post, "accountant/attendance/import/preview", Multipart(new ByteArrayContent(att), "nfr_auto_attendance.xlsx", XlsxType)));
        var costRes = await Seq(10, () => Req("Accountant", HttpMethod.Post, "accountant/monthly-costs/import/preview?periodMonth=2026-12", Multipart(new ByteArrayContent(cost), "nfr_auto_costs.xlsx", XlsxType)));
        var sa = Sum(attRes.Select(x => x.Sample)); var sc = Sum(costRes.Select(x => x.Sample));
        Nfr.WriteMetric(CaseId(tc), 1, TimeSpan.FromSeconds(1), attRes.Concat(costRes).Select(x => x.Sample).ToList(), "import preview");
        var aBody = System.Text.Encoding.UTF8.GetString(attRes[0].Body); var cBody = System.Text.Encoding.UTF8.GetString(costRes[0].Body);
        var pass = sa.Max < 5000 && sc.Max < 5000 && sa.Fail + sc.Fail == 0;
        Finish(tc, $"attendance: max = {sa.Max:0} ms (p95 = {sa.P95:0}); monthly-costs: max = {sc.Max:0} ms (p95 = {sc.P95:0})", pass,
            $"{Seq3($"attendance/import/preview (5.000 dòng, {att.Length / 1024} KB, role Admin vì API chỉ cho Admin)", sa)}. {Seq3($"monthly-costs/import/preview (500 dòng = tối đa parser cho phép, {cost.Length / 1024} KB, kỳ 2026-12)", sc)}. Phản hồi mẫu: att[{Cut(aBody, 160)}] cost[{Cut(cBody, 160)}]",
            "Import preview vượt 5 s hoặc lỗi");
        Assert.True(pass, $"{Seq3("att", sa)} | {Seq3("cost", sc)}");
    }

    // ------------------------------------------------------------------ 012
    [Fact]
    public async Task NFR_G1_012_ExportExcel()
    {
        const string tc = "TC-PERF-012";
        var pm = await FirstMonthOk("Admin", "admin/break-even?periodMonth={m}", Months) ?? "2026-10";
        (string Name, string Role, string Path)[] ep =
        [
            ("payrolls/export", "Accountant", $"accountant/payrolls/export?periodMonth={pm}"),
            ("cost-summary/export", "Admin", $"admin/cost-summary/export?periodMonth={pm}"),
            ("break-even/export", "Admin", $"admin/break-even/export?periodMonth={pm}"),
        ];
        var all = new List<NfrSample>();
        var lines = new List<string>(); var acts = new List<string>(); var pass = true;
        foreach (var (name, role, path) in ep)
        {
            var res = await Seq(10, () => Req(role, HttpMethod.Get, path));
            var s = Sum(res.Select(r => r.Sample));
            all.AddRange(res.Select(r => r.Sample));
            var typeOk = res.All(r => r.Type == "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
            var opens = false;
            try { using var wb = new XLWorkbook(new MemoryStream(res[0].Body)); opens = wb.Worksheets.Count > 0; } catch { }
            pass &= s.Max < 5000 && s.Fail == 0 && typeOk && opens;
            lines.Add($"{Seq3(name, s)} xlsx={(typeOk ? "đúng" : "SAI")} mở được={opens} {res[0].Body.Length / 1024}KB");
            acts.Add($"{name}: max = {s.Max:0} ms");
        }
        Nfr.WriteMetric(CaseId(tc), 1, TimeSpan.FromSeconds(1), all, "export");
        Finish(tc, string.Join("; ", acts), pass, $"Kỳ {pm}. " + string.Join(" | ", lines), "Export Excel vượt 5 s, lỗi hoặc file không hợp lệ");
        Assert.True(pass, string.Join(" | ", lines));
    }

    // ------------------------------------------------------------------ 013
    [Fact]
    public async Task NFR_G1_013_AgentPunchBatch()
    {
        const string tc = "TC-PERF-013";
        var key = Environment.GetEnvironmentVariable("NFR_AGENT_KEY");
        if (string.IsNullOrEmpty(key))
        {
            using var probe = new HttpRequestMessage(HttpMethod.Post, Api1("agent/attendance-sync/punches")) { Content = Json(new { punches = Array.Empty<object>() }) };
            probe.Headers.TryAddWithoutValidation("X-Agent-Key", "nfr-probe");
            var (st, body, _, _) = await One(probe);
            Finish(tc, "Blocked: chưa có khóa Agent", false, $"Server đích ({Nfr.BaseUrl}) không cung cấp khóa Agent cho runner (NFR_AGENT_KEY trống); probe với khóa giả → HTTP {st}: {Cut(System.Text.Encoding.UTF8.GetString(body), 110)}. Cần đặt user-secrets Attendance:AgentApiKey và biến NFR_AGENT_KEY rồi chạy lại.", "");
            PerfLog.Write(new PerfRow(tc, "Blocked: chưa có khóa Agent", "Blocked", $"Server đích ({Nfr.BaseUrl}) không cung cấp khóa Agent cho runner (NFR_AGENT_KEY trống); probe với khóa giả → HTTP {st}: {Cut(System.Text.Encoding.UTF8.GetString(body), 110)}. Cần khóa Attendance:AgentApiKey của server và biến NFR_AGENT_KEY rồi chạy lại.", ""));
            Assert.Fail("THIẾU MÔI TRƯỜNG: NFR_AGENT_KEY / cấu hình Attendance:AgentApiKey trên server");
        }
        var baseId = 1_900_000_000 + (int)(DateTime.UtcNow.Ticks / 10_000_000 % 50_000_000);
        var day = DateTime.Today;
        object Batch(int b) => new
        {
            punches = Enumerable.Range(0, 1000).Select(i => new { sourceRecordId = baseId + b * 1000 + i, attendanceCode = 990_000 + i % 100, punchTime = day.AddHours(6).AddSeconds(b * 1000 + i) }),
            fileName = (string?)null,
        };
        Task<HttpRequestMessage> Mk(int b) => Task.FromResult(new HttpRequestMessage(HttpMethod.Post, Api1("agent/attendance-sync/punches")) { Content = Json(Batch(b)) }.WithKey(key));
        var results = new List<(NfrSample Sample, byte[] Body, string? Type)>();
        for (var b = 0; b < 10; b++) results.AddRange(await Seq(1, () => Mk(b)));
        var replay = await Seq(1, () => Mk(0));
        var s = Sum(results.Select(r => r.Sample));
        Nfr.WriteMetric(CaseId(tc), 1, TimeSpan.FromSeconds(1), results.Select(r => r.Sample).ToList(), "agent batch");
        var inserted = results.Sum(r => Data(r.Body)?["inserted"]?.GetValue<int>() ?? 0);
        var replayInserted = Data(replay[0].Body)?["inserted"]?.GetValue<int>() ?? -1;
        var replayDup = Data(replay[0].Body)?["duplicates"]?.GetValue<int>() ?? -1;
        var idem = replayInserted == 0 && replayDup == 1000;
        var pass = s.Max < 5000 && s.Fail == 0 && idem;
        Finish(tc, $"10 batch × 1.000 punch: max = {s.Max:0} ms (p95 = {s.P95:0}); replay inserted={replayInserted}, duplicates={replayDup}", pass,
            $"{Seq3("punches", s)}. Tổng inserted = {inserted}/10000. Idempotent: {(idem ? "đạt" : "KHÔNG đạt")}. Không có API công khai để đếm/xóa punch → không dọn được; mã chấm công mồi 990000–990099 chưa map nhân viên.", "Agent batch vượt 5 s hoặc replay tạo bản ghi trùng");
        Assert.True(pass, Seq3("punches", s));
    }

    // ------------------------------------------------------------------ 014
    [Fact]
    public async Task NFR_G1_014_RjEmployeeSync()
    {
        const string tc = "TC-PERF-014";
        var vol = await Volume("Accountant", "accountant/attendance/rj-employees?page=1&pageSize=20", "NV RJ");
        var res = await Seq(5, () => Req("Accountant", HttpMethod.Post, "accountant/attendance/rj-employees/sync"));
        var s = Sum(res.Select(r => r.Sample));
        Nfr.WriteMetric(CaseId(tc), 1, TimeSpan.FromSeconds(1), res.Select(r => r.Sample).ToList(), "rj sync");
        var msg = System.Text.Encoding.UTF8.GetString(res[0].Body);
        var pass = s.Max < 5000 && s.Fail == 0;
        Finish(tc, $"5 lần: max = {s.Max:0} ms (p95 = {s.P95:0} ms)", pass,
            $"{Seq3("rj-employees/sync", s).Replace("/10", "/5")}. Endpoint chỉ ghi cờ yêu cầu rồi trả ngay ('{Cut(msg, 130)}'); việc đồng bộ thực do Agent xử lý nên KHÔNG có số thêm mới/cập nhật/bỏ qua để ghi. Dữ liệu: {vol} (thấp hơn spec ≥ 500 NV RJ).",
            "RJ sync vượt 5 s");
        Assert.True(pass, Seq3("rj", s));
    }
}

internal static class ReqExt
{
    public static HttpRequestMessage WithKey(this HttpRequestMessage r, string key)
    {
        r.Headers.TryAddWithoutValidation("X-Agent-Key", key);
        return r;
    }
}
