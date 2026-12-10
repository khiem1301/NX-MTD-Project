using System.Text.Json;

namespace System.Tests;

public static class SeedDispatch
{
    public sealed record Note(SeedSewing.Sew S, int Id, string Code);

    private static string Iso(int days = 0) => DateTime.Now.AddDays(days).ToString("yyyy-MM-dd");

    public static async Task<SeedSewing.Sew> NewStockAsync(int qty = 100)
    {
        var s = await SeedSewing.NewQcStockAsync(qty);
        var id = await SeedSewing.NewFgHandoverAsync(s);
        await SeedSewing.ConfirmFgAsync(id);
        return s;
    }

    public static async Task<Note> NewNoteAsync(SeedSewing.Sew s, int qty = 60)
    {
        var data = await SeedKit.CallAsync("Manager", HttpMethod.Post, "/manager/dispatch-notes", new
        {
            orderId = s.OrderId, deliveryDate = Iso(1), deliveryAddress = "ST_AUTO_ dia chi giao", note = "ST_AUTO_ phieu xuat",
            lines = new[] { new { orderLineId = s.OrderLineIds[0], issueQty = qty } },
        });
        var id = data.GetProperty("dispatchNoteId").GetInt32();
        return new Note(s, id, data.GetProperty("dispatchCode").GetString()!);
    }

    public static Task AttachIssuePhotoAsync(int id) => SeedCutting.AttachAsync("WarehouseKeeper", "DispatchNote", id, "SignedIssueSlip");
    public static Task AttachDeliveryPhotoAsync(int id) => SeedCutting.AttachAsync("Accountant", "DispatchNote", id, "SignedDeliveryNote");

    public static async Task<JsonElement> DetailAsync(int id) => await SeedKit.CallAsync("Manager", HttpMethod.Get, $"/manager/dispatch-notes/{id}");

    public static async Task ExportPickupAsync(Note n)
    {
        await AttachIssuePhotoAsync(n.Id);
        var d = await DetailAsync(n.Id);
        await SeedKit.CallAsync("WarehouseKeeper", HttpMethod.Post, $"/warehouse-keeper/dispatch-notes/{n.Id}/export",
            new { rowVer = d.GetProperty("rowVer").GetString(), deliveryMethod = "CUSTOMER_PICKUP" });
    }

    public static async Task<(int Id, string Plate)> NewVehicleAsync(int lastKm = 10120)
    {
        var plate = $"{Random.Shared.Next(11, 99)}C-{Random.Shared.Next(100, 999)}.{Random.Shared.Next(10, 99)}";
        var v = await SeedKit.CallAsync("Accountant", HttpMethod.Post, "/accountant/vehicles", new { plateNumber = plate, vehicleType = "ST_AUTO_ xe tai", fuelNormPer100Km = 10 });
        return (v.GetProperty("vehicleId").GetInt32(), plate);
    }

    public static async Task DiscontinueVehicleAsync(int id)
    {
        try { await SeedKit.CallAsync("Accountant", HttpMethod.Post, $"/accountant/vehicles/{id}/discontinue", new { }); }
        catch (InvalidOperationException) { }
    }
}

public static class SeedVehicle
{
    private static string Iso(int days = 0) => DateTime.Now.AddDays(days).ToString("yyyy-MM-dd");

    public static async Task<int> StartTripAsync(int vehicleId, int km, string driver = "ST_AUTO_ tai xe")
    {
        var t = await SeedKit.CallAsync("Accountant", HttpMethod.Post, "/accountant/vehicle-trips",
            new { vehicleId, tripDate = Iso(), driverName = driver, purpose = "ST_AUTO_ chuyen", odometerStart = km });
        return t.GetProperty("vehicleTripId").GetInt32();
    }

    public static Task CompleteTripAsync(int tripId, int km, decimal? fuel = null) =>
        SeedKit.CallAsync("Accountant", HttpMethod.Post, $"/accountant/vehicle-trips/{tripId}/complete", new { odometerEnd = km, fuelCost = fuel });

    public static async Task<(int Id, string Plate)> WithHistoryAsync(int startKm = 10000, int endKm = 10120)
    {
        var v = await SeedDispatch.NewVehicleAsync();
        var trip = await StartTripAsync(v.Id, startKm);
        await CompleteTripAsync(trip, endKm);
        return v;
    }
}

public static class SeedRequest
{
    public static async Task<(int Id, string Title)> CreateOtherAsync(string role = "TeamLeader", string handler = "Manager")
    {
        var title = "ST_AUTO_ don " + UiKit.Next();
        var r = await SeedKit.CallAsync(role, HttpMethod.Post, "/common/requests",
            new { requestType = "Other", handlerRole = handler, title, content = "ST_AUTO_ noi dung" });
        var id = r.ValueKind == System.Text.Json.JsonValueKind.Number ? r.GetInt32()
            : r.TryGetProperty("requestId", out var p) ? p.GetInt32() : r.GetProperty("id").GetInt32();
        return (id, title);
    }

    public static async Task ApproveAsync(string role, int id)
    {
        var d = await SeedKit.CallAsync(role, HttpMethod.Get, $"/common/requests/{id}");
        await SeedKit.CallAsync(role, HttpMethod.Post, $"/common/request-inbox/{id}/approve", new { note = "ST_AUTO_", rowVer = d.GetProperty("rowVer").GetString() });
    }
}

public static class SeedDelivery
{
    public static async Task<SeedDispatch.Note> DeliveredAsync(int stock = 100, int qty = 10)
    {
        var s = await SeedDispatch.NewStockAsync(stock);
        var n = await SeedDispatch.NewNoteAsync(s, qty);
        await SeedDispatch.ExportPickupAsync(n);
        await SeedDispatch.AttachDeliveryPhotoAsync(n.Id);
        var d = await SeedDispatch.DetailAsync(n.Id);
        await SeedKit.CallAsync("Accountant", HttpMethod.Post, $"/accountant/dispatch-notes/{n.Id}/confirm-delivery",
            new { customerReceivedDate = DateTime.Now.ToString("yyyy-MM-dd"), rowVer = d.GetProperty("rowVer").GetString() });
        return n;
    }
}
