using System.Text.Json;
using FluentAssertions;
using Integration.Tests.Batch1;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;
using static Integration.Tests.Batch11.B11Url;

namespace Integration.Tests.Batch11;

/// <summary>IT_B11_073–100, 102–107 — suất ăn. D0 = hôm nay với MEAL_CUTOFF_TIME = 00:00 (đã qua giờ chốt).</summary>
public sealed class B11MealTests(ITestOutputHelper output) : B11TestBase(output)
{
    private static readonly HttpMethod Patch = HttpMethod.Patch;
    private DateOnly D0 => T;

    private async Task AfterCutoffAsync(params (int Employee, int? Team, bool WillEat)[] regs)
    {
        await MealAsync(D0, regs);
        await Seeder.SetSetting11Async("MEAL_CUTOFF_TIME", "00:00");
    }

    private Task Registrations088() => MealAsync(D1, (W1, TS, true), (W2, TS, false), (S0.Tl1.EmployeeId, TS, false), (S0.Td1.EmployeeId, TS, false));

    [Fact]
    public async Task IT_B11_073_Summary()
    {
        await Registrations088();
        Ok(await Post("tl_s", TlMeal + "/confirmation", new { mealDate = D1 }));
        var r = Ok(await Get("acc", $"{AcMeal}/summary?date={Iso(D1)}"));
        var json = (await Q(db => db.Database.SqlQueryRaw<string>(
            $"SELECT (SELECT * FROM dbo.vw_DailyMealTotal WHERE MealDate = '{Iso(D1)}' FOR JSON PATH, WITHOUT_ARRAY_WRAPPER, INCLUDE_NULL_VALUES) AS Value").ToListAsync()))[0];
        var view = JsonDocument.Parse(json).RootElement;
        JInt(r.Data, "teamTotal").Should().Be(view.GetProperty("TeamTotal").GetInt32());
        JInt(r.Data, "totalMeals").Should().Be(view.GetProperty("TotalMeals").GetInt32());
        var amount = view.GetProperty("TotalAmount");
        JDec(r.Data, "totalAmount").Should().Be(amount.ValueKind == JsonValueKind.Null ? null : amount.GetDecimal());
    }

    [Fact]
    public async Task IT_B11_074_Summary_Default_Today()
    {
        var r = Ok(await Get("acc", $"{AcMeal}/summary"));
        JStr(r.Data, "mealDate").Should().Be(Iso(T));
    }

    private object Guests(int count, DateOnly? date = null, string note = "Khách đối tác") => new { mealDate = date ?? D1, guestCount = count, guestNote = note };

    [Fact]
    public async Task IT_B11_075_Guest_Count()
    {
        Ok(await Post("acc", AcMeal + "/guest-count", Guests(5)));
        var m = await Meal(D1);
        (m!.GuestCount, m.GuestNote).Should().Be((5, "Khách đối tác"));
    }

    [Fact]
    public Task IT_B11_076_Negative_Guests() => Reject("acc", P, AcMeal + "/guest-count", Guests(-1), "400", "409");

    [Fact]
    public async Task IT_B11_077_Zero_Guests()
    {
        Ok(await Post("acc", AcMeal + "/guest-count", Guests(0)));
        (await Meal(D1))!.GuestCount.Should().Be(0);
    }

    [Fact]
    public Task IT_B11_078_Note_Too_Long() => Reject("acc", P, AcMeal + "/guest-count", Guests(1, note: Str(301)), "400");

    [Fact]
    public async Task IT_B11_079_Guests_After_Cutoff()
    {
        await AfterCutoffAsync();
        await Reject("acc", P, AcMeal + "/guest-count", Guests(7, D0), "409:MEAL_GUEST_LOCKED");
    }

    [Theory]
    [InlineData("IT_B11_080", 30000)]
    [InlineData("IT_B11_081", 0)]
    public async Task Set_Price(string caseId, int price)
    {
        await MealAsync(D1, (W1, TS, true));
        // Chỉ nhập giá được sau khi suất ăn đã chốt.
        await Reject("acc", P, AcMeal + "/price", new { mealDate = D1, mealPrice = price }, "409:MEAL_NOT_CLOSED_YET");
        await AfterCutoffAsync((W1, TS, true));
        await Db.DailyMeals.Where(x => x.MealDate == D0).ExecuteUpdateAsync(x => x.SetProperty(m => m.Status, "CLOSED"));
        Ok(await Post("acc", AcMeal + "/price", new { mealDate = D0, mealPrice = price }));
        (await Meal(D0))!.MealPrice.Should().Be(price);
        if (caseId != "IT_B11_080") return;
        var ok = await Q(db => db.Database.SqlQueryRaw<int>(
            $"SELECT COUNT(*) AS Value FROM dbo.vw_DailyMealTotal WHERE MealDate = '{Iso(D0)}' AND TotalAmount = TotalMeals * 30000").ToListAsync());
        ok[0].Should().Be(1);
    }

    [Theory]
    [InlineData("IT_B11_082", "-1", "409")]
    [InlineData("IT_B11_083", "1e17", "409:MEAL_NOT_CLOSED_YET")]
    public async Task Bad_Price(string caseId, string price, string? alt)
    {
        _ = caseId;
        await MealAsync(D1);
        await Reject("acc", P, AcMeal + "/price", $"{{\"mealDate\":\"{Iso(D1)}\",\"mealPrice\":{price}}}", alt is null ? ["400"] : ["400", alt]);
    }

    [Theory]
    [InlineData("IT_B11_084", "adm", "POST", AcMeal + "/price")]
    [InlineData("IT_B11_085", "mgr", "GET", AcMeal + "/summary")]
    [InlineData("IT_B11_107", "mgr", "PUT", MealSet)]
    public Task Meal_Rbac(string caseId, string who, string method, string url)
    {
        _ = caseId;
        object? body = method == "POST" ? new { mealDate = D1, mealPrice = 1 } : method == "PUT" ? new { reminderTime = "08:00", cutoffTime = "08:45" } : null;
        return Rbac(who, new HttpMethod(method), url, body, 403);
    }

    [Fact]
    public async Task IT_B11_086_Suggestion()
    {
        await Seeder.Timesheet11Async(W1, T);
        var r = Ok(await Get("tl_s", $"{TlMeal}/suggestion?date={Iso(D1)}"));
        JInt(r.Data, "teamId").Should().Be(TS);
        JInt(r.Data, "suggestedCount").Should().NotBeNull();
    }

    [Fact]
    public async Task IT_B11_087_Members()
    {
        var r = Ok(await Get("tl_s", $"{TlMeal}/members?date={Iso(D1)}"));
        var members = r.Data.GetProperty("members").EnumerateArray().ToList();
        members.Select(e => JInt(e, "employeeId")).Should().Contain([W1, W2]).And.NotContain(W3);
        members.Should().OnlyContain(e => B1Json.Prop(e, "willEat") != null);
    }

    private Task<List<NX_MTD.Domain.Entities.TeamMealConfirmation>> Confirmations() =>
        Q(db => db.TeamMealConfirmations.AsNoTracking().Where(x => x.TeamId == TS && x.DailyMeal.MealDate == D1).ToListAsync());

    [Fact]
    public async Task IT_B11_088_Confirm()
    {
        await Registrations088();
        Ok(await Post("tl_s", TlMeal + "/confirmation", new { mealDate = D1 }));
        var c = (await Confirmations()).Should().ContainSingle().Subject;
        (c.MealCount, c.Source).Should().Be((1, "CONFIRMED"));
        c.ConfirmedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task IT_B11_089_Confirm_With_Count()
    {
        await Registrations088();
        Ok(await Post("tl_s", TlMeal + "/confirmation", new { mealDate = D1, mealCount = 10 }));
        (await Confirmations()).Single().MealCount.Should().BeOneOf(1, 10);
    }

    [Fact]
    public async Task IT_B11_090_Confirm_Twice()
    {
        await Registrations088();
        Ok(await Post("tl_s", TlMeal + "/confirmation", new { mealDate = D1 }));
        Ok(await Post("tl_s", TlMeal + "/confirmation", new { mealDate = D1 }));
        (await Confirmations()).Should().ContainSingle();
    }

    [Fact]
    public async Task IT_B11_091_Negative_Count()
    {
        await Registrations088();
        await Reject("tl_s", P, TlMeal + "/confirmation", new { mealDate = D1, mealCount = -1 }, "400", "409");
    }

    [Fact]
    public async Task IT_B11_092_Confirm_After_Cutoff()
    {
        await AfterCutoffAsync((W1, TS, true));
        await Reject("tl_s", P, TlMeal + "/confirmation", new { mealDate = D0 }, "409:MEAL_LOCKED");
    }

    [Fact]
    public async Task IT_B11_093_Set_Member()
    {
        await Registrations088();
        Ok(await Call("tl_s", Patch, TlMeal + "/members", new { mealDate = D1, employeeId = W2, willEat = true }));
        var reg = await Registration(D1, W2);
        (reg!.WillEat, reg.UpdatedByEmployeeId).Should().Be((true, (int?)S0.Tl1.EmployeeId));
        reg.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task IT_B11_094_Member_Of_Other_Team()
    {
        await MealAsync(D1, (W3, S0.TSew02.TeamId, true));
        await Reject("tl_s", Patch, TlMeal + "/members", new { mealDate = D1, employeeId = W3, willEat = false }, "400:MEAL_EMPLOYEE_NOT_IN_TEAM");
    }

    [Fact]
    public async Task IT_B11_095_Member_After_Cutoff()
    {
        await AfterCutoffAsync((W2, TS, false));
        await Reject("tl_s", Patch, TlMeal + "/members", new { mealDate = D0, employeeId = W2, willEat = true }, "409:MEAL_LOCKED");
    }

    [Fact]
    public async Task IT_B11_096_Leader_Without_Team()
    {
        await TeamlessLeaderAsync();
        var r = await Deny("tl_nt", G, $"{TlMeal}/members?date={Iso(D1)}", null, 403);
        r.ErrorCode.Should().BeOneOf("AuthForbidden", "AUTH_FORBIDDEN");
        r.Message.Should().Be("Tài khoản chưa được gán tổ.");
    }

    [Fact]
    public async Task IT_B11_097_My_Meal_Today()
    {
        await MealAsync(T, (W1, TS, true));
        var r = Ok(await Get("w1", MyMeal));
        (JStr(r.Data, "mealDate"), B1Json.Bool(r.Data, "willEat")).Should().Be((Iso(T), (bool?)true));
    }

    [Theory]
    [InlineData("IT_B11_098", false)]
    [InlineData("IT_B11_099", true)]
    public async Task Set_My_Meal(string caseId, bool spoof)
    {
        _ = caseId;
        await MealAsync(D1, (W1, TS, true), (W2, TS, true));
        object body = spoof ? new { mealDate = D1, willEat = false, employeeId = W2 } : new { mealDate = D1, willEat = false };
        Ok(await Call("w1", Patch, MyMeal, body));
        var reg = await Registration(D1, W1);
        (reg!.WillEat, reg.UpdatedByEmployeeId).Should().Be((false, (int?)W1));
        (await Registration(D1, W2))!.WillEat.Should().BeTrue();
    }

    [Fact]
    public async Task IT_B11_100_My_Meal_After_Cutoff()
    {
        await AfterCutoffAsync((W1, TS, true));
        await Reject("w1", Patch, MyMeal, new { willEat = false }, "409:MEAL_LOCKED");
    }

    [Fact]
    public async Task IT_B11_102_Get_Settings()
    {
        var r = await Read("adm", MealSet);
        (JStr(r.Data, "reminderTime"), JStr(r.Data, "cutoffTime")).Should().Be(("08:15", "08:30"));
    }

    [Fact]
    public async Task IT_B11_103_Put_Settings()
    {
        var since = Clock.Now.AddDays(-1);
        Ok(await Put("adm", MealSet, new { reminderTime = "08:00", cutoffTime = "08:45" }));
        var rows = await Q(db => db.SystemSettings.AsNoTracking().Where(x => x.SettingKey.StartsWith("MEAL_")).ToDictionaryAsync(x => x.SettingKey));
        (rows["MEAL_REMINDER_TIME"].SettingValue, rows["MEAL_CUTOFF_TIME"].SettingValue).Should().Be(("08:00", "08:45"));
        rows["MEAL_CUTOFF_TIME"].UpdatedAt.Should().BeAfter(since);
    }

    [Theory]
    [InlineData("IT_B11_104", "25:00", "08:30")]
    [InlineData("IT_B11_105", "8:5", "08:30")]
    [InlineData("IT_B11_106", "09:00", "08:30")]
    public Task Bad_Settings(string caseId, string reminder, string cutoff)
    {
        _ = caseId;
        return Reject("adm", HttpMethod.Put, MealSet, new { reminderTime = reminder, cutoffTime = cutoff }, "400");
    }
}
