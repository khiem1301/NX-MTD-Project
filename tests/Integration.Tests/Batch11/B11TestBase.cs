using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ClosedXML.Excel;
using FluentAssertions;
using Integration.Tests.Batch1;
using Integration.Tests.Infrastructure;
using Integration.Tests.Seed;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;

namespace Integration.Tests.Batch11;

public static class B11Url
{
    public const string AgentUrl = "/api/v1/agent/attendance-sync";
    public const string Att = "/api/v1/accountant/attendance";
    public const string TlAtt = "/api/v1/team-leader/attendance/timesheets";
    public const string MyAtt = "/api/v1/common/my-attendance/timesheets";
    public const string Rj = "/api/v1/common/rj-employees";
    public const string AcMeal = "/api/v1/accountant/meals";
    public const string TlMeal = "/api/v1/team-leader/meals";
    public const string MyMeal = "/api/v1/common/my-meals/today";
    public const string MealSet = "/api/v1/admin/meal-settings";
    public const string ReqUrl = "/api/v1/common/requests";
    public const string Inbox = "/api/v1/common/request-inbox";
}

public abstract class B11TestBase : ItTestBase
{
    protected static readonly HttpMethod P = HttpMethod.Post, G = HttpMethod.Get;
    protected static readonly DateOnly D1 = new(2026, 12, 10);   // ngày tương lai, chưa tới giờ chốt
    protected B11Context K { get; private set; } = null!;
    protected B11TestBase(ITestOutputHelper output) : base(output) { }

    protected override string[] SnapTables =>
    [
        "AttendanceSyncSession", "AttendanceLog", "DailyTimesheet", "AttendanceAdjustment", "RjEmployeeSnapshot", "SystemSetting",
        "DailyMeal", "TeamMealConfirmation", "MealRegistration", "Request", "RequestLine",
    ];

    protected override async Task OnSeededAsync(TestDataSeeder seeder)
    {
        await base.OnSeededAsync(seeder);
        K = await seeder.SeedBatch11BaseAsync(S0, isolate: true);
        Extra["w1"] = S0.W1;
        Extra["w2"] = K.W2;
        Extra["w3"] = K.W3;
        Extra["dep_s"] = S0.Td1;
        Extra["tl_s2"] = K.TlS2;
        Extra["ele"] = K.Ele;
        Extra["qa"] = K.Qa;
    }

    protected int W1 => S0.W1.EmployeeId;
    protected int W2 => K.W2.EmployeeId;
    protected int W3 => K.W3.EmployeeId;
    protected int TS => S0.TSew01.TeamId;
    protected static string Iso(DateOnly d) => d.ToString("yyyy-MM-dd");
    protected static string Week => $"fromDate={Iso(T.AddDays(-7))}&toDate={Iso(T.AddDays(-1))}";
    protected static string B64(byte[] v) => Convert.ToBase64String(v);

    protected async Task TeamlessLeaderAsync()
    {
        try { Extra["tl_nt"] = await Seeder.TeamlessLeader11Async(); }
        catch (DbUpdateException ex) { Assert.Fail("Không tạo được tiền đề tl_nt (tổ trưởng chưa gán tổ), DB chặn: " + ex.InnerException?.Message); }
    }

    // ---------------------------------------------------------------- agent / upload
    protected async Task<Api> Send(HttpRequestMessage req)
    {
        var res = await Client.SendAsync(req);
        var text = await res.Content.ReadAsStringAsync();
        JsonElement root = default;
        var isJson = false;
        if (!string.IsNullOrWhiteSpace(text))
        {
            try { root = JsonDocument.Parse(text).RootElement.Clone(); isJson = true; }
            catch (JsonException) { /* body không phải JSON */ }
        }

        return new Api { Status = res.StatusCode, Body = text, Root = root, IsJson = isJson };
    }

    protected Task<Api> Agent(HttpMethod m, string path, object? body = null, string? key = "IT_AGENT_KEY")
    {
        var req = new HttpRequestMessage(m, B11Url.AgentUrl + path);
        if (key is not null) req.Headers.Add("X-Agent-Key", key);
        if (body is not null) req.Content = JsonContent.Create(body, body.GetType());
        return Send(req);
    }

    protected static object Punch(int? source, int code, DateTime time) => new { sourceRecordId = source, attendanceCode = code, punchTime = time };

    protected static DateTime At(DateOnly d, int h, int m) => d.ToDateTime(new TimeOnly(h, m));

    /// <summary>Body của ca 001: w1 vào 07:55, ra 17:05 hôm qua.</summary>
    protected object Punches001() => new
    {
        punches = new[] { Punch(5001, 1001, At(T.AddDays(-1), 7, 55)), Punch(5002, 1001, At(T.AddDays(-1), 17, 5)) },
        fileName = (string?)null,
    };

    protected async Task<Api> Upload(string who, string url, byte[]? content, string fileName = "chamcong.xlsx",
        string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
    {
        var account = ResolveExtraAccount(who)!;
        var login = await Client.PostAsJsonAsync("/api/v1/common/Auth/login", new { account.Username, Password = S0Context.Password });
        using var doc = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var form = new MultipartFormDataContent();
        if (content is not null)
        {
            var file = new ByteArrayContent(content);
            file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(file, "file", fileName);
        }
        else
        {
            form.Add(new StringContent("x"), "other");
        }

        var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = form };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", doc.RootElement.GetProperty("data").GetProperty("accessToken").GetString());
        return await Send(req);
    }

    protected static byte[] Xlsx(params (int Code, DateOnly Date, string In, string Out)[] rows)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("ChamCong");
        string[] head = ["Mã chấm công", "Ngày", "Giờ vào", "Giờ ra"];
        for (var i = 0; i < head.Length; i++) ws.Cell(1, i + 1).Value = head[i];
        for (var r = 0; r < rows.Length; r++)
        {
            ws.Cell(r + 2, 1).Value = rows[r].Code;
            ws.Cell(r + 2, 2).Value = rows[r].Date.ToDateTime(TimeOnly.MinValue);
            ws.Cell(r + 2, 3).Value = rows[r].In;
            ws.Cell(r + 2, 4).Value = rows[r].Out;
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    // ---------------------------------------------------------------- DB
    protected Task<List<AttendanceLog>> Logs(params int[] codes) =>
        Q(db => db.AttendanceLogs.AsNoTracking().Where(x => codes.Contains(x.AttendanceCode) && x.WorkDate >= new DateOnly(2026, 10, 1)).ToListAsync());
    protected Task<int> LastSessionId() => Q(async db => await db.AttendanceSyncSessions.MaxAsync(x => (int?)x.SyncSessionId) ?? 0);
    protected Task<List<AttendanceSyncSession>> SessionsAfter(int id) =>
        Q(db => db.AttendanceSyncSessions.AsNoTracking().Where(x => x.SyncSessionId > id).ToListAsync());
    protected Task<List<DailyTimesheet>> Sheets(int employeeId) =>
        Q(db => db.DailyTimesheets.AsNoTracking().Where(x => x.EmployeeId == employeeId).ToListAsync());
    protected Task<Request> ReqRow(int id) => Q(db => db.Requests.AsNoTracking().SingleAsync(x => x.RequestId == id));
    protected Task<List<Request>> RequestsBy(int employeeId) =>
        Q(db => db.Requests.AsNoTracking().Where(x => x.CreatedBy == employeeId).ToListAsync());
    protected Task<DailyMeal?> Meal(DateOnly date) => Q(db => db.DailyMeals.AsNoTracking().SingleOrDefaultAsync(x => x.MealDate == date));
    protected Task<MealRegistration?> Registration(DateOnly date, int employeeId) => Q(db =>
        db.MealRegistrations.AsNoTracking().SingleOrDefaultAsync(x => x.EmployeeId == employeeId && x.DailyMeal.MealDate == date));
    protected Task<long> LastAuditAsync() => Q(async db => await db.AuditLogs.MaxAsync(x => (long?)x.AuditLogId) ?? 0);
    protected Task<bool> AuditedAfter(long id) => Q(db => db.AuditLogs.AnyAsync(x => x.AuditLogId > id));

    protected static IEnumerable<int> Ids(Api r, string key) => r.Items().Select(e => B1Json.Int(e, key) ?? -1);

    protected async Task<DailyMeal> MealAsync(DateOnly date, params (int Employee, int? Team, bool WillEat)[] regs)
    {
        var meal = await Db.DailyMeals.FirstOrDefaultAsync(x => x.MealDate == date);
        if (meal is null)
        {
            Db.DailyMeals.Add(meal = new DailyMeal { MealDate = date, Status = "OPEN" });
            await Db.SaveChangesAsync();
        }

        foreach (var (emp, team, willEat) in regs)
            Db.MealRegistrations.Add(new MealRegistration { DailyMealId = meal.DailyMealId, EmployeeId = emp, TeamId = team, WillEat = willEat });
        await Db.SaveChangesAsync();
        return meal;
    }
}
