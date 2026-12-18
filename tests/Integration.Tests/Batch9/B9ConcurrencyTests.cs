using FluentAssertions;
using Integration.Tests.Infrastructure;
using Integration.Tests.Seed;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Infrastructure.Data;
using Xunit.Abstractions;
using static Integration.Tests.Batch9.B9Url;

namespace Integration.Tests.Batch9;

/// <summary>IT_B9_025, 047, 080, 104, 127, 163 — ca đồng thời (commit thật, lặp 6 lần, dữ liệu vòng trước được xóa).</summary>
public sealed class B9ConcurrencyTests(ITestOutputHelper output) : ItConcurrentTestBase(output)
{
    private static readonly HttpMethod P = HttpMethod.Post;
    private B9Context _k = null!;

    protected override string[] ExtraRootTables =>
        ["QcBatch", "DefectRecord", "OutputRecord", "WorkAllocation", "OperationAssignment", "MaterialIssueLine", "MaterialIssue", "PieceRate", "Operation", "DailyTimesheet"];

    protected override async Task OnSeededAsync(TestDataSeeder seeder, NxMtdDbContext seedDb)
    {
        await base.OnSeededAsync(seeder, seedDb);
        _k = await seeder.SeedBatch9BaseAsync(B, S0, periods: false);
        Extra["w1"] = S0.W1;
        Extra["qa"] = _k.Qa;
    }

    private int TS => S0.TSew01.TeamId;
    private int W1 => S0.W1.EmployeeId;

    private async Task ResetAsync()
    {
        await using var db = NewDb();
        var ol = _k.Ol1.OrderLineId;
        await db.QcBatches.Where(x => x.OrderLineId == ol).ExecuteDeleteAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM dbo.DefectRecord WHERE OrderLineId = {ol}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM dbo.OutputRecord WHERE OrderLineId = {ol}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM dbo.WorkAllocation WHERE OrderLineId = {ol}");
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM dbo.OperationAssignment WHERE OrderId = {_k.O1.OrderId}");
    }

    private async Task<int> AllocAsync(int qty, string status = "CONFIRMED", int? opId = null)
    {
        await using var db = NewDb();
        return (await B9Data.AllocAsync(db, TS, W1, _k.Ol1.OrderLineId, opId ?? _k.Op1.OperationId, qty, status)).WorkAllocationId;
    }

    private object OutputBody() => new
    {
        WorkDate = T, ShiftCode = "MORNING", OrderLineId = _k.Ol1.OrderLineId, TransferExcess = false,
        Rows = new[] { new { OperationId = _k.Op1.OperationId, WorkerId = W1, Quantity = 20 } },
    };

    [Fact]
    public async Task IT_B9_025_Concurrent_Assign()
    {
        var body = new { _k.O1.OrderId, _k.Op1.OperationId, WorkerId = W1 };
        for (var round = 0; round < Rounds; round++)
        {
            await ResetAsync();
            var res = await Race(("tl_s", P, Oa, body), ("tl_s", P, Oa, body));
            OneWinner(res, 409);
            res.Single(r => !IsSuccess(r)).ErrorCode.Should().Be("COMMON_DUPLICATE", Summary(res));
            (await Q(db => db.OperationAssignments.CountAsync(x => x.OrderId == _k.O1.OrderId && x.ValidTo == null))).Should().Be(1);
        }
    }

    [Fact]
    public async Task IT_B9_047_Concurrent_Handover_Cannot_Exceed_Received()
    {
        var body = new { MovementType = "HANDOVER", WorkerId = W1, _k.Ol1.OrderLineId, _k.Op1.OperationId, Quantity = 40 };
        for (var round = 0; round < Rounds; round++)
        {
            await ResetAsync();
            await AllocAsync(40);
            var res = await Race(("tl_s", P, Wa, body), ("tl_s", P, Wa, body));
            AssertRaceNoServerError(res);
            res.Where(r => !IsSuccess(r)).Should().OnlyContain(r => r.Code == 409 && (r.ErrorCode == "COMMON_DB_RULE" || r.ErrorCode == "ALLOCATION_EXCEEDS_REQUIRED"), Summary(res));
            var total = await Q(db => db.WorkAllocations.Where(x => x.OrderLineId == _k.Ol1.OrderLineId && x.MovementType == "HANDOVER").SumAsync(x => x.Quantity));
            total.Should().BeLessThanOrEqualTo(100, $"vòng {round}: {Summary(res)}");
        }
    }

    [Fact]
    public async Task IT_B9_080_Concurrent_Confirm()
    {
        for (var round = 0; round < Rounds; round++)
        {
            await ResetAsync();
            var id = await AllocAsync(30, "PENDING");
            var res = await Race(("w1", P, $"{Wkr}/{id}/confirm", null), ("tl_s", P, $"{Wa}/{id}/confirm-on-behalf", new { OnBehalfReason = "hộ" }));
            OneWinner(res, 409);
            var a = await Q(db => db.WorkAllocations.AsNoTracking().SingleAsync(x => x.WorkAllocationId == id));
            a.ConfirmMode.Should().Be(IsSuccess(res[0]) ? "WORKER" : "ON_BEHALF", "vòng " + round);
            a.ConfirmedAt.Should().NotBeNull();
        }
    }

    [Fact]
    public async Task IT_B9_104_Concurrent_Output_Save()
    {
        for (var round = 0; round < Rounds; round++)
        {
            await ResetAsync();
            await AllocAsync(30);
            var res = await Race(("tl_s", P, OutUrl, OutputBody()), ("tl_s", P, OutUrl, OutputBody()));
            AssertRaceNoServerError(res);
            res.Count(IsSuccess).Should().BeGreaterThanOrEqualTo(1, Summary(res));
            res.Should().OnlyContain(r => r.Code == 200 || (r.Code == 409 && r.ErrorCode == "COMMON_DUPLICATE"), Summary(res));
            (await Q(db => db.OutputRecords.CountAsync(x => x.OrderLineId == _k.Ol1.OrderLineId))).Should().Be(1, "vòng " + round);
        }
    }

    [Fact]
    public async Task IT_B9_127_Concurrent_Defects_Have_Unique_Codes()
    {
        var body = new
        {
            WorkDate = T, ShiftCode = "MORNING", _k.Ol1.OrderLineId, _k.Op1.OperationId, ResponsibleWorkerId = W1,
            DefectType = "Rework", Quantity = 1, ReasonCode = "Torn",
        };
        for (var round = 0; round < Rounds; round++)
        {
            await ResetAsync();
            await AllocAsync(30);
            Integration.Tests.Batch1.Api seed = await Call("tl_s", P, OutUrl, OutputBody());
            seed.Code.Should().Be(200, seed.ToString());
            var res = await Race(Enumerable.Range(0, 5).Select(_ => ("tl_s", P, Df, (object?)body)).ToArray());
            AssertRaceNoServerError(res);
            res.Should().OnlyContain(r => r.Code == 200 || (r.Code == 409 && r.ErrorCode == "COMMON_DUPLICATE"), Summary(res));
            var codes = await Q(db => db.DefectRecords.Where(x => x.OrderLineId == _k.Ol1.OrderLineId).Select(x => x.DefectCode).ToListAsync());
            codes.Should().HaveCount(res.Count(IsSuccess)).And.OnlyHaveUniqueItems();
        }
    }

    [Fact]
    public async Task IT_B9_163_Concurrent_Delete_And_Update()
    {
        for (var round = 0; round < Rounds; round++)
        {
            await ResetAsync();
            await AllocAsync(30, opId: _k.Op2.OperationId);
            await using var db = NewDb();
            db.OutputRecords.Add(new NX_MTD.Domain.Entities.OutputRecord
            {
                WorkDate = T, ShiftCode = "MORNING", SewingTeamId = TS, WorkerId = W1, OperationId = _k.Op2.OperationId, OrderLineId = _k.Ol1.OrderLineId,
                Quantity = 20, PieceRateId = _k.Pr2.PieceRateId, Status = "SAVED", EditDeadline = Clock.Now.AddDays(2), EnteredAt = Clock.Now,
            });
            await db.SaveChangesAsync();
            var q = await B9Data.QcAsync(db, TS, _k.Ol1.OrderLineId, _k.Qa.EmployeeId, 15, new TimeOnly(9, 30));
            var ver = Convert.ToBase64String(q.RowVer);
            var res = await Race(("qa", P, $"{Qc}/{q.QcBatchId}/delete", new { Reason = "x", RowVer = ver }),
                ("mgr", HttpMethod.Put, $"{MQc}/{q.QcBatchId}", new { FinishedQty = 10, Reason = "y", RowVer = ver }));
            OneWinner(res, 409, 404);
            var left = await Q(x => x.QcBatches.AsNoTracking().SingleOrDefaultAsync(b => b.QcBatchId == q.QcBatchId));
            if (IsSuccess(res[0])) left.Should().BeNull("vòng " + round);
            else left!.FinishedQty.Should().Be(10, "vòng " + round);
        }
    }
}
