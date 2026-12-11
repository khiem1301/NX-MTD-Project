using System.Net.Http.Headers;
using System.Text.Json;
using FluentAssertions;
using Integration.Tests.Batch1;
using Integration.Tests.Infrastructure;
using Integration.Tests.Seed;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Infrastructure.Data;
using Xunit.Abstractions;
using static Integration.Tests.Batch12.B12Url;

namespace Integration.Tests.Batch12;

/// <summary>
/// IT_B12_018, 031, 064, 077, 078, 128 — ca đồng thời (commit thật, lặp 6 lần). Dùng các tháng 2025-xx chưa tồn tại thay cho 2026-11
/// để không đụng kỳ kế toán có sẵn trong Test DB.
/// </summary>
public sealed class B12ConcurrencyTests(ITestOutputHelper output) : ItConcurrentTestBase(output)
{
    private static readonly HttpMethod P = HttpMethod.Post;
    private TestDataSeeder _seeder = null!;

    protected override string[] ExtraRootTables =>
        ["PayslipItem", "Payslip", "Payroll", "MonthlyCost", "Attachment", "OrderPayment", "AccountingPeriod"];

    protected override async Task OnSeededAsync(TestDataSeeder seeder, NxMtdDbContext seedDb)
    {
        await base.OnSeededAsync(seeder, seedDb);
        _seeder = seeder;
    }

    private async Task<string> MonthAsync(int round)
    {
        var month = $"2025-{round + 1:00}";
        (await Q(db => db.AccountingPeriods.AnyAsync(x => x.PeriodMonth == month))).Should().BeFalse($"tiền đề: kỳ {month} chưa tồn tại");
        return month;
    }

    private async Task<(B12Order Order, string Ver)> OrderAsync(bool withFinal)
    {
        var o = await _seeder.Order12Async(B);
        if (withFinal)
        {
            await using var db = NewDb();
            var row = await db.CustomerOrders.SingleAsync(x => x.OrderId == o.O.OrderId);
            row.FinalAmount = 9_500_000m;
            row.FinalAmountReason = "x";
            row.FinalAmountSetAt = Clock.Now.AddHours(-1);
            await db.SaveChangesAsync();
        }

        var ver = await Q(db => db.CustomerOrders.Where(x => x.OrderId == o.O.OrderId).Select(x => x.RowVer).SingleAsync());
        return (o, Convert.ToBase64String(ver));
    }

    [Fact]
    public async Task IT_B12_018_Concurrent_Final_Amount()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var (o, ver) = await OrderAsync(false);
            var url = $"{Pay}/{o.O.OrderId}/final-amount";
            var res = await Race(("acc", HttpMethod.Put, url, new { amount = 100, reason = "a", rowVer = ver }),
                ("acc", HttpMethod.Put, url, new { amount = 200, reason = "b", rowVer = ver }));
            OneWinner(res, 409);
            var row = await Q(db => db.CustomerOrders.AsNoTracking().SingleAsync(x => x.OrderId == o.O.OrderId));
            row.FinalAmount.Should().Be(IsSuccess(res[0]) ? 100m : 200m, $"vòng {round}");
            row.FinalAmountSetAt.Should().NotBeNull();
        }
    }

    [Fact]
    public async Task IT_B12_031_Concurrent_Payment()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var (o, ver) = await OrderAsync(true);
            var url = $"{Pay}/{o.O.OrderId}/payments";
            object body = new { paymentDate = T, amount = 1000, paymentMethod = "Cash", rowVer = ver };
            var res = await Race(("acc", P, url, body), ("acc", P, url, body));
            OneWinner(res, 409);
            (await Q(db => db.OrderPayments.CountAsync(x => x.OrderId == o.O.OrderId))).Should().Be(1, $"vòng {round}");
        }
    }

    private async Task<Api> Import(string token, string month, byte[] content)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        form.Add(file, "file", "luong.xlsx");
        var req = new HttpRequestMessage(P, $"{Pr}/import?periodMonth={month}") { Content = form };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var res = await Client.SendAsync(req);
        var text = await res.Content.ReadAsStringAsync();
        return new Api { Status = res.StatusCode, Body = text, Root = JsonDocument.Parse(text).RootElement.Clone(), IsJson = true };
    }

    [Fact]
    public async Task IT_B12_064_Concurrent_Payroll_Import()
    {
        var token = await Token("acc");
        var content = B12Files.PayrollOk();
        for (var round = 0; round < Rounds; round++)
        {
            var month = await MonthAsync(round);
            var res = await RaceAsync(() => Import(token, month, content), () => Import(token, month, content));
            AssertRaceNoServerError(res);
            res.Count(IsSuccess).Should().BeGreaterThanOrEqualTo(1, Summary(res));
            res.Should().OnlyContain(r => r.Code == 200 || (r.Code == 409 && r.ErrorCode == "COMMON_DUPLICATE"), Summary(res));
            (await Q(db => db.AccountingPeriods.CountAsync(x => x.PeriodMonth == month))).Should().Be(1);
            (await Q(db => db.Payrolls.CountAsync(x => x.Period.PeriodMonth == month))).Should().Be(1, $"vòng {round}");
            var employees = await Q(db => db.Payslips.Where(x => x.Payroll.Period.PeriodMonth == month).Select(x => x.EmployeeId).ToListAsync());
            employees.Should().OnlyHaveUniqueItems();
        }
    }

    private async Task<int> PendingPayrollAsync(string month)
    {
        var period = await _seeder.UpsertPeriodAsync8(month, "OPEN");
        return (await _seeder.Payroll12Async(period.PeriodId, "PENDING_APPROVAL", default, (S0.W1.EmployeeId, 1_000m))).PayrollId;
    }

    [Fact]
    public async Task IT_B12_077_Concurrent_Approve()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var id = await PendingPayrollAsync(await MonthAsync(round));
            var audit = await LastAuditIdAsync();
            var url = $"{AdPr}/{id}/approve";
            var res = await Race(("adm", P, url, null), ("adm", P, url, null));
            OneWinner(res, 409);
            (await Q(db => db.Payrolls.CountAsync(x => x.PayrollId == id && x.Status == "APPROVED" && x.ApprovedAt != null))).Should().Be(1);
            var logs = await Q(db => db.AuditLogs.AsNoTracking().Where(x => x.AuditLogId > audit && x.Action == "APPROVE").ToListAsync());
            logs.Should().HaveCount(1, $"vòng {round}: đúng 1 dòng AuditLog approve");
        }
    }

    [Fact]
    public async Task IT_B12_078_Concurrent_Withdraw_And_Approve()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var month = await MonthAsync(round);
            var id = await PendingPayrollAsync(month);
            var res = await Race(("acc", P, $"{Pr}/{id}/withdraw", null), ("adm", P, $"{AdPr}/{id}/approve", null));
            OneWinner(res, 409);
            var status = await Q(db => db.Payrolls.Where(x => x.PayrollId == id).Select(x => x.Status).SingleAsync());
            var period = await Q(db => db.AccountingPeriods.Where(x => x.PeriodMonth == month).Select(x => x.Status).SingleAsync());
            (status, period).Should().Be(IsSuccess(res[0]) ? ("DRAFT", "OPEN") : ("APPROVED", "LOCKED"), $"vòng {round}");
        }
    }

    [Fact]
    public async Task IT_B12_128_Concurrent_Cost_Import()
    {
        object Row(int n, string category, int amount) => new { rowNumber = n, costCategoryCode = category, costType = "FIXED", amount };
        for (var round = 0; round < Rounds; round++)
        {
            var month = await MonthAsync(round);
            var period = await _seeder.UpsertPeriodAsync8(month, "OPEN");
            var url = Cost + "/import/rows";
            var res = await Race(("acc", P, url, new { periodMonth = month, rows = new[] { Row(1, "UTILITIES", 1), Row(2, "OTHER", 1) } }),
                ("acc", P, url, new { periodMonth = month, rows = new[] { Row(1, "UTILITIES", 2), Row(2, "PREMISES", 2) } }));
            AssertRaceNoServerError(res);
            res.Count(IsSuccess).Should().BeGreaterThanOrEqualTo(1, Summary(res));
            res.Should().OnlyContain(r => r.Code == 200 || r.Code == 409, Summary(res));
            var rows = await Q(db => db.MonthlyCosts.AsNoTracking().Where(x => x.PeriodId == period.PeriodId).ToListAsync());
            rows.Should().HaveCount(2, $"vòng {round}");
            rows.Select(x => x.Amount).Distinct().Should().HaveCount(1, "không lẫn dòng hai bộ");
        }
    }
}
