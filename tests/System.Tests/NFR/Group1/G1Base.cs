using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using NBomber.Contracts;
using NBomber.Contracts.Stats;
using NBomber.CSharp;
using System.Tests.NFR.Group3;

namespace System.Tests.NFR.Group1;

[CollectionDefinition("NFR_G1", DisableParallelization = true)]
public sealed class G1Collection;

/// <summary>Một dòng kết quả cho sheet Performance (đọc bởi tests/PerfExporter).</summary>
public sealed record PerfRow(string TestCaseId, string Actual, string Status, string Notes, string DefectHint);

public static class PerfLog
{
    private static readonly JsonSerializerOptions Opt = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string Dir
    {
        get
        {
            var d = Path.Combine(Nfr.ResultsDir, "perf");
            Directory.CreateDirectory(d);
            return d;
        }
    }

    public static void Write(PerfRow row) =>
        File.WriteAllText(Path.Combine(Dir, row.TestCaseId + ".json"), JsonSerializer.Serialize(row, Opt));
}

/// <summary>Nền cho ca Performance G1: NBomber + HttpClient dùng chung, token theo Role, tự ghi PerfRow.</summary>
public abstract class G1Base : G3Base
{
    protected static readonly HttpClient Perf = new(new SocketsHttpHandler { MaxConnectionsPerServer = 200, PooledConnectionLifetime = TimeSpan.FromMinutes(5) })
    {
        BaseAddress = G3Env.ApiUrl,
        Timeout = TimeSpan.FromSeconds(120),
    };

    protected static string Api1(string path) => "/api/v1/" + path.TrimStart('/');

    protected static Task<string> Tok(string role) => GetRoleTokenAsync(role);

    protected static async Task<HttpRequestMessage> Req(string role, HttpMethod m, string path, HttpContent? body = null)
    {
        var r = new HttpRequestMessage(m, Api1(path)) { Content = body };
        r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await Tok(role));
        return r;
    }

    /// <summary>Gửi 1 request một lần (dùng cho tiền kiểm / assert nội dung).</summary>
    protected static async Task<(int Status, byte[] Body, double Ms, string? ContentType)> One(HttpRequestMessage req)
    {
        var w = Stopwatch.StartNew();
        using var res = await Perf.SendAsync(req);
        var b = await res.Content.ReadAsByteArrayAsync();
        return ((int)res.StatusCode, b, w.Elapsed.TotalMilliseconds, res.Content.Headers.ContentType?.MediaType);
    }

    protected static JsonNode? Data(byte[] body)
    {
        try { return JsonNode.Parse(Encoding.UTF8.GetString(body))?["data"]; } catch { return null; }
    }

    /// <summary>Scenario NBomber gọi HTTP lặp lại. check trả null = đạt, chuỗi = lý do lỗi.</summary>
    protected static ScenarioProps Http(string name, int copies, TimeSpan during, TimeSpan warm, Func<HttpRequestMessage> make,
        string token, Func<byte[], string?>? check = null) =>
        HttpMix(name, copies, during, warm, _ => (make(), token), check);

    /// <summary>Như Http nhưng mỗi lượt gọi tự chọn request/token theo số thứ tự lượt (trộn tỉ lệ request).</summary>
    protected static ScenarioProps HttpMix(string name, int copies, TimeSpan during, TimeSpan warm,
        Func<long, (HttpRequestMessage Req, string Token)> pick, Func<byte[], string?>? check = null)
    {
        var s = Scenario.Create(name, async ctx =>
        {
            try
            {
                var (req0, token) = pick(ctx.InvocationNumber);
                using var req = req0;
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var res = await Perf.SendAsync(req);
                var bytes = await res.Content.ReadAsByteArrayAsync();
                var code = ((int)res.StatusCode).ToString();
                var err = res.IsSuccessStatusCode ? check?.Invoke(bytes) : "HTTP " + code;
                return err is null
                    ? (IResponse)Response.Ok(statusCode: code, sizeBytes: bytes.Length)
                    : Response.Fail(statusCode: code, message: err, sizeBytes: bytes.Length);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
            {
                return Response.Fail(statusCode: "0", message: e.GetType().Name);
            }
        });
        if (warm > TimeSpan.Zero) s = s.WithWarmUpDuration(warm);
        return s.WithLoadSimulations(Simulation.KeepConstant(copies, during));
    }

    protected static NodeStats Run(string caseId, params ScenarioProps[] sc)
    {
        var dir = Path.Combine(Nfr.ResultsDir, "perf_reports", caseId);
        Directory.CreateDirectory(dir);
        return NBomberRunner.RegisterScenarios(sc)
            .WithReportFolder(dir).WithReportFileName(caseId)
            .WithReportFormats(ReportFormat.Html, ReportFormat.Csv)
            .Run();
    }

    protected sealed record Stat(string Name, double P50, double P95, double Max, double Rps, int Ok, int Fail, string TopError)
    {
        public double ErrPct => Ok + Fail == 0 ? 100 : 100.0 * Fail / (Ok + Fail);
        public string Line => $"p50={P50:0}ms p95={P95:0}ms max={Max:0}ms RPS={Rps:0.0} err={ErrPct:0.##}% ({Fail}/{Ok + Fail})";
    }

    protected static Stat StatOf(NodeStats n, string scenario)
    {
        var s = n.ScenarioStats.Single(x => x.ScenarioName == scenario);
        var ok = s.Ok.Request.Count;
        var fail = s.Fail.Request.Count;
        var lat = ok > 0 ? s.Ok.Latency : s.Fail.Latency;
        var top = s.Fail.StatusCodes.OrderByDescending(c => c.Count).FirstOrDefault();
        return new Stat(scenario, lat.Percent50, lat.Percent95, lat.MaxMs, s.Ok.Request.RPS + s.Fail.Request.RPS, ok, fail,
            top is null ? "" : $"{top.StatusCode}×{top.Count}");
    }

    protected static string Status(bool pass) => pass ? "Pass" : "Fail";

    /// <summary>Ghi chỉ số NBomber (NFR_G1_xxx.json) + dòng báo cáo, rồi trả pass để test Assert.</summary>
    protected static bool Finish(string tc, string actual, bool pass, string notes, string defectHint = "")
    {
        PerfLog.Write(new PerfRow(tc, actual, Status(pass), notes, pass ? "" : defectHint));
        return pass;
    }

    protected static string CaseId(string tc) => "NFR_G1_" + tc[^3..];

    protected static void Metric(string tc, int vu, NodeStats n, Stat s, string note = "")
    {
        var sc = n.ScenarioStats.Single(x => x.ScenarioName == s.Name);
        Nfr.WriteMetric(CaseId(tc), vu, sc, note);
    }

    /// <summary>Quy mô dữ liệu thật trên localhost, ghi vào Notes để người đọc biết ca đo trên khối lượng nào.</summary>
    protected static async Task<string> Volume(string role, string path, string label)
    {
        try
        {
            using var r = await Req(role, HttpMethod.Get, path);
            var (st, body, _, _) = await One(r);
            var d = Data(body);
            return st == 200 && d is not null ? $"{label}={Total(d)}" : $"{label}=?(HTTP {st})";
        }
        catch { return $"{label}=?"; }
    }

    /// <summary>Tháng đầu tiên trong danh sách trả 200 cho path (có {m}); dùng để chọn tháng có dữ liệu thật.</summary>
    protected static async Task<string?> FirstMonthOk(string role, string pathWithM, params string[] months)
    {
        foreach (var m in months)
        {
            using var r = await Req(role, HttpMethod.Get, pathWithM.Replace("{m}", m));
            var (st, _, _, _) = await One(r);
            if (st == 200) return m;
        }
        return null;
    }

    protected static readonly string[] Months = ["2026-11", "2026-10", "2026-09", "2026-12"];

    /// <summary>CPU% / RAM của process backend (nếu tìm thấy) trong lúc đo.</summary>
    protected sealed class ServerProbe : IDisposable
    {
        private readonly Process? _p;
        private readonly TimeSpan _cpu0;
        private readonly DateTime _t0 = DateTime.UtcNow;
        private long _peak;
        private readonly CancellationTokenSource _cts = new();

        public ServerProbe()
        {
            if (!new Uri(Nfr.BaseUrl).IsLoopback) return; // server ở xa: process NX-MTD trên máy này (nếu có) không phải server đang bị tải
            _p = Process.GetProcessesByName("NX-MTD").FirstOrDefault();
            if (_p is null) return;
            _cpu0 = _p.TotalProcessorTime;
            _ = Task.Run(async () =>
            {
                while (!_cts.IsCancellationRequested)
                {
                    try { _p.Refresh(); _peak = Math.Max(_peak, _p.WorkingSet64); } catch { }
                    await Task.Delay(500);
                }
            });
        }

        public string Summary()
        {
            if (_p is null) return "CPU/RAM server: không đo được (không có process NX-MTD trên máy chạy test — server ở xa)";
            _p.Refresh();
            var cpu = (_p.TotalProcessorTime - _cpu0).TotalSeconds / ((DateTime.UtcNow - _t0).TotalSeconds * Environment.ProcessorCount) * 100;
            return $"CPU server ≈ {cpu:0.#}% (trung bình/{Environment.ProcessorCount} nhân), RAM đỉnh ≈ {_peak / 1048576} MB";
        }

        public void Dispose() => _cts.Cancel();
    }
}
