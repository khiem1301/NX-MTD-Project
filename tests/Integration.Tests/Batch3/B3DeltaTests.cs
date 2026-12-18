using System.Text.Json;
using ClosedXML.Excel;
using FluentAssertions;
using Integration.Tests.Batch1;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;

namespace Integration.Tests.Batch3;

/// <summary>IT_B3_172–197 — Delta: bỏ route ghi PieceRates, nhập công đoạn theo giá tổng (totalPrice), hệ số bậc (SkillFactors).</summary>
public sealed class B3DeltaTests(ITestOutputHelper output) : B3TestBase(output)
{
    private static readonly HttpMethod Get = HttpMethod.Get, Post = HttpMethod.Post, Put = HttpMethod.Put;
    private static readonly DateOnly Eff = new(2027, 1, 1);
    private const string Key = "TGQD_SKILL_FACTORS";
    private const string Factors = "/api/v1/admin/skill-factors";

    // ------------------------------------------------------------------ route đã xóa

    private async Task NoRouteAsync(Func<Task<Api>> call)
    {
        var r = await call();
        r.Code.Should().BeOneOf(new[] { 404, 405 }, r.ToString());
    }

    [Fact]
    public async Task IT_B3_172_Create_PieceRate_Route_Is_Removed()
    {
        var before = await Snap();
        await NoRouteAsync(() => Acc(Post, AC + "piece-rates", new { OperationId = P.Op2.OperationId, Rate = 2000m, EffectiveDate = Eff }));
        await AssertSame(before);
    }

    [Fact]
    public async Task IT_B3_173_Update_PieceRate_Route_Is_Removed()
    {
        var before = await Snap();
        var rate = await RateAsync(P.PrD1.PieceRateId);
        await NoRouteAsync(() => Acc(Put, AC + $"piece-rates/{rate.PieceRateId}", new { rate.OperationId, Rate = 9999m, rate.EffectiveDate }));
        (await RateAsync(rate.PieceRateId)).Rate.Should().Be(rate.Rate);
        await AssertSame(before);
    }

    [Fact]
    public async Task IT_B3_174_Submit_Routes_Are_Removed()
    {
        var before = await Snap();
        await NoRouteAsync(() => Acc(Post, AC + "piece-rates/submit-many", new { Ids = new[] { P.PrD1.PieceRateId } }));
        await NoRouteAsync(() => Acc(Post, AC + $"piece-rates/{P.PrD1.PieceRateId}/submit"));
        var rate = await RateAsync(P.PrD1.PieceRateId);
        rate.Status.Should().Be("DRAFT");
        rate.SubmittedAt.Should().BeNull();
        await AssertSame(before);
    }

    [Fact]
    public async Task IT_B3_175_Approve_And_Reject_Routes_Are_Removed()
    {
        var before = await Snap();
        var rate = await RateAsync(P.PrP1.PieceRateId);
        await NoRouteAsync(() => Adm(Post, A + $"piece-rates/{rate.PieceRateId}/approve", new { Note = "A" }));
        await NoRouteAsync(() => Adm(Post, A + "piece-rates/approve-many", new { Ids = new[] { rate.PieceRateId } }));
        await NoRouteAsync(() => Adm(Post, A + $"piece-rates/{rate.PieceRateId}/reject", new { Reason = "R" }));
        var now = await RateAsync(rate.PieceRateId);
        (now.Status, now.ApprovedAt, now.DecisionNote).Should().Be((rate.Status, rate.ApprovedAt, rate.DecisionNote));
        await AssertSame(before);
    }

    // ------------------------------------------------------------------ SEED-OP

    /// <summary>Mã hàng ACTIVE chưa có công đoạn; hệ số bậc 2 = 1.0, bậc 3 = 1.2.</summary>
    private async Task<int> SeedOpAsync()
    {
        var product = new Product { ProductCode = "IT-OP-" + Guid.NewGuid().ToString("N")[..8], Status = RecordStatus.Active, CreatedAt = Clock.Now };
        Db.Products.Add(product);
        var setting = await Db.SystemSettings.SingleOrDefaultAsync(s => s.SettingKey == Key);
        if (setting is null) Db.SystemSettings.Add(setting = new SystemSetting { SettingKey = Key, UpdatedAt = Clock.Now });
        setting.SettingValue = "1=1;2=1;3=1.2;4=1.4";
        await Db.SaveChangesAsync();
        return product.ProductId;
    }

    /// <summary>Công đoạn đang dùng, không có trong file (bậc 2, 40 giây).</summary>
    private Task SeedOpXAsync(int productId) => Db.Database.ExecuteSqlAsync($"""
        INSERT INTO dbo.Operation (ProductId, OperationCode, OperationName, StationSequence, TeamType, IsFinalStep, Status, SkillLevel, StandardTimeSec)
        VALUES ({productId}, {"OP-X"}, {"OP-X"}, {(short)90}, {TeamTypes.Sewing}, {false}, {"ACTIVE"}, {(byte)2}, {40m})
        """);

    private static object[] Rows() =>
    [
        OpRow(1, 1, "Bước 1", skill: 2, time: 30m), OpRow(2, 2, "Bước 2", skill: 3, time: 50m), OpRow(3, 3, "Bước 3", skill: 2, time: 20m),
    ];

    private static object[] BrokenRows() =>
    [
        OpRow(1, 1, "Bước 1", skill: 2, time: 30m), OpRow(2, 2, "Bước 2", skill: 3, time: 50m, err: "Ô không đọc được"), OpRow(3, 3, "Bước 3", skill: 2, time: 20m),
    ];

    private static string Q(int productId, string extra) => $"productId={productId}&effectiveDate={Dated(Eff)}{extra}";
    private Task<Api> Preview(int productId, object[] rows, string extra) => Acc(Post, AC + $"operations/import/preview-data?{Q(productId, extra)}", Sheet(rows));
    private Task<Api> Import(int productId, object[] rows, string extra) => Acc(Post, AC + $"operations/import-data?{Q(productId, "&finalStt=3" + extra)}", Sheet(rows));

    private async Task<(int Ops, int Groups, int Rates)> CountsAsync(int productId)
    {
        await using var db = NewDb();
        return (await db.Operations.AsNoTracking().CountAsync(o => o.ProductId == productId),
            await db.OperationGroups.AsNoTracking().CountAsync(g => g.ProductId == productId),
            await db.PieceRates.AsNoTracking().CountAsync(r => db.Operations.Any(o => o.OperationId == r.OperationId && o.ProductId == productId)));
    }

    private async Task<List<(short Seq, PieceRate Rate)>> RatesAsync(int productId)
    {
        await using var db = NewDb();
        var list = await (from o in db.Operations.AsNoTracking()
            join r in db.PieceRates.AsNoTracking() on o.OperationId equals r.OperationId
            where o.ProductId == productId
            orderby o.StationSequence, r.EffectiveDate
            select new { o.StationSequence, Rate = r }).ToListAsync();
        return list.Select(x => ((short)x.StationSequence, x.Rate)).ToList();
    }

    private static List<JsonElement> PreviewRows(Api r) => B1Json.Prop(r.Data, "rows")!.Value.EnumerateArray().OrderBy(x => B1Json.Int(x, "stt")).ToList();
    private static IEnumerable<decimal?> Col(Api r, string name) => PreviewRows(r).Select(x => B1Json.Dec(x, name));
    private static bool HasProblem(Api r) => !string.IsNullOrEmpty(B1Json.Str(r.Data, "rateProblem"));

    // ------------------------------------------------------------------ preview-data

    [Fact]
    public async Task IT_B3_176_Preview_Splits_Total_Price_By_Converted_Time()
    {
        var pid = await SeedOpAsync();
        var before = await CountsAsync(pid);
        var r = await Preview(pid, Rows(), "&totalPrice=11000");
        r.Code.Should().Be(200, r.ToString());
        Col(r, "convertedTime").Should().Equal(30m, 60m, 20m);
        Col(r, "rate").Should().Equal(3000m, 6000m, 2000m);
        B1Json.Dec(r.Data, "totalConvertedTime").Should().Be(110m);
        B1Json.Dec(r.Data, "rateSum").Should().Be(11000m);
        B1Json.Prop(r.Data, "skillFactors")!.Value.GetArrayLength().Should().BeGreaterThan(0);
        HasProblem(r).Should().BeFalse(r.Body);
        (await CountsAsync(pid)).Should().Be(before);
    }

    [Fact]
    public async Task IT_B3_177_Preview_Without_Total_Price_Has_No_Rates()
    {
        var pid = await SeedOpAsync();
        var r = await Preview(pid, Rows(), "");
        r.Code.Should().Be(200, r.ToString());
        Col(r, "convertedTime").Should().Equal(30m, 60m, 20m);
        Col(r, "rate").Should().OnlyContain(v => v == null);
        B1Json.Dec(r.Data, "rateSum").Should().BeNull();
        (await CountsAsync(pid)).Should().Be((0, 0, 0));
    }

    [Fact]
    public async Task IT_B3_178_Preview_Rounds_Each_Row()
    {
        var pid = await SeedOpAsync();
        var rows = new[] { 1, 2, 3 }.Select(i => OpRow(i, i, $"Bước {i}", skill: 2, time: 30m)).ToArray();
        var r = await Preview(pid, rows, "&totalPrice=100");
        r.Code.Should().Be(200, r.ToString());
        Col(r, "rate").Should().Equal(33.33m, 33.33m, 33.33m);
        B1Json.Dec(r.Data, "rateSum").Should().Be(99.99m);
        (await CountsAsync(pid)).Should().Be((0, 0, 0));
    }

    [Fact]
    public async Task IT_B3_179_Preview_With_Error_Row_Has_No_Rates()
    {
        var pid = await SeedOpAsync();
        var r = await Preview(pid, BrokenRows(), "&totalPrice=11000");
        r.Code.Should().Be(200, r.ToString());
        B1Json.Int(r.Data, "errorCount").Should().BeGreaterThanOrEqualTo(1);
        Col(r, "rate").Should().OnlyContain(v => v == null);
        HasProblem(r).Should().BeFalse(r.Body);   // đặc tả mới: dòng lỗi không còn gắn cờ rateProblem, chỉ tính errorCount và không chia giá
        (await CountsAsync(pid)).Should().Be((0, 0, 0));
    }

    [Fact]
    public async Task IT_B3_180_Preview_Includes_Operations_Outside_File()
    {
        var pid = await SeedOpAsync();
        await SeedOpXAsync(pid);
        var before = await CountsAsync(pid);
        var r = await Preview(pid, Rows(), "&totalPrice=15000&replace=false");
        r.Code.Should().Be(200, r.ToString());
        B1Json.Prop(r.Data, "outsideFile")!.Value.EnumerateArray().Select(x => x.GetString()!).Should().Contain(x => x.Contains("OP-X"));
        B1Json.Dec(r.Data, "totalConvertedTime").Should().Be(150m);
        Col(r, "rate").Should().Equal(3000m, 6000m, 2000m);
        (await CountsAsync(pid)).Should().Be(before);
    }

    // ------------------------------------------------------------------ import-data

    private async Task AssertImportedAsync(int pid, Api r, string status)
    {
        r.Code.Should().Be(200, r.ToString());
        B1Json.Int(r.Data, "created").Should().Be(3);
        B1Json.Int(r.Data, "rateCreated").Should().Be(3);
        var rates = await RatesAsync(pid);
        rates.Select(x => x.Rate.Rate).Should().Equal(3000m, 6000m, 2000m);
        rates.Should().OnlyContain(x => x.Rate.Status == status && x.Rate.EffectiveDate == Eff);
    }

    [Fact]
    public async Task IT_B3_181_Import_Creates_Draft_Rates()
    {
        var pid = await SeedOpAsync();
        var r = await Import(pid, Rows(), "&totalPrice=11000&submitRates=false");
        await AssertImportedAsync(pid, r, "DRAFT");
        (await RatesAsync(pid)).Should().OnlyContain(x => x.Rate.SubmittedAt == null);
    }

    [Fact]
    public async Task IT_B3_182_Import_With_Submit_Creates_Pending_Rates()
    {
        var pid = await SeedOpAsync();
        var r = await Import(pid, Rows(), "&totalPrice=11000&submitRates=true");
        await AssertImportedAsync(pid, r, "PENDING_APPROVAL");
        (await RatesAsync(pid)).Should().OnlyContain(x => x.Rate.SubmittedAt != null);
    }

    [Fact]
    public async Task IT_B3_183_Import_Rates_Operations_Outside_File()
    {
        var pid = await SeedOpAsync();
        await SeedOpXAsync(pid);
        var r = await Import(pid, Rows(), "&totalPrice=15000&replace=false");
        r.Code.Should().Be(200, r.ToString());
        B1Json.Int(r.Data, "rateCreated").Should().Be(4);
        var opx = (await RatesAsync(pid)).Single(x => x.Seq == 90).Rate;
        (opx.Rate, opx.EffectiveDate).Should().Be((4000m, Eff));
    }

    private async Task AssertBadTotalAsync(string total)
    {
        var pid = await SeedOpAsync();
        var preview = await Preview(pid, Rows(), "&totalPrice=" + total);
        preview.ShouldNotBeServerError();
        if (preview.Code != 400) HasProblem(preview).Should().BeTrue(preview.Body);
        var import = await Import(pid, Rows(), "&totalPrice=" + total);
        import.Code.Should().Be(400, import.ToString());
        (await CountsAsync(pid)).Rates.Should().Be(0);
    }

    [Fact]
    public Task IT_B3_184_Zero_Total_Price_Is_Rejected() => AssertBadTotalAsync("0");

    [Fact]
    public async Task IT_B3_185_Negative_Total_Price_Is_Rejected()
    {
        var pid = await SeedOpAsync();
        var r = await Import(pid, Rows(), "&totalPrice=-1000");
        r.Code.Should().Be(400, r.ToString());
        (await CountsAsync(pid)).Rates.Should().Be(0);
    }

    [Fact]
    public async Task IT_B3_186_Total_Price_Without_EffectiveDate_Is_Rejected()
    {
        var pid = await SeedOpAsync();
        var r = await Acc(Post, AC + $"operations/import-data?productId={pid}&totalPrice=11000", Sheet(Rows()));
        r.Code.Should().Be(400, r.ToString());
        (await CountsAsync(pid)).Rates.Should().Be(0);
    }

    [Fact]
    public async Task IT_B3_187_Reimport_Same_Date_Never_Duplicates()
    {
        var pid = await SeedOpAsync();
        var first = await Import(pid, Rows(), "&totalPrice=11000");
        first.Code.Should().Be(200, first.ToString());
        var r = await Import(pid, Rows(), "&totalPrice=22000");
        r.Code.Should().BeOneOf(new[] { 200, 400, 409 }, r.ToString());
        var rates = await RatesAsync(pid);
        rates.Select(x => (x.Rate.OperationId, x.Rate.EffectiveDate)).Should().OnlyHaveUniqueItems();
        if (r.Code == 200)
        {
            B1Json.Int(r.Data, "rateUpdated").Should().Be(3);
            rates.Select(x => x.Rate.Rate).Should().Equal(6000m, 12000m, 4000m);
        }
        else rates.Select(x => x.Rate.Rate).Should().Equal(3000m, 6000m, 2000m);
    }

    [Fact]
    public async Task IT_B3_188_Row_Without_Skill_Level()
    {
        var pid = await SeedOpAsync();
        var rows = new[] { Rows()[0], Rows()[1], OpRow(3, 3, "Bước 3", time: 20m) };
        var r = await Preview(pid, rows, "&totalPrice=11000");
        r.ShouldNotBeServerError();
        r.Code.Should().Be(200, r.ToString());
        (B1Json.Dec(PreviewRows(r)[2], "convertedTime") is null || HasProblem(r)).Should().BeTrue(r.Body);
        (await CountsAsync(pid)).Should().Be((0, 0, 0));
    }

    [Fact]
    public async Task IT_B3_189_Import_File_With_Total_Price()
    {
        var pid = await SeedOpAsync();
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Công đoạn");
        object[][] cells = [["STT", "BƯỚC CÔNG VIỆC", "BẬC", "TGCT"], [1, "Bước 1", 2, 30], [2, "Bước 2", 3, 50], [3, "Bước 3", 2, 20]];
        for (var i = 0; i < cells.Length; i++)
            for (var j = 0; j < 4; j++)
                ws.Cell(i + 1, j + 1).Value = cells[i][j] is int n ? n : (XLCellValue)(string)cells[i][j];
        using var ms = new MemoryStream();
        wb.SaveAs(ms);

        var r = await UploadXlsxAsync(AC + $"operations/import?{Q(pid, "&totalPrice=11000&submitRates=false&finalStt=3")}", await TkAcc(), ms.ToArray(), "ops.xlsx");

        await AssertImportedAsync(pid, r, "DRAFT");
    }

    [Fact]
    public async Task IT_B3_190_Error_Row_With_Total_Price_Rolls_Back()
    {
        var pid = await SeedOpAsync();
        var r = await Import(pid, BrokenRows(), "&totalPrice=11000");
        r.Code.Should().Be(400, r.ToString());
        (await CountsAsync(pid)).Should().Be((0, 0, 0));
    }

    // ------------------------------------------------------------------ SkillFactors

    private async Task<string?> SettingAsync()
    {
        await using var db = NewDb();
        return await db.SystemSettings.AsNoTracking().Where(s => s.SettingKey == Key).Select(s => s.SettingValue).SingleOrDefaultAsync();
    }

    private static List<JsonElement> FactorList(Api r) => B1Json.Prop(r.Data, "factors")!.Value.EnumerateArray().ToList();
    private static object Body(params (int Level, decimal Factor)[] f) => new { Factors = f.Select(x => new { SkillLevel = x.Level, x.Factor }).ToArray() };

    [Fact]
    public async Task IT_B3_191_Admin_Reads_Skill_Factors()
    {
        var before = await SettingAsync();
        var r = await Adm(Get, Factors);
        r.Code.Should().Be(200, r.ToString());
        var list = FactorList(r);
        list.Should().NotBeEmpty();
        list.Should().OnlyContain(x => B1Json.Int(x, "skillLevel") != null && B1Json.Dec(x, "factor") != null);
        (await SettingAsync()).Should().Be(before);
    }

    [Fact]
    public async Task IT_B3_192_Admin_Updates_Skill_Factor()
    {
        // Chốt Spec: phải gửi đủ các bậc, đánh số liên tiếp từ 1.
        var all = FactorList(await Adm(Get, Factors))
            .Select(x => ((int)B1Json.Int(x, "skillLevel")!, (int)B1Json.Int(x, "skillLevel")! == 3 ? 1.5m : (decimal)B1Json.Dec(x, "factor")!))
            .ToArray();
        var r = await Adm(Put, Factors, Body(all));
        r.Code.Should().Be(200, r.ToString());
        var get = await Adm(Get, Factors);
        B1Json.Dec(FactorList(get).Single(x => B1Json.Int(x, "skillLevel") == 3), "factor").Should().Be(1.5m);
        (await SettingAsync()).Should().Contain("3=1.5");
    }

    [Fact]
    public async Task IT_B3_193_Preview_Uses_Updated_Skill_Factor()
    {
        var pid = await SeedOpAsync();
        await Db.SystemSettings.Where(s => s.SettingKey == Key).ExecuteUpdateAsync(u => u.SetProperty(s => s.SettingValue, "1=1;2=1;3=1.5;4=1.6"));
        var r = await Preview(pid, Rows(), "&totalPrice=11000");
        r.Code.Should().Be(200, r.ToString());
        Col(r, "convertedTime").Should().Equal(30m, 75m, 20m);
        B1Json.Dec(r.Data, "totalConvertedTime").Should().Be(125m);
        Col(r, "rate").Should().Equal(2640m, 6600m, 1760m);
        (await CountsAsync(pid)).Should().Be((0, 0, 0));
    }

    [Fact]
    public async Task IT_B3_194_Non_Positive_Factor_Is_Rejected()
    {
        var before = await SettingAsync();
        foreach (var factor in new[] { 0m, -1m })
        {
            var r = await Adm(Put, Factors, Body((3, factor)));
            r.Code.Should().Be(400, r.ToString());
        }

        (await SettingAsync()).Should().Be(before);
    }

    [Fact]
    public async Task IT_B3_195_Empty_Factor_List()
    {
        var before = await SettingAsync();
        var r = await Adm(Put, Factors, Body());
        r.ShouldNotBeServerError();
        r.Code.Should().BeOneOf(new[] { 200, 400 }, r.ToString());
        if (r.Code == 400) (await SettingAsync()).Should().Be(before);
        else Note($"PUT factors=[] → 200, SettingValue={await SettingAsync()}");
    }

    [Fact]
    public async Task IT_B3_196_Accountant_Cannot_Use_Skill_Factors()
    {
        var before = await SettingAsync();
        foreach (var r in new[] { await Acc(Get, Factors), await Acc(Put, Factors, Body((3, 1.5m))) })
            r.Code.Should().Be(403, r.ToString());
        (await SettingAsync()).Should().Be(before);
    }

    [Fact]
    public async Task IT_B3_197_Anonymous_Cannot_Read_Skill_Factors()
    {
        var before = await SettingAsync();
        var r = await GetAsync(Factors, null);
        r.Code.Should().Be(401, r.ToString());
        (await SettingAsync()).Should().Be(before);
    }
}
