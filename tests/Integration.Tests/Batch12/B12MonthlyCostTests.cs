using FluentAssertions;
using Integration.Tests.Batch1;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;
using static Integration.Tests.Batch12.B12Url;

namespace Integration.Tests.Batch12;

/// <summary>IT_B12_103–127, 129–131 — chi phí tháng.</summary>
public sealed class B12MonthlyCostTests(ITestOutputHelper output) : B12TestBase(output)
{
    private object?[] Meals(int amount = 1_000_000) => ["MEALS", "FIXED", null, amount, null, null];
    private static object?[] Utilities(object? amount = null) => ["UTILITIES", "FIXED", null, amount ?? 2_000_000, null, null];
    private byte[] CostOk() => B12Files.Costs(Meals(), Utilities(), ["SCRAP", "VARIABLE", B.Pr1.ProductCode, 300_000, 10, null]);

    private Task<List<MonthlyCost>> Costs(string month = M11) =>
        Q(db => db.MonthlyCosts.AsNoTracking().Where(x => db.AccountingPeriods.Any(p => p.PeriodId == x.PeriodId && p.PeriodMonth == month)).OrderBy(x => x.MonthlyCostId).ToListAsync());

    /// <summary>Kỳ 2026-11 OPEN đã có 1 dòng chi phí cũ.</summary>
    private async Task OldDataAsync()
    {
        var p = await Seeder.UpsertPeriodAsync8(M11, "OPEN");
        Db.MonthlyCosts.Add(new MonthlyCost { PeriodId = p.PeriodId, CostCategoryCode = "OTHER", CostType = "FIXED", Amount = 111m, ImportedAt = Clock.Now });
        await Db.SaveChangesAsync();
    }

    /// <summary>File không còn dòng hợp lệ nào: app trả 409 MONTHLY_COST_EXCEL_EMPTY.</summary>
    private const string NoValidRow = "409:MONTHLY_COST_EXCEL_EMPTY";

    private async Task Rejected(byte[]? file, string? month = M11, string name = "chiphi.xlsx", bool invalidFile = false, string expected = "400")
    {
        var before = await Snap();
        var r = await ImportCost(file, month, name);
        Expect(r, expected);
        if (invalidFile) r.ErrorCode.Should().BeOneOf(["ImportFileInvalid", "IMPORT_FILE_INVALID"], r.ToString());
        await Same(before);
    }

    [Fact]
    public async Task IT_B12_103_Template()
    {
        var before = await Snap();
        var (res, _) = await SendAsAsync("acc", G, Cost + "/template", null);
        ((int)res.StatusCode).Should().Be(200);
        res.Content.Headers.ContentType!.MediaType.Should().Contain("spreadsheetml");
        await Same(before);
    }

    [Fact]
    public async Task IT_B12_104_Preview()
    {
        await Seeder.UpsertPeriodAsync8(M11, "OPEN");
        var before = await Snap();
        var r = Ok(await ImportCost(CostOk(), path: "/import/preview"));
        r.Data.GetProperty("rows").EnumerateArray().Select(e => JStr(e, "rowStatus")).Should().Equal("Valid", "Valid", "Valid");
        await Same(before);
    }

    [Fact]
    public async Task IT_B12_105_Import()
    {
        var period = await Seeder.UpsertPeriodAsync8(M11, "OPEN");
        Ok(await ImportCost(CostOk()));
        var rows = await Costs();
        rows.Should().HaveCount(3);
        rows.Single(x => x.CostCategoryCode == "MEALS").Should().Match<MonthlyCost>(x => x.CostType == "FIXED" && x.ProductId == null);
        rows.Single(x => x.CostCategoryCode == "SCRAP").Should().Match<MonthlyCost>(x => x.CostType == "VARIABLE" && x.ProductId == B.Pr1.ProductId);
        rows.Should().OnlyContain(x => x.ImportedAt != default);
        (await Files("ACCOUNTING_PERIOD", period.PeriodId)).Should().Contain(x => x.Purpose == "IMPORT_FILE");
    }

    [Fact]
    public async Task IT_B12_106_Replace()
    {
        await Seeder.UpsertPeriodAsync8(M11, "OPEN");
        Ok(await ImportCost(CostOk()));
        var old = (await Costs()).Select(x => x.MonthlyCostId).ToList();
        Ok(await ImportCost(B12Files.Costs(Meals(5), Utilities(6))));
        var rows = await Costs();
        rows.Select(x => x.Amount).Should().BeEquivalentTo(new[] { 5m, 6m });
        rows.Select(x => x.MonthlyCostId).Should().NotIntersectWith(old);
    }

    [Theory]
    [InlineData("IT_B12_107", "SCRAP", "VARIABLE", null, "1000", 0, 0)]
    [InlineData("IT_B12_109", "TRAVEL", "FIXED", null, "1000", 0, 0)]
    [InlineData("IT_B12_110", "OTHER", "FIXED", null, "-1", 0, 0)]
    [InlineData("IT_B12_112", "OTHER", "FIXED", null, "1000", 301, 0)]
    [InlineData("IT_B12_113", "SCRAP", "VARIABLE", "KHONG_CO", "1000", 0, 0)]
    public async Task Import_Bad_Row(string caseId, string category, string type, string? product, string amount, int noteLength, int unused)
    {
        _ = (caseId, unused);
        await OldDataAsync();
        await Rejected(B12Files.Costs([category, type, product, int.Parse(amount), null, noteLength > 0 ? Str(noteLength) : null]), expected: NoValidRow);
    }

    [Fact]
    public async Task IT_B12_108_Duplicate_Rows()
    {
        await OldDataAsync();
        var file = B12Files.Costs(Utilities(), Utilities(5));
        var preview = Ok(await ImportCost(file, path: "/import/preview"));
        preview.Data.GetProperty("rows").EnumerateArray().Select(e => JStr(e, "rowStatus")).Should().Contain("Duplicate");
        Ok(await ImportCost(file)); // chỉ dòng hợp lệ đầu tiên được nhập
        (await Costs()).Where(x => x.CostCategoryCode == "UTILITIES").Should().ContainSingle().Which.Amount.Should().Be(2_000_000m);
    }

    [Fact]
    public async Task IT_B12_111_Zero_Amount()
    {
        await OldDataAsync();
        Ok(await ImportCost(B12Files.Costs(Utilities(0))));
        (await Costs()).Should().ContainSingle().Which.Amount.Should().Be(0m);
    }

    [Fact]
    public async Task IT_B12_114_Fixed_With_Product()
    {
        await OldDataAsync();
        var r = await ImportCost(B12Files.Costs(["UTILITIES", "FIXED", B.Pr1.ProductCode, 1000, null, null]));
        Expect(r, NoValidRow);
        (await Costs()).Should().ContainSingle().Which.CostCategoryCode.Should().Be("OTHER");
    }

    [Fact]
    public async Task IT_B12_115_Negative_Quantity()
    {
        await OldDataAsync();
        await Rejected(B12Files.Costs(["UTILITIES", "FIXED", null, 1000, -5, null]), expected: NoValidRow);
    }

    [Fact]
    public async Task IT_B12_116_Locked_Month()
    {
        var before = await Snap();
        Expect(await ImportCost(B12Files.Costs(Utilities()), M10), "409");
        await Same(before);
    }

    [Fact]
    public async Task IT_B12_117_Meals_Discrepancy()
    {
        await Seeder.UpsertPeriodAsync8(M11, "OPEN");
        var day = T.AddDays(-5);
        var meal = await Db.DailyMeals.SingleOrDefaultAsync(x => x.MealDate == day);
        if (meal is null) Db.DailyMeals.Add(meal = new DailyMeal { MealDate = day });
        (meal.Status, meal.ClosedAt, meal.OfficeCount, meal.MealPrice) = ("CLOSED", Clock.Now, 100, 30_000m);
        await Db.SaveChangesAsync();
        var r = Ok(await ImportCost(B12Files.Costs(Meals(2_500_000))));
        B1Json.Bool(r.Data.GetProperty("mealsReconciliation"), "hasDiscrepancy").Should().BeTrue();
        (await Costs()).Single(x => x.CostCategoryCode == "MEALS").Amount.Should().Be(2_500_000m);
    }

    [Theory]
    [InlineData("IT_B12_118", null, "chiphi.xlsx")]
    [InlineData("IT_B12_119", "", "chiphi.xlsx")]
    [InlineData("IT_B12_120", "MEALS,FIXED,1000", "chiphi.csv")]
    public async Task Import_Bad_File(string caseId, string? text, string name)
    {
        _ = caseId;
        await Rejected(text is null ? null : System.Text.Encoding.UTF8.GetBytes(text), name: name, invalidFile: true);
    }

    [Fact]
    public Task IT_B12_121_Missing_Period() => Rejected(B12Files.Costs(Utilities()), null);

    private static object Row(object? amount = null, string? parseError = null) =>
        new { rowNumber = 1, costCategoryCode = "UTILITIES", costType = "FIXED", amount = amount ?? 2_000_000, parseError };

    private static object Rows(params object[] rows) => new { periodMonth = M11, rows };

    [Fact]
    public async Task IT_B12_122_Rows_Preview()
    {
        var before = await Snap();
        var r = Ok(await Post("acc", Cost + "/import/rows/preview", Rows(Row())));
        r.Data.GetProperty("rows").EnumerateArray().Select(e => JStr(e, "rowStatus")).Should().Equal("Valid");
        await Same(before);
    }

    [Fact]
    public async Task IT_B12_123_Rows_Import()
    {
        await OldDataAsync();
        Ok(await Post("acc", Cost + "/import/rows", Rows(Row())));
        var row = (await Costs()).Should().ContainSingle().Subject;
        (row.CostCategoryCode, row.Amount).Should().Be(("UTILITIES", 2_000_000m));
    }

    [Fact]
    public Task IT_B12_124_Rows_Without_Period() => Reject("acc", P, Cost + "/import/rows", new { rows = new[] { Row() } }, "400");

    [Fact]
    public Task IT_B12_125_Rows_With_ParseError() => Reject("acc", P, Cost + "/import/rows", Rows(Row(parseError: "Ô tiền không hợp lệ")), NoValidRow);

    [Fact]
    public async Task IT_B12_126_Empty_Rows()
    {
        await OldDataAsync();
        var r = await Post("acc", Cost + "/import/rows", Rows());
        Expect(r, NoValidRow);
        (await Costs()).Should().HaveCount(1);
    }

    [Fact]
    public async Task IT_B12_127_Rows_Overflow_Rolls_Back()
    {
        await OldDataAsync();
        // Dòng tràn số bị loại, dòng hợp lệ vẫn được nhập.
        Ok(await Post("acc", Cost + "/import/rows",
            "{\"periodMonth\":\"2026-11\",\"rows\":[{\"rowNumber\":1,\"costCategoryCode\":\"UTILITIES\",\"costType\":\"FIXED\",\"amount\":1000}," +
            "{\"rowNumber\":2,\"costCategoryCode\":\"OTHER\",\"costType\":\"FIXED\",\"amount\":1e17}]}"));
        (await Costs()).Should().ContainSingle().Which.Amount.Should().Be(1000m);
    }

    [Fact]
    public async Task IT_B12_129_List()
    {
        await OldDataAsync();
        Ok(await Post("acc", Cost + "/import/rows", Rows(Row())));
        var r = await Read("acc", $"{Cost}?periodMonth={M11}");
        var ids = r.Data.GetProperty("items").EnumerateArray().Select(e => JInt(e, "monthlyCostId")).ToList();
        ids.Should().BeEquivalentTo((await Costs()).Select(x => (int?)x.MonthlyCostId));
    }

    [Theory]
    [InlineData("IT_B12_130", "adm", "POST", Cost + "/import?periodMonth=2026-11")]
    [InlineData("IT_B12_131", "wk", "GET", Cost + "?periodMonth=2026-11")]
    public Task Cost_Rbac(string caseId, string who, string method, string url)
    {
        _ = caseId;
        return Rbac(who, new HttpMethod(method), url, null, 403);
    }
}
