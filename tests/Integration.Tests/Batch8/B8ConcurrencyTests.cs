using FluentAssertions;
using Integration.Tests.Infrastructure;
using Integration.Tests.Seed;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Infrastructure.Data;
using Xunit.Abstractions;
using static Integration.Tests.Batch8.B8Url;

namespace Integration.Tests.Batch8;

/// <summary>IT_B8_024, 025, 037, 080, 114 — ca đồng thời (commit thật, lặp 6 lần).</summary>
public sealed class B8ConcurrencyTests(ITestOutputHelper output) : ItConcurrentTestBase(output)
{
    private static readonly HttpMethod P = HttpMethod.Post;
    private B8Context _k = null!;

    protected override string[] ExtraRootTables =>
        ["StocktakeLine", "Stocktake", "OperationAssignment", "Operation", "WorkOrder", "MaterialReturnLine", "MaterialReturn", "MaterialIssueLine", "MaterialIssue", "MaterialReceiptLine", "MaterialReceipt", "Request"];

    protected override async Task OnSeededAsync(TestDataSeeder seeder, NxMtdDbContext seedDb)
    {
        await base.OnSeededAsync(seeder, seedDb);
        _k = await seeder.SeedBatch8BaseAsync(B, S0);
    }

    private object IssueBody(int materialId, decimal qty) => new
    {
        WarehouseType = "MATERIAL", OrderId = _k.O1.OrderId, ReceivingTeamId = S0.TCut01.TeamId, IssueDate = T,
        Lines = new[] { new { MaterialId = materialId, IssuedQty = qty } },
    };

    private Task<decimal> OnHand(int materialId) => Q(db => B8Data.OnHandAsync(db, materialId));

    [Theory]
    [InlineData("IT_B8_133", "DELETE")]
    [InlineData("IT_B8_134", "UPDATE")]
    [InlineData("IT_B8_135", "INSERT")]
    [InlineData("IT_B8_136", "DUPLICATE")]
    public async Task Direct_Sql_Is_Blocked(string caseId, string kind)
    {
        _ = caseId;
        var row = await Q(db => db.StockTransactions.AsNoTracking().OrderByDescending(x => x.StockTransactionId)
            .FirstAsync(x => x.StockBalance.MaterialId == _k.M1.MaterialId));
        var tables = new[] { "StockBalance", "StockTransaction" };
        var before = await Q(db => ItSql.HashAsync(db, tables));
        var sql = kind switch
        {
            "DELETE" => $"DELETE FROM dbo.StockTransaction WHERE StockTransactionId = {row.StockTransactionId}",
            "UPDATE" => $"UPDATE dbo.StockTransaction SET QtyChange = 1 WHERE StockTransactionId = {row.StockTransactionId}",
            "INSERT" => "INSERT dbo.StockTransaction (StockBalanceId, SourceDocType, SourceDocId, QtyChange, BalanceAfter, TransactionDate) " +
                        $"VALUES ({row.StockBalanceId}, 'STOCKTAKE', {_k.O1.OrderId}, 1, 1, '2026-11-24')",
            _ => $"INSERT dbo.StockBalance (WarehouseType, MaterialId, OnHandQty) VALUES ('MATERIAL', {_k.M1.MaterialId}, 0)",
        };
        var act = async () => { await using var db = NewDb(); await db.Database.ExecuteSqlRawAsync(sql); };
        await act.Should().ThrowAsync<Exception>("DB phải chặn");
        (await Q(db => ItSql.HashAsync(db, tables))).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task IT_B8_024_Ten_Concurrent_Creates_Have_Unique_Codes()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var before = await Q(db => db.MaterialIssues.CountAsync(x => x.OrderId == _k.O1.OrderId));
            var res = await Race(Enumerable.Range(0, 10).Select(_ => ("wk", P, WkI, (object?)IssueBody(_k.M2.MaterialId, 10))).ToArray());
            AssertRaceNoServerError(res);
            res.Should().OnlyContain(r => r.Code == 200 || (r.Code == 409 && r.ErrorCode == "COMMON_DUPLICATE"), Summary(res));
            var rows = await Q(db => db.MaterialIssues.AsNoTracking().Where(x => x.OrderId == _k.O1.OrderId).Select(x => x.IssueCode).ToListAsync());
            (rows.Count - before).Should().Be(res.Count(IsSuccess), "vòng " + round);
            rows.Should().OnlyHaveUniqueItems();
            // trả chỗ giữ để vòng sau không cạn tồn khả dụng
            await using var db = NewDb();
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.MaterialIssue SET Status = 'REJECTED', RejectReason = N'dọn vòng' WHERE OrderId = {_k.O1.OrderId} AND Status = 'PENDING_RECEIPT'");
        }
    }

    [Fact]
    public async Task IT_B8_025_Two_Creates_Cannot_Over_Reserve()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var res = await Race(("wk", P, WkI, IssueBody(_k.M1.MaterialId, 300)), ("wk", P, WkI, IssueBody(_k.M1.MaterialId, 300)));
            AssertRaceNoServerError(res);
            res.Count(IsSuccess).Should().BeLessThanOrEqualTo(1, Summary(res));
            res.Where(r => !IsSuccess(r)).Should().OnlyContain(r => r.Code == 400 || r.Code == 409, Summary(res));
            var reserved = await Q(db => db.MaterialIssueLines.Where(x => x.MaterialId == _k.M1.MaterialId && x.MaterialIssue.Status == "PENDING_RECEIPT").SumAsync(x => (decimal?)x.IssuedQty));
            (reserved ?? 0).Should().BeLessThanOrEqualTo(500, "vòng " + round);
            await using var db = NewDb();
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.MaterialIssue SET Status = 'REJECTED', RejectReason = N'dọn vòng' WHERE OrderId = {_k.O1.OrderId} AND Status = 'PENDING_RECEIPT'");
        }
    }

    [Fact]
    public async Task IT_B8_037_Concurrent_Confirm_Issue()
    {
        for (var round = 0; round < Rounds; round++)
        {
            await using var db = NewDb();
            var (i, l) = await B8Data.IssueAsync(db, _k, S0.TCut01.TeamId, S0.Wh.EmployeeId, (_k.M1.MaterialId, 50m));
            var start = await OnHand(_k.M1.MaterialId);
            var body = new { Lines = new[] { new { MaterialIssueLineId = l[0].MaterialIssueLineId, ConfirmedQty = 50 } } };
            var url = $"{TlI}/{i.MaterialIssueId}/confirm";
            OneWinner(await Race(("tl_c", P, url, body), ("tl_c", P, url, body)), 409);
            (await Q(x => x.StockTransactions.CountAsync(s => s.SourceDocType == "MATERIAL_ISSUE" && s.SourceDocId == i.MaterialIssueId))).Should().Be(1);
            (await OnHand(_k.M1.MaterialId)).Should().Be(start - 50, "vòng " + round);
        }
    }

    [Fact]
    public async Task IT_B8_080_Concurrent_Confirm_Return()
    {
        for (var round = 0; round < Rounds; round++)
        {
            await using var db = NewDb();
            var (i, il) = await B8Data.IssueAsync(db, _k, S0.TCut01.TeamId, S0.Wh.EmployeeId, (_k.M1.MaterialId, 30m));
            i.Status = "RECEIVED";
            i.ReceivedBy = S0.Tl2.EmployeeId;
            i.ReceivedAt = Clock.Now;
            il[0].ConfirmedQty = 30;
            await db.SaveChangesAsync();
            var (rt, rl) = await B8Data.ReturnAsync(db, _k, S0.TCut01.TeamId, (_k.M1.MaterialId, 20m));
            var start = await OnHand(_k.M1.MaterialId);
            var body = new { Lines = new[] { new { MaterialReturnLineId = rl[0].MaterialReturnLineId, ConfirmedQty = 20 } } };
            var url = $"{WkR}/{rt.MaterialReturnId}/confirm";
            OneWinner(await Race(("wk", P, url, body), ("wk", P, url, body)), 409);
            (await Q(x => x.StockTransactions.CountAsync(s => s.SourceDocType == "MATERIAL_RETURN" && s.SourceDocId == rt.MaterialReturnId))).Should().Be(1);
            (await OnHand(_k.M1.MaterialId)).Should().Be(start + 20, "vòng " + round);
        }
    }

    [Fact]
    public async Task IT_B8_114_Concurrent_Approve_Stocktake()
    {
        for (var round = 0; round < Rounds; round++)
        {
            await using var db = NewDb();
            var start = await OnHand(_k.M1.MaterialId);
            var s = await B8Data.StocktakeAsync(db, (_k.M1.MaterialId, start - 5));
            OneWinner(await Race(("adm", P, $"{AdmSt}/{s.StocktakeId}/approve", null), ("mgr", P, $"{MgrSt}/{s.StocktakeId}/approve", null)), 409);
            (await Q(x => x.StockTransactions.CountAsync(t => t.SourceDocType == "STOCKTAKE" && t.SourceDocId == s.StocktakeId))).Should().Be(1);
            (await OnHand(_k.M1.MaterialId)).Should().Be(start - 5, "vòng " + round);
        }
    }
}
