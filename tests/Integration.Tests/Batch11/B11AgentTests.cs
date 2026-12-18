using FluentAssertions;
using Integration.Tests.Batch1;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;
using static Integration.Tests.Batch11.B11Url;

namespace Integration.Tests.Batch11;

/// <summary>IT_B11_001–014, 016–022 — agent đồng bộ chấm công.</summary>
public sealed class B11AgentTests(ITestOutputHelper output) : B11TestBase(output)
{
    private DateOnly Y => T.AddDays(-1);

    private Task<Api> Punches(object body, string? key = "IT_AGENT_KEY") => Agent(P, "/punches", body, key);

    private static object Batch(params object[] punches) => new { punches, fileName = (string?)null };

    [Fact]
    public async Task IT_B11_001_Ingest()
    {
        var last = await LastSessionId();
        Ok(await Punches(Punches001()));
        var s = (await SessionsAfter(last)).Should().ContainSingle().Subject;
        (s.Source, s.Status, s.RecordsReceived, s.RecordsInserted).Should().Be(("RJ_SYNC", "SUCCEEDED", 2, 2));
        s.FinishedAt.Should().NotBeNull();
        var logs = await Logs(1001);
        logs.Should().HaveCount(2).And.OnlyContain(x => x.EmployeeId == W1 && x.WorkDate == Y);
        var t = (await Sheets(W1)).Single(x => x.WorkDate == Y);
        (t.CheckIn, t.CheckOut, t.IsMissingPunch).Should().Be(((DateTime?)At(Y, 7, 55), (DateTime?)At(Y, 17, 5), false));
    }

    [Theory]
    [InlineData("IT_B11_002", null)]
    [InlineData("IT_B11_003", "WRONG")]
    public async Task Ingest_Bad_Key(string caseId, string? key)
    {
        var before = await Snap();
        var r = await Punches(Punches001(), key);
        r.Code.Should().Be(401, r.ToString());
        if (caseId == "IT_B11_002") r.ErrorCode.Should().Be("AUTH_UNAUTHORIZED");
        await Same(before);
    }

    [Fact]
    public async Task IT_B11_004_Key_Not_Configured()
    {
        var before = await Snap();
        await using var host = Factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) =>
            c.AddInMemoryCollection(new Dictionary<string, string?> { ["Attendance:AgentApiKey"] = "" })));
        using var client = host.CreateClient();
        var req = new HttpRequestMessage(P, AgentUrl + "/punches") { Content = System.Net.Http.Json.JsonContent.Create(Punches001()) };
        req.Headers.Add("X-Agent-Key", "IT_AGENT_KEY");
        var res = await client.SendAsync(req);
        ((int)res.StatusCode).Should().Be(401);
        await Same(before);
    }

    [Fact]
    public async Task IT_B11_005_Jwt_Is_Not_Agent_Key()
    {
        var before = await Snap();
        var r = await Post("adm", B11Url.AgentUrl + "/punches", Punches001());
        r.Code.Should().Be(401, r.ToString());
        await Same(before);
    }

    [Fact]
    public async Task IT_B11_006_Duplicate_In_Batch()
    {
        var last = await LastSessionId();
        Ok(await Punches(Batch(Punch(5001, 1001, At(Y, 7, 55)), Punch(5002, 1001, At(Y, 7, 55)))));
        (await Logs(1001)).Should().ContainSingle();
        var s = (await SessionsAfter(last)).Single();
        (s.RecordsReceived, s.RecordsInserted).Should().Be((2, 1));
    }

    [Fact]
    public async Task IT_B11_007_Idempotent()
    {
        Ok(await Punches(Punches001()));
        var last = await LastSessionId();
        var sheet = (await Sheets(W1)).Single(x => x.WorkDate == Y);
        Ok(await Punches(Punches001()));
        (await Logs(1001)).Should().HaveCount(2);
        (await SessionsAfter(last)).Single().RecordsInserted.Should().Be(0);
        var after = (await Sheets(W1)).Single(x => x.WorkDate == Y);
        (after.CheckIn, after.CheckOut, after.WorkdayValue).Should().Be((sheet.CheckIn, sheet.CheckOut, sheet.WorkdayValue));
    }

    [Fact]
    public async Task IT_B11_008_Same_Source_Id()
    {
        Ok(await Punches(Punches001()));
        var r = await Punches(Batch(Punch(5001, 1001, At(Y, 12, 0))));
        Expect(r, "200", "409");
        (await Logs(1001)).Count(x => x.SourceRecordId == 5001).Should().Be(1);
    }

    [Fact]
    public async Task IT_B11_009_Unmapped_Code()
    {
        var sheets = await Q(db => db.DailyTimesheets.CountAsync());
        Ok(await Punches(Batch(Punch(5101, 9999, At(Y, 7, 55)))));
        (await Logs(9999)).Should().ContainSingle().Which.EmployeeId.Should().BeNull();
        (await Q(db => db.DailyTimesheets.CountAsync())).Should().Be(sheets);
    }

    [Fact]
    public async Task IT_B11_010_Empty_Batch()
    {
        var last = await LastSessionId();
        var r = await Punches(Batch());
        Expect(r, "200", "400");
        if (r.Code == 200) (await SessionsAfter(last)).Should().ContainSingle().Which.RecordsReceived.Should().Be(0);
    }

    [Fact]
    public async Task IT_B11_011_Locked_Month()
    {
        var last = await LastSessionId();
        var r = await Punches(Batch(Punch(5111, 1001, new DateTime(2026, 10, 10, 8, 0, 0))));
        Expect(r, "200", "409:COMMON_DB_RULE");
        (await Q(db => db.AttendanceLogs.CountAsync(x => x.AttendanceCode == 1001 && x.WorkDate == new DateOnly(2026, 10, 10)))).Should().Be(0);
        if (r.Code != 200)
            (await SessionsAfter(last)).Should().ContainSingle().Which.Should().Match<NX_MTD.Domain.Entities.AttendanceSyncSession>(
                s => s.Status == "FAILED" && s.ErrorMessage != null);
    }

    [Fact]
    public async Task IT_B11_012_Missing_PunchTime()
    {
        var count = await Q(db => db.AttendanceLogs.CountAsync());
        var r = await Punches(Batch(new { sourceRecordId = 5121, attendanceCode = 1001 }));
        Expect(r, "400");
        (await Q(db => db.AttendanceLogs.CountAsync())).Should().Be(count);
    }

    [Fact]
    public async Task IT_B11_013_FileName_Too_Long()
    {
        var before = await Snap();
        var r = await Punches(new { punches = new[] { Punch(5131, 1001, At(Y, 7, 55)) }, fileName = Str(301) });
        Expect(r, "400");
        await Same(before);
    }

    [Fact]
    public async Task IT_B11_014_Negative_Code()
    {
        var r = await Punches(Batch(Punch(5141, 1001, At(Y, 7, 55)), Punch(5142, 1002, At(Y, 7, 56)), Punch(5143, -5, At(Y, 7, 57))));
        Expect(r, "200", "400");
        (await Logs(1001, 1002, -5)).Should().HaveCount(r.Code == 200 ? 2 : 0);
    }

    [Fact]
    public async Task IT_B11_016_Cursor()
    {
        Ok(await Punches(Punches001()));
        var before = await Snap();
        var r = Ok(await Agent(G, "/cursor"));
        JInt(r.Data, "lastSourceRecordId").Should().Be(5002);
        await Same(before);
    }

    [Fact]
    public async Task IT_B11_017_Cursor_Without_Key()
    {
        var before = await Snap();
        (await Agent(G, "/cursor", key: null)).Code.Should().Be(401);
        await Same(before);
    }

    private static object Employees(params (int Code, string Name)[] list) =>
        new { employees = list.Select(e => new { attendanceCode = e.Code, fullName = e.Name }) };

    private Task<List<int>> SnapshotCodes() => Q(db => db.RjEmployeeSnapshots.Select(x => x.AttendanceCode).OrderBy(x => x).ToListAsync());

    [Fact]
    public async Task IT_B11_018_Replace_Snapshot()
    {
        var old = await Q(db => db.RjEmployeeSnapshots.MaxAsync(x => x.SyncedAt));
        Ok(await Agent(P, "/employees", new
        {
            employees = new object[] { new { attendanceCode = 1001, fullName = "Nguyễn Văn A" }, new { attendanceCode = 2001, fullName = "Lê Thị B", rjEmployeeCode = "RJ2001" } },
        }));
        (await SnapshotCodes()).Should().Equal(1001, 2001);
        (await Q(db => db.RjEmployeeSnapshots.MinAsync(x => x.SyncedAt))).Should().BeAfter(old);
    }

    [Theory]
    [InlineData("IT_B11_019", 3, "409:COMMON_DUPLICATE")]
    [InlineData("IT_B11_020", 201, null)]
    public async Task Snapshot_Rejected(string caseId, int nameLength, string? alt)
    {
        var body = caseId == "IT_B11_019" ? Employees((1001, "A"), (1001, "B")) : Employees((1001, Str(nameLength)));
        if (caseId == "IT_B11_019")
        {
            // Đặc tả mới: mã chấm công trùng trong lô thì giữ dòng đầu, bỏ dòng sau, vẫn lưu (200).
            Expect(await Agent(P, "/employees", body), "200");
            (await SnapshotCodes()).Should().Equal(1001);
            return;
        }
        var before = await Snap();
        Expect(await Agent(P, "/employees", body), alt is null ? ["400"] : ["400", alt]);
        await Same(before);
        (await SnapshotCodes()).Should().Equal(1001, 1002, 1003, 9001);
    }

    [Fact]
    public async Task IT_B11_021_Empty_Snapshot()
    {
        var r = await Agent(P, "/employees", Employees());
        Expect(r, "200", "400");
        (await SnapshotCodes()).Should().HaveCount(r.Code == 200 ? 0 : 4);
    }

    [Fact]
    public async Task IT_B11_022_Heartbeat()
    {
        // Phiên đồng bộ thật có sẵn trong DB test muộn hơn đồng hồ giả của test nên che mất nhịp tim mới;
        // lùi tạm giờ của các phiên đó về trước đồng hồ giả (transaction của test sẽ hoàn tác).
        var fakeNow = Integration.Tests.Infrastructure.FixedClock.Default.Now;
        var early = fakeNow.AddDays(-1);
        await Db.AttendanceSyncSessions.Where(x => x.Status == "SUCCEEDED" && x.FinishedAt > fakeNow)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.StartedAt, early).SetProperty(x => x.FinishedAt, early));
        var before = Ok(await Get("acc", Att + "/sync-health"));
        var previous = JStr(before.Data, "lastSucceededAt");
        Ok(await Agent(P, "/heartbeat"));
        var after = Ok(await Get("acc", Att + "/sync-health"));
        JStr(after.Data, "lastSucceededAt").Should().NotBeNull().And.NotBe(previous);
    }
}
