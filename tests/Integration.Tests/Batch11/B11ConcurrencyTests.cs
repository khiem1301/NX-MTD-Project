using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Integration.Tests.Batch1;
using Integration.Tests.Infrastructure;
using Integration.Tests.Seed;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Infrastructure.Data;
using Xunit.Abstractions;
using static Integration.Tests.Batch11.B11Url;

namespace Integration.Tests.Batch11;

/// <summary>IT_B11_015, 050, 101, 133, 155, 156 — ca đồng thời (commit thật, lặp 6 lần, tự xóa sạch).</summary>
public sealed class B11ConcurrencyTests(ITestOutputHelper output) : ItConcurrentTestBase(output)
{
    private static readonly HttpMethod P = HttpMethod.Post, Patch = HttpMethod.Patch;
    private B11Context _k = null!;
    private TestDataSeeder _seeder = null!;

    protected override string[] ExtraRootTables =>
        ["DailyTimesheet", "AttendanceAdjustment", "AttendanceLog", "AttendanceSyncSession", "MealRegistration", "TeamMealConfirmation", "DailyMeal", "RequestLine", "Request"];

    protected override async Task OnSeededAsync(TestDataSeeder seeder, NxMtdDbContext seedDb)
    {
        await base.OnSeededAsync(seeder, seedDb);
        _seeder = seeder;
        _k = await seeder.SeedBatch11BaseAsync(S0, isolate: false);
        Extra["w1"] = S0.W1;
        Extra["ele"] = _k.Ele;
    }

    protected override async Task BeforeCleanupAsync(SqlConnection conn)
    {
        await base.BeforeCleanupAsync(conn);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DISABLE TRIGGER ALL ON dbo.AttendanceLog";
        await cmd.ExecuteNonQueryAsync();
    }

    protected override async Task AfterCleanupAsync(SqlConnection conn)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "ENABLE TRIGGER ALL ON dbo.AttendanceLog";
        await cmd.ExecuteNonQueryAsync();
        await base.AfterCleanupAsync(conn);
    }

    private int W1 => S0.W1.EmployeeId;

    /// <summary>Mỗi vòng dùng một ngày riêng.</summary>
    private static DateOnly Day(int round) => T.AddDays(-1 - round);

    private async Task<Api> Punch(object body)
    {
        var req = new HttpRequestMessage(P, B11Url.AgentUrl + "/punches") { Content = JsonContent.Create(body, body.GetType()) };
        req.Headers.Add("X-Agent-Key", "IT_AGENT_KEY");
        var res = await Client.SendAsync(req);
        var text = await res.Content.ReadAsStringAsync();
        return new Api { Status = res.StatusCode, Body = text, Root = JsonDocument.Parse(text).RootElement.Clone(), IsJson = true };
    }

    [Fact]
    public async Task IT_B11_015_Concurrent_Ingest()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var day = Day(round);
            var source = 5900 + round * 2;
            var body = new
            {
                punches = new[]
                {
                    new { sourceRecordId = source, attendanceCode = 1001, punchTime = day.ToDateTime(new TimeOnly(7, 55)) },
                    new { sourceRecordId = source + 1, attendanceCode = 1001, punchTime = day.ToDateTime(new TimeOnly(17, 5)) },
                },
            };
            var res = await RaceAsync(() => Punch(body), () => Punch(body));
            AssertRaceNoServerError(res);
            res.Count(IsSuccess).Should().BeGreaterThanOrEqualTo(1, Summary(res));
            res.Should().OnlyContain(r => r.Code == 200 || r.Code == 409, Summary(res));
            (await Q(db => db.AttendanceLogs.CountAsync(x => x.AttendanceCode == 1001 && x.WorkDate == day))).Should().Be(2, $"vòng {round}");
            (await Q(db => db.DailyTimesheets.CountAsync(x => x.EmployeeId == W1 && x.WorkDate == day))).Should().Be(1, $"vòng {round}");
        }
    }

    [Fact]
    public async Task IT_B11_050_Concurrent_Adjustment()
    {
        var url = Att + "/adjustments";
        for (var round = 0; round < Rounds; round++)
        {
            var body = new
            {
                employeeId = _k.W2.EmployeeId, workDate = Day(round), adjustmentType = "FORGOT_PUNCH", reason = "Quên", checkIn = "07:58:00", checkOut = "17:00:00",
            };
            var res = await Race(("acc", P, url, body), ("acc", P, url, body));
            OneWinner(res, 409);
            res.Single(r => !IsSuccess(r)).ErrorCode.Should().Be("COMMON_DUPLICATE", Summary(res));
            var day = Day(round);
            var adj = await Q(db => db.AttendanceAdjustments.AsNoTracking().SingleAsync(x => x.EmployeeId == _k.W2.EmployeeId && x.WorkDate == day));
            var sheet = await Q(db => db.DailyTimesheets.AsNoTracking().SingleAsync(x => x.EmployeeId == _k.W2.EmployeeId && x.WorkDate == day));
            sheet.AttendanceAdjustmentId.Should().Be(adj.AttendanceAdjustmentId);
        }
    }

    [Fact]
    public async Task IT_B11_101_Concurrent_Meal_Registration()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var day = new DateOnly(2026, 12, 10).AddDays(round);
            var res = await Race(("w1", Patch, MyMeal, new { mealDate = day, willEat = false }),
                ("tl_s", Patch, TlMeal + "/members", new { mealDate = day, employeeId = W1, willEat = true }));
            AssertRaceNoServerError(res);
            // Đặc tả mới: chưa có chấm công thì không đăng ký suất ăn được (MEAL_NO_ATTENDANCE), không ghi dòng nào.
            res.Should().OnlyContain(r => r.Code == 400 || r.Code == 409, Summary(res));
            (await Q(db => db.MealRegistrations.CountAsync(x => x.EmployeeId == W1 && x.DailyMeal.MealDate == day))).Should().Be(0, $"vòng {round}: {Summary(res)}");
        }
    }

    [Fact]
    public async Task IT_B11_133_Concurrent_Request_Codes()
    {
        object body = new { requestType = "SpareParts", title = "Kim", content = "Gãy kim", lines = new[] { new { itemDescription = "Kim", quantity = 1 } } };
        var ele = _k.Ele.EmployeeId;
        for (var round = 0; round < Rounds; round++)
        {
            var before = await Q(db => db.Requests.CountAsync(x => x.CreatedBy == ele));
            var res = await Race(Enumerable.Range(0, 5).Select(_ => ("ele", P, B11Url.ReqUrl, (object?)body)).ToArray());
            AssertRaceNoServerError(res);
            res.Should().OnlyContain(r => r.Code == 200 || (r.Code == 409 && r.ErrorCode == "COMMON_DUPLICATE"), Summary(res));
            var codes = await Q(db => db.Requests.Where(x => x.CreatedBy == ele).Select(x => x.RequestCode).ToListAsync());
            codes.Should().HaveCount(before + res.Count(IsSuccess)).And.OnlyHaveUniqueItems();
        }
    }

    [Fact]
    public async Task IT_B11_155_Concurrent_Approve_And_Reject()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var r1 = await _seeder.Request11Async("SPARE_PARTS", "PENDING_APPROVAL", _k.Ele.EmployeeId);
            var ver = Convert.ToBase64String(r1.RowVer);
            var res = await Race(("adm", P, $"{Inbox}/{r1.RequestId}/approve", new { note = "Đồng ý", rowVer = ver }),
                ("adm", P, $"{Inbox}/{r1.RequestId}/reject", new { reason = "Không", rowVer = ver }));
            OneWinner(res, 409);
            var row = await Q(db => db.Requests.AsNoTracking().SingleAsync(x => x.RequestId == r1.RequestId));
            if (IsSuccess(res[1])) (row.Status, row.DecisionNote).Should().Be(("REJECTED", "Không"), $"vòng {round}");
            else row.Status.Should().BeOneOf(["APPROVED", "PENDING_PROCESSING"], $"vòng {round}");
        }
    }

    [Fact]
    public async Task IT_B11_156_Concurrent_Cancel_And_Approve()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var r1 = await _seeder.Request11Async("SPARE_PARTS", "PENDING_APPROVAL", _k.Ele.EmployeeId);
            var ver = Convert.ToBase64String(r1.RowVer);
            var res = await Race(("ele", P, $"{B11Url.ReqUrl}/{r1.RequestId}/cancel", new { reason = "x", rowVer = ver }),
                ("adm", P, $"{Inbox}/{r1.RequestId}/approve", new { note = "ok", rowVer = ver }));
            OneWinner(res, 409);
            var status = await Q(db => db.Requests.Where(x => x.RequestId == r1.RequestId).Select(x => x.Status).SingleAsync());
            if (IsSuccess(res[0])) status.Should().Be("CANCELLED", $"vòng {round}");
            else status.Should().BeOneOf(["APPROVED", "PENDING_PROCESSING"], $"vòng {round}");
        }
    }
}
