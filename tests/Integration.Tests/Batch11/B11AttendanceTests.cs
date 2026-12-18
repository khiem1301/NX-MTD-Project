using FluentAssertions;
using Integration.Tests.Batch1;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;
using static Integration.Tests.Batch11.B11Url;

namespace Integration.Tests.Batch11;

/// <summary>IT_B11_023–049, 051–072, 168 — bảng công, chấm bù, import, phạm vi tổ / cá nhân.</summary>
public sealed class B11AttendanceTests(ITestOutputHelper output) : B11TestBase(output)
{
    private DateOnly Y => T.AddDays(-1);
    private DateOnly D5 => T.AddDays(-3);

    private async Task SessionAsync()
    {
        Db.AttendanceSyncSessions.Add(new AttendanceSyncSession
        {
            Source = "RJ_SYNC", Status = "SUCCEEDED", StartedAt = Clock.Now.AddMinutes(-5), FinishedAt = Clock.Now.AddMinutes(-4),
        });
        await Db.SaveChangesAsync();
    }

    private async Task<List<DailyTimesheet>> WeekAsync() =>
    [
        await Seeder.Timesheet11Async(W1, Y),
        await Seeder.Timesheet11Async(W1, D5, missing: true),
        await Seeder.Timesheet11Async(W2, T.AddDays(-2)),
        await Seeder.Timesheet11Async(W3, Y),
    ];

    [Theory]
    [InlineData("IT_B11_023", "acc")]
    [InlineData("IT_B11_024", "mgr")]
    public async Task Sync_Health(string caseId, string who)
    {
        _ = caseId;
        await SessionAsync();
        var r = await Read(who, Att + "/sync-health");
        JStr(r.Data, "lastSucceededAt").Should().NotBeNull();
        JInt(r.Data, "alertThresholdMinutes").Should().NotBeNull();
        B1Json.Prop(r.Data, "isOverdue").Should().NotBeNull();
    }

    [Fact]
    public async Task IT_B11_025_Sessions()
    {
        for (var i = 0; i < 11; i++) await SessionAsync();
        var r = await Read("adm", Att + "/sync-sessions?take=10&status=SUCCEEDED");
        r.Items().Should().HaveCountLessThanOrEqualTo(10).And.OnlyContain(e => string.Equals(B1Json.Str(e, "status"), "SUCCEEDED", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("IT_B11_026", "acc", Att + "/sync-sessions", 403)]
    [InlineData("IT_B11_027", "mgr", Att + "/sync-sessions", 403)]
    [InlineData("IT_B11_066", "w1", TlAtt + "?fromDate=2026-11-17&toDate=2026-11-23", 403)]
    [InlineData("IT_B11_071", "tl_s", Rj, 403)]
    [InlineData("IT_B11_072", "wk", Rj, 403)]
    [InlineData("IT_B11_168", "anonymous", Att + "/timesheets?fromDate=2026-11-17&toDate=2026-11-23", 401)]
    public Task Attendance_Rbac(string caseId, string who, string url, int code)
    {
        _ = caseId;
        return Rbac(who, G, url, null, code);
    }

    [Fact]
    public async Task IT_B11_028_Take_Zero()
    {
        var before = await Snap();
        Expect(await Get("adm", Att + "/sync-sessions?take=0"), "200", "400");
        await Same(before);
    }

    [Fact]
    public async Task IT_B11_029_Unmapped_Rj()
    {
        var r = await Read("acc", Att + "/rj-employees?onlyUnmapped=true");
        Ids(r, "attendanceCode").Should().Equal(9001);
    }

    [Fact]
    public async Task IT_B11_030_Request_Rj_Sync()
    {
        await Seeder.SetSetting11Async("RJ_EMPLOYEE_SYNC_REQUESTED", "0");
        Ok(await Post("acc", Att + "/rj-employees/sync"));
        var value = await Q(db => db.SystemSettings.Where(x => x.SettingKey == "RJ_EMPLOYEE_SYNC_REQUESTED").Select(x => x.SettingValue).SingleOrDefaultAsync());
        value.Should().NotBeNullOrEmpty().And.NotBe("0");
    }

    [Fact]
    public async Task IT_B11_031_Timesheets()
    {
        var rows = await WeekAsync();
        foreach (var (team, employees) in new[] { (TS, new[] { W1, W2 }), (S0.TSew02.TeamId, new[] { W3 }) })
        {
            var r = await Read("acc", $"{Att}/timesheets?{Week}&teamId={team}&pageSize=100");
            foreach (var row in rows.Where(x => employees.Contains(x.EmployeeId)))
            {
                var e = r.Items().Single(i => B1Json.Int(i, "dailyTimesheetId") == row.DailyTimesheetId);
                (B1Json.Dec(e, "workedHours"), B1Json.Dec(e, "workdayValue"), B1Json.Dec(e, "overtimeHours"), B1Json.Bool(e, "isMissingPunch"))
                    .Should().Be(((decimal?)row.WorkedHours, (decimal?)row.WorkdayValue, (decimal?)row.OvertimeHours, (bool?)row.IsMissingPunch));
            }
        }
    }

    [Theory]
    [InlineData("IT_B11_032", "?toDate=2026-11-23")]
    [InlineData("IT_B11_033", "?fromDate=2026-11-23&toDate=2026-11-17")]
    public Task Timesheets_Bad_Range(string caseId, string query)
    {
        _ = caseId;
        return Deny("acc", G, Att + "/timesheets" + query, null, 400);
    }

    [Fact]
    public async Task IT_B11_034_Only_Missing()
    {
        await WeekAsync();
        var r = await Read("acc", $"{Att}/timesheets?{Week}&onlyMissingPunch=true");
        r.Items().Should().NotBeEmpty().And.OnlyContain(e => B1Json.Bool(e, "isMissingPunch") == true);
    }

    [Fact]
    public async Task IT_B11_035_PageSize_101()
    {
        var before = await Snap();
        var r = await Get("acc", $"{Att}/timesheets?{Week}&pageSize=101");
        Expect(r, "200", "400");
        if (r.Code == 200) r.Items().Count().Should().BeLessThanOrEqualTo(100);
        await Same(before);
    }

    [Fact]
    public async Task IT_B11_036_Summary()
    {
        var rows = await WeekAsync();
        var r = await Read("acc", $"{Att}/timesheets/summary?{Week}&teamId={TS}");
        JDec(r.Data, "totalWorkdays").Should().Be(rows.Where(x => x.EmployeeId != W3).Sum(x => x.WorkdayValue));
    }

    private Dictionary<string, object?> Adjust(int? employee = null, DateOnly? date = null) => new()
    {
        ["employeeId"] = employee ?? W1, ["workDate"] = date ?? D5, ["adjustmentType"] = "FORGOT_PUNCH", ["reason"] = "Quên chấm ra",
        ["checkIn"] = "07:58:00", ["checkOut"] = "17:00:00",
    };

    private Task<List<AttendanceAdjustment>> Adjustments(int employee) =>
        Q(db => db.AttendanceAdjustments.AsNoTracking().Where(x => x.EmployeeId == employee).ToListAsync());

    [Fact]
    public async Task IT_B11_037_Adjust()
    {
        await Seeder.Timesheet11Async(W1, D5, missing: true);
        Ok(await Post("acc", Att + "/adjustments", Adjust()));
        var a = (await Adjustments(W1)).Should().ContainSingle().Subject;
        a.AdjustmentType.Should().Be("FORGOT_PUNCH");
        var t = (await Sheets(W1)).Single(x => x.WorkDate == D5);
        (t.CheckIn, t.CheckOut, t.AttendanceAdjustmentId, t.Source, t.IsMissingPunch).Should()
            .Be(((DateTime?)At(D5, 7, 58), (DateTime?)At(D5, 17, 0), (int?)a.AttendanceAdjustmentId, "ADJUSTMENT", false));
    }

    [Fact]
    public async Task IT_B11_038_Adjust_Twice()
    {
        Ok(await Post("acc", Att + "/adjustments", Adjust()));
        await Reject("acc", P, Att + "/adjustments", Adjust(), "409:COMMON_DUPLICATE");
        (await Adjustments(W1)).Should().ContainSingle();
    }

    [Fact]
    public Task IT_B11_039_Approved_Request_Without_Id()
    {
        var body = Adjust();
        body["adjustmentType"] = "APPROVED_REQUEST";
        return Reject("acc", P, Att + "/adjustments", body, "400", "409:COMMON_CONSTRAINT_VIOLATION");
    }

    [Fact]
    public async Task IT_B11_040_From_Approved_Request()
    {
        var r7 = await Seeder.Request11Async("ATTENDANCE_CORRECTION", "APPROVED", W1, TS);
        var body = Adjust();
        body["adjustmentType"] = "APPROVED_REQUEST";
        body["requestId"] = r7.RequestId;
        Ok(await Post("acc", Att + "/adjustments", body));
        (await Adjustments(W1)).Single().RequestId.Should().Be(r7.RequestId);
        // Đặc tả mới: đơn chấm công bù đã duyệt giữ trạng thái APPROVED sau khi dùng để điều chỉnh.
        (await ReqRow(r7.RequestId)).Status.Should().Be("APPROVED");
    }

    [Theory]
    [InlineData("IT_B11_041", "adjustmentType", "forgot_punch", 0)]
    [InlineData("IT_B11_042", "adjustmentType", "LATE", 0)]
    [InlineData("IT_B11_043", "reason", "", 0)]
    [InlineData("IT_B11_045", "reason", null, 501)]
    public Task Adjust_Bad_Field(string caseId, string field, string? value, int length)
    {
        var body = Adjust();
        body[field] = value ?? Str(length);
        return Reject("acc", P, Att + "/adjustments", body, caseId is "IT_B11_041" or "IT_B11_042" ? ["400", "409"] : ["400"]);
    }

    [Fact]
    public async Task IT_B11_044_Reason_500()
    {
        var body = Adjust();
        body["reason"] = Str(500);
        Ok(await Post("acc", Att + "/adjustments", body));
        (await Adjustments(W1)).Single().Reason.Should().HaveLength(500);
    }

    [Fact]
    public Task IT_B11_046_CheckOut_Before_CheckIn()
    {
        var body = Adjust();
        body["checkIn"] = "17:00:00";
        body["checkOut"] = "08:00:00";
        return Reject("acc", P, Att + "/adjustments", body, "400");
    }

    [Fact]
    public async Task IT_B11_047_Locked_Period()
    {
        var r = await Reject("acc", P, Att + "/adjustments", Adjust(date: new DateOnly(2026, 10, 10)), "409");
        r.ErrorCode.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public Task IT_B11_048_Unknown_Employee() =>
        Reject("acc", P, Att + "/adjustments", Adjust(999999), "400", "404", "409:COMMON_CONSTRAINT_VIOLATION");

    [Fact]
    public Task IT_B11_049_Missing_WorkDate()
    {
        var body = Adjust();
        body.Remove("workDate");
        return Reject("acc", P, Att + "/adjustments", body, "400");
    }

    [Fact]
    public async Task IT_B11_051_List_Adjustments()
    {
        Ok(await Post("acc", Att + "/adjustments", Adjust()));
        Ok(await Post("acc", Att + "/adjustments", Adjust(W2)));
        var r = await Read("acc", $"{Att}/adjustments?fromDate={Iso(T.AddDays(-23))}&toDate={Iso(T.AddDays(6))}&employeeId={W1}");
        r.Items().Should().NotBeEmpty().And.OnlyContain(e => B1Json.Int(e, "employeeId") == W1);
    }

    private byte[] ThreeRows() => Xlsx((1001, Y, "07:55", ""), (1002, Y, "07:56", ""), (1003, Y, "07:57", ""));

    [Fact]
    public async Task IT_B11_052_Preview()
    {
        var before = await Snap();
        var r = Ok(await Upload("adm", Att + "/import/preview", ThreeRows()));
        JInt(r.Data, "rowCount").Should().Be(3);
        await Same(before);
    }

    [Fact]
    public async Task IT_B11_053_Import()
    {
        var last = await LastSessionId();
        Ok(await Upload("adm", Att + "/import", ThreeRows()));
        var s = (await SessionsAfter(last)).Should().ContainSingle().Subject;
        (s.Source, s.Status, s.FileName).Should().Be(("EXCEL_IMPORT", "SUCCEEDED", "chamcong.xlsx"));
        (await Logs(1001, 1002, 1003)).Should().HaveCount(3);
        (await Sheets(W1)).Should().Contain(x => x.WorkDate == Y);
    }

    [Theory]
    [InlineData("IT_B11_054", null, "chamcong.xlsx")]
    [InlineData("IT_B11_055", "", "chamcong.xlsx")]
    [InlineData("IT_B11_056", "1001,2026-11-23,07:55", "chamcong.csv")]
    public async Task Import_Bad_File(string caseId, string? text, string name)
    {
        _ = caseId;
        var before = await Snap();
        Expect(await Upload("adm", Att + "/import", text is null ? null : System.Text.Encoding.UTF8.GetBytes(text), name), "400");
        await Same(before);
    }

    [Fact]
    public async Task IT_B11_057_Bad_Row()
    {
        var r = await Upload("adm", Att + "/import", Xlsx((1001, Y, "07:55", ""), (1002, Y, "99:99", "17:00"), (1003, Y, "07:57", "")));
        Expect(r, "200", "400");
        var logs = await Logs(1001, 1002, 1003);
        if (r.Code == 400) logs.Should().BeEmpty();
        else logs.Select(x => x.AttendanceCode).Should().BeEquivalentTo(new[] { 1001, 1003 });
    }

    [Fact]
    public async Task IT_B11_058_Import_Already_Synced()
    {
        Ok(await Agent(P, "/punches", new { punches = new[] { Punch(5581, 1001, At(Y, 7, 55)), Punch(5582, 1002, At(Y, 7, 56)), Punch(5583, 1003, At(Y, 7, 57)) } }));
        var last = await LastSessionId();
        Ok(await Upload("adm", Att + "/import", ThreeRows()));
        (await Logs(1001, 1002, 1003)).Should().HaveCount(3);
        (await SessionsAfter(last)).Single().RecordsInserted.Should().Be(0);
    }

    [Theory]
    [InlineData("IT_B11_059", "acc", "/import")]
    [InlineData("IT_B11_060", "mgr", "/import/preview")]
    public async Task Import_Rbac(string caseId, string who, string path)
    {
        _ = caseId;
        var key = who == "acc" ? "accountant" : "manager";
        Extra[key] = who == "acc" ? S0.Acc : S0.Mgr;
        var before = await Snap();
        (await Upload(key, Att + path, ThreeRows())).Code.Should().Be(403);
        await Same(before);
    }

    [Fact]
    public async Task IT_B11_061_Team_Timesheets()
    {
        await WeekAsync();
        var r = await Read("tl_s", $"{TlAtt}?{Week}&pageSize=100");
        Ids(r, "employeeId").Should().Contain([W1, W2]).And.NotContain(W3);
    }

    [Fact]
    public async Task IT_B11_062_Team_Spoof()
    {
        await WeekAsync();
        var before = await Snap();
        var r = await Get("tl_s", $"{TlAtt}?{Week}&teamId={S0.TSew02.TeamId}&pageSize=100");
        Expect(r, "200", "403");
        if (r.Code == 200) Ids(r, "employeeId").Should().NotContain(W3);
        await Same(before);
    }

    [Fact]
    public async Task IT_B11_063_Employee_Spoof()
    {
        await WeekAsync();
        var before = await Snap();
        var r = await Get("tl_s", $"{TlAtt}?{Week}&employeeId={W3}");
        Expect(r, "200", "403");
        if (r.Code == 200) Ids(r, "employeeId").Should().NotContain(W3);
        await Same(before);
    }

    [Fact]
    public async Task IT_B11_064_Deputy_Summary()
    {
        var rows = await WeekAsync();
        var r = await Read("dep_s", $"{TlAtt}/summary?{Week}");
        JDec(r.Data, "totalWorkdays").Should().Be(rows.Where(x => x.EmployeeId != W3).Sum(x => x.WorkdayValue));
    }

    [Fact]
    public async Task IT_B11_065_Leader_Without_Team()
    {
        // Đặc tả mới: DB chặn tổ trưởng / tổ phó không thuộc tổ, nên không thể có "tổ trưởng chưa gán tổ".
        await FluentActions.Awaiting(() => Seeder.TeamlessLeader11Async()).Should().ThrowAsync<DbUpdateException>();
    }

    [Theory]
    [InlineData("IT_B11_067", false)]
    [InlineData("IT_B11_068", true)]
    public async Task My_Timesheets(string caseId, bool spoof)
    {
        _ = caseId;
        await WeekAsync();
        var r = await Read("w1", $"{MyAtt}?{Week}" + (spoof ? $"&employeeId={W2}&teamId={TS}" : ""));
        r.Items().Should().NotBeEmpty().And.OnlyContain(e => B1Json.Int(e, "employeeId") == W1);
    }

    [Fact]
    public async Task IT_B11_069_My_Summary()
    {
        await WeekAsync();
        var r = await Read("acc", $"{MyAtt}/summary?{Week}");
        JDec(r.Data, "totalWorkdays").Should().Be(0);
    }

    [Fact]
    public Task IT_B11_070_Common_Rj() => Read("mgr", Rj + "?onlyUnmapped=true");
}
