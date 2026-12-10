using System.Text.Json;
using FluentAssertions;
using Integration.Tests.Batch1;
using Integration.Tests.Infrastructure;
using Integration.Tests.Seed;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;

namespace Integration.Tests.Batch10;

public static class B10Url
{
    public const string QaFg = "/api/v1/qa-qc/fg-handovers";
    public const string WhFg = "/api/v1/warehouse-keeper/fg-handovers";
    public const string WhDn = "/api/v1/warehouse-keeper/dispatch-notes";
    public const string MgDn = "/api/v1/manager/dispatch-notes";
    public const string AcDn = "/api/v1/accountant/dispatch-notes";
    public const string Trips = "/api/v1/accountant/vehicle-trips";
    public const string AdVe = "/api/v1/admin/vehicles";
    public const string WhVe = "/api/v1/warehouse-keeper/vehicles/available";
}

public abstract class B10TestBase : ItTestBase
{
    protected static readonly HttpMethod P = HttpMethod.Post, G = HttpMethod.Get;
    protected B10Context K { get; private set; } = null!;
    protected B10TestBase(ITestOutputHelper output) : base(output) { }

    protected override string[] SnapTables =>
        ["FgHandover", "FgHandoverLine", "DispatchNote", "DispatchNoteLine", "VehicleTrip", "StockBalance", "StockTransaction", "CustomerOrder"];

    protected override async Task OnSeededAsync(TestDataSeeder seeder)
    {
        await base.OnSeededAsync(seeder);
        K = await seeder.SeedBatch10BaseAsync(B, S0);
        Extra["qa"] = K.Qa;
        Extra["qa2"] = K.Qa2;
        Extra["qa0"] = K.Qa0;
    }

    protected int O1 => K.O1.O.OrderId;
    protected OrderLine Ol1 => K.O1.L1;
    protected OrderLine Ol2 => K.O1.L2;
    protected OrderLine Ol9 => K.O2.L1;
    protected int Wh => S0.Wh.EmployeeId;
    protected static string B64(byte[] v) => Convert.ToBase64String(v);

    protected Task<FgHandover> H1Async(string status = "PENDING", int ol1 = 50, int ol2 = 20) => status == "CONFIRMED"
        ? Seeder.StockIn10Async(K.O1, K.Qa.EmployeeId, Wh, default, (Ol1, ol1), (Ol2, ol2))
        : Seeder.Handover10Async(K.O1, K.Qa.EmployeeId, status, Wh, default, (Ol1, ol1), (Ol2, ol2));

    protected Task<FgHandover> H9Async() => Seeder.Handover10Async(K.O2, K.Qa2.EmployeeId, "PENDING", Wh, default, (Ol9, 10));

    /// <summary>Tồn FINISHED OL1 = 50, OL2 = 20.</summary>
    protected Task StockAsync() => Seeder.StockIn10Async(K.O1, K.Qa.EmployeeId, Wh, default, (Ol1, 50), (Ol2, 20));

    protected async Task<DispatchNote> DnAsync(string status = "PENDING", int qty = 30)
    {
        await StockAsync();
        return await Seeder.Dispatch10Async(K.O1, status, Wh, default, (Ol1, qty));
    }

    protected Task<FgHandover> Handover(int id) => Q(db => db.FgHandovers.AsNoTracking().Include(x => x.FgHandoverLines).SingleAsync(x => x.FgHandoverId == id));
    protected Task<List<FgHandover>> Handovers(int orderId) =>
        Q(db => db.FgHandovers.AsNoTracking().Include(x => x.FgHandoverLines).Where(x => x.OrderId == orderId).OrderBy(x => x.FgHandoverId).ToListAsync());
    protected Task<DispatchNote> Dn(int id) => Q(db => db.DispatchNotes.AsNoTracking().Include(x => x.DispatchNoteLines).SingleAsync(x => x.DispatchNoteId == id));
    protected Task<List<DispatchNote>> Dns(int orderId) =>
        Q(db => db.DispatchNotes.AsNoTracking().Include(x => x.DispatchNoteLines).Where(x => x.OrderId == orderId).OrderBy(x => x.DispatchNoteId).ToListAsync());
    protected Task<List<VehicleTrip>> TripsOf(int vehicleId) =>
        Q(db => db.VehicleTrips.AsNoTracking().Where(x => x.VehicleId == vehicleId).OrderBy(x => x.VehicleTripId).ToListAsync());
    protected Task<decimal> OnHand(OrderLine line) => Q(async db =>
        await db.StockBalances.AsNoTracking().Where(x => x.WarehouseType == "FINISHED" && x.OrderLineId == line.OrderLineId).Select(x => (decimal?)x.OnHandQty).SingleOrDefaultAsync() ?? 0m);
    protected Task<List<StockTransaction>> StockTx(string docType, int docId) =>
        Q(db => db.StockTransactions.AsNoTracking().Where(x => x.SourceDocType == docType && x.SourceDocId == docId).ToListAsync());
    protected Task<string> OrderStatus(int orderId) => Q(db => db.CustomerOrders.Where(x => x.OrderId == orderId).Select(x => x.Status).SingleAsync());

    /// <summary>Phần tử trong data (mảng hoặc data.items) có <paramref name="key"/> = <paramref name="value"/>.</summary>
    protected static JsonElement? Find(Api r, string key, int value) =>
        r.Items().Cast<JsonElement?>().FirstOrDefault(e => B1Json.Int(e!.Value, key) == value);

    protected static IEnumerable<int> Ids(Api r, string key) => r.Items().Select(e => B1Json.Int(e, key) ?? -1);

    protected static decimal? LineValue(Api r, OrderLine line, string field) =>
        Find(r, "orderLineId", line.OrderLineId) is { } e ? B1Json.Dec(e, field) : null;
}
