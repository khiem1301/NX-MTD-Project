using FluentAssertions;
using Integration.Tests.Infrastructure;
using Integration.Tests.Seed;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Infrastructure.Data;
using Xunit.Abstractions;
using static Integration.Tests.Batch10.B10Url;

namespace Integration.Tests.Batch10;

/// <summary>IT_B10_012, 013, 016, 038, 065, 088, 117, 137 — ca đồng thời (commit thật, lặp 6 lần, mỗi vòng dùng đơn/xe mới).</summary>
public sealed class B10ConcurrencyTests(ITestOutputHelper output) : ItConcurrentTestBase(output)
{
    private static readonly HttpMethod P = HttpMethod.Post;
    private B10Context _k = null!;
    private TestDataSeeder _seeder = null!;

    protected override string[] ExtraRootTables =>
        ["Attachment", "VehicleTrip", "DispatchNoteLine", "DispatchNote", "FgHandoverLine", "FgHandover", "QcBatch"];

    protected override async Task OnSeededAsync(TestDataSeeder seeder, NxMtdDbContext seedDb)
    {
        await base.OnSeededAsync(seeder, seedDb);
        _seeder = seeder;
        _k = await seeder.SeedBatch10BaseAsync(B, S0);
        Extra["qa"] = _k.Qa;
    }

    private int Wh => S0.Wh.EmployeeId;

    /// <summary>Đơn mới: QC OL1 = 80, OL2 = 40.</summary>
    private async Task<B10Order> OrderAsync()
    {
        var o = await _seeder.NewOrder10Async(B);
        await _seeder.Qc10Async(S0.TSew01.TeamId, o.L1, _k.Qa, 80);
        await _seeder.Qc10Async(S0.TSew01.TeamId, o.L2, _k.Qa, 40);
        return o;
    }

    private Task<int> HandedAsync(int orderLineId) => Q(async db => await db.FgHandoverLines
        .Where(x => x.OrderLineId == orderLineId && (x.FgHandover.Status == "PENDING" || x.FgHandover.Status == "CONFIRMED")).SumAsync(x => (int?)x.HandedQty) ?? 0);

    private static object Handover(B10Order o, int orderLineId, int qty) =>
        new { o.O.OrderId, o.ProductId, Lines = new[] { new { OrderLineId = orderLineId, HandedQty = qty } } };

    [Fact]
    public async Task IT_B10_012_Concurrent_Handover_Cannot_Exceed_Qc()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var o = await OrderAsync();
            var body = Handover(o, o.L1.OrderLineId, 50);
            var res = await Race(("qa", P, QaFg, body), ("qa", P, QaFg, body));
            AssertRaceNoServerError(res);
            res.Count(IsSuccess).Should().BeLessThanOrEqualTo(1, Summary(res));
            res.Where(r => !IsSuccess(r)).Should().OnlyContain(r => r.Code == 400 || r.Code == 409, Summary(res));
            (await HandedAsync(o.L1.OrderLineId)).Should().BeLessThanOrEqualTo(80, $"vòng {round}");
        }
    }

    [Fact]
    public async Task IT_B10_013_Concurrent_Handover_Codes_Unique()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var o = await OrderAsync();
            var body = Handover(o, o.L2.OrderLineId, 5);
            var res = await Race(Enumerable.Range(0, 5).Select(_ => ("qa", P, QaFg, (object?)body)).ToArray());
            AssertRaceNoServerError(res);
            res.Should().OnlyContain(r => r.Code == 200 || (r.Code == 409 && r.ErrorCode == "COMMON_DUPLICATE"), Summary(res));
            var codes = await Q(db => db.FgHandovers.Where(x => x.OrderId == o.O.OrderId).Select(x => x.HandoverCode).ToListAsync());
            codes.Should().HaveCount(res.Count(IsSuccess)).And.OnlyHaveUniqueItems();
        }
    }

    [Fact]
    public async Task IT_B10_016_Concurrent_Handover_All()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var o = await OrderAsync();
            var res = await Race(("qa", P, $"{QaFg}/handover-all", null), ("qa", P, $"{QaFg}/handover-all", null));
            AssertRaceNoServerError(res);
            (await HandedAsync(o.L1.OrderLineId)).Should().BeLessThanOrEqualTo(80, $"vòng {round}: {Summary(res)}");
            (await HandedAsync(o.L2.OrderLineId)).Should().BeLessThanOrEqualTo(40, $"vòng {round}: {Summary(res)}");
        }
    }

    [Fact]
    public async Task IT_B10_038_Concurrent_Confirm()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var o = await OrderAsync();
            var h = await _seeder.Handover10Async(o, _k.Qa.EmployeeId, "PENDING", Wh, default, (o.L1, 50));
            var lineId = await Q(db => db.FgHandoverLines.Where(x => x.FgHandoverId == h.FgHandoverId).Select(x => x.FgHandoverLineId).SingleAsync());
            var body = new { Lines = new[] { new { FgHandoverLineId = lineId, ConfirmedQty = 50 } } };
            var res = await Race(("wk", P, $"{WhFg}/{h.FgHandoverId}/confirm", body), ("wk", P, $"{WhFg}/{h.FgHandoverId}/confirm", body));
            OneWinner(res, 409);
            (await Q(db => db.StockTransactions.CountAsync(x => x.SourceDocType == "FG_HANDOVER" && x.SourceDocId == h.FgHandoverId))).Should().Be(1, $"vòng {round}");
        }
    }

    [Fact]
    public async Task IT_B10_065_Concurrent_Dispatch_Cannot_Exceed_Stock()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var o = await OrderAsync();
            await _seeder.StockIn10Async(o, _k.Qa.EmployeeId, Wh, default, (o.L2, 20));
            var body = new { o.O.OrderId, DeliveryDate = T.AddDays(1), DeliveryAddress = "12 Lê Lợi", Lines = new[] { new { o.L2.OrderLineId, IssueQty = 15 } } };
            var res = await Race(("mgr", P, MgDn, body), ("mgr", P, MgDn, body));
            AssertRaceNoServerError(res);
            res.Count(IsSuccess).Should().BeLessThanOrEqualTo(1, Summary(res));
            res.Where(r => !IsSuccess(r)).Should().OnlyContain(r => r.Code == 400 || r.Code == 409, Summary(res));
            var total = await Q(async db => await db.DispatchNoteLines
                .Where(x => x.OrderLineId == o.L2.OrderLineId && x.DispatchNote.Status != "CANCELLED" && x.DispatchNote.Status != "REJECTED").SumAsync(x => (int?)x.IssueQty) ?? 0);
            total.Should().BeLessThanOrEqualTo(20, $"vòng {round}");
        }
    }

    [Fact]
    public async Task IT_B10_088_Concurrent_Export()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var o = await OrderAsync();
            await _seeder.StockIn10Async(o, _k.Qa.EmployeeId, Wh, default, (o.L1, 50));
            var d = await _seeder.Dispatch10Async(o, "PENDING", Wh, default, (o.L1, 30));
            var v = await _seeder.Vehicle10Async();
            var body = new { RowVer = Convert.ToBase64String(d.RowVer), DeliveryMethod = "COMPANY_VEHICLE", v.VehicleId, DriverName = "A", OdometerStart = 100 };
            var url = $"{WhDn}/{d.DispatchNoteId}/export";
            var res = await Race(("wk", P, url, body), ("wk", P, url, body));
            OneWinner(res, 409);
            (await Q(db => db.StockTransactions.CountAsync(x => x.SourceDocType == "DISPATCH_NOTE" && x.SourceDocId == d.DispatchNoteId))).Should().Be(1, $"vòng {round}");
            (await Q(db => db.VehicleTrips.CountAsync(x => x.VehicleId == v.VehicleId))).Should().BeLessThanOrEqualTo(1);
        }
    }

    [Fact]
    public async Task IT_B10_117_Concurrent_Start_Trip()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var v = await _seeder.Vehicle10Async();
            object Body(int odometer) => new { v.VehicleId, TripDate = T, DriverName = "B", OdometerStart = odometer };
            var res = await Race(("acc", P, Trips, Body(100)), ("acc", P, Trips, Body(200)));
            OneWinner(res, 409);
            (await Q(db => db.VehicleTrips.CountAsync(x => x.VehicleId == v.VehicleId && x.Status == "STARTED"))).Should().Be(1, $"vòng {round}");
        }
    }

    [Fact]
    public async Task IT_B10_137_Concurrent_Complete_Trip()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var v = await _seeder.Vehicle10Async();
            var t = await _seeder.Trip10Async(v.VehicleId, 5000, T);
            var url = $"{Trips}/{t.VehicleTripId}/complete";
            var res = await Race(("acc", P, url, new { OdometerEnd = 5100 }), ("acc", P, url, new { OdometerEnd = 5200 }));
            OneWinner(res, 409);
            var end = await Q(db => db.VehicleTrips.Where(x => x.VehicleTripId == t.VehicleTripId).Select(x => x.OdometerEnd).SingleAsync());
            end.Should().Be(IsSuccess(res[0]) ? 5100 : 5200, $"vòng {round}");
        }
    }
}
