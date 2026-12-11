using FluentAssertions;
using Integration.Tests.Batch1;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;
using static Integration.Tests.Batch10.B10Url;

namespace Integration.Tests.Batch10;

/// <summary>IT_B10_112–116, 118–136, 138–149, 152 — chuyến xe và trạng thái xe.</summary>
public sealed class B10VehicleTripTests(ITestOutputHelper output) : B10TestBase(output)
{
    private Dictionary<string, object?> Start(int? vehicleId = null, int odometer = 1100, string? driver = "Trần B") => new()
    {
        ["vehicleId"] = vehicleId ?? K.V2.VehicleId, ["tripDate"] = T, ["driverName"] = driver, ["odometerStart"] = odometer,
    };

    private async Task<VehicleTrip> T1Async(int? driverEmployeeId = null)
    {
        var t = await Seeder.Trip10Async(K.V1.VehicleId, 5000, T, driverEmployeeId: driverEmployeeId);
        await Seeder.Photo10Async("VEHICLE_TRIP", t.VehicleTripId, "FUEL_RECEIPT");
        return t;
    }
    private static string Complete(VehicleTrip t) => $"{Trips}/{t.VehicleTripId}/complete";
    private Task<VehicleTrip> Trip(int id) => Q(db => db.VehicleTrips.AsNoTracking().SingleAsync(x => x.VehicleTripId == id));

    [Fact]
    public async Task IT_B10_112_Start_With_Employee_Driver()
    {
        var body = Start(driver: null);
        body["driverEmployeeId"] = S0.W1.EmployeeId;
        body["purpose"] = "Mua vật tư";
        Ok(await Post("acc", Trips, body));
        var t = (await TripsOf(K.V2.VehicleId)).Last();
        (t.Status, t.DriverEmployeeId, t.DriverName).Should().Be(("STARTED", (int?)S0.W1.EmployeeId, (string?)null));
        t.RecordedAt.Should().NotBe(default);
        (t.KmGapWarning, t.FuelOverNormWarning).Should().Be((false, false));
    }

    [Fact]
    public async Task IT_B10_113_Start_With_Driver_Name()
    {
        Ok(await Post("acc", Trips, Start()));
        var t = (await TripsOf(K.V2.VehicleId)).Last();
        (t.DriverName, t.DriverEmployeeId).Should().Be(("Trần B", (int?)null));
    }

    [Fact]
    public Task IT_B10_114_Both_Drivers()
    {
        var body = Start();
        body["driverEmployeeId"] = S0.W1.EmployeeId;
        return Reject("acc", P, Trips, body, "400", "409:COMMON_CONSTRAINT_VIOLATION");
    }

    [Fact]
    public Task IT_B10_115_No_Driver() => Reject("acc", P, Trips, Start(driver: null), "400", "409");

    [Fact]
    public async Task IT_B10_116_Vehicle_Already_Running()
    {
        await Seeder.Trip10Async(K.V2.VehicleId, 1100, T.AddDays(-1));
        await Reject("acc", P, Trips, Start(odometer: 1200), "400", "409");
        (await TripsOf(K.V2.VehicleId)).Count(x => x.Status == "STARTED").Should().Be(1);
    }

    [Fact]
    public Task IT_B10_118_Duplicate_Key()
    {
        var body = Start(odometer: 1000, driver: "C");
        body["tripDate"] = T.AddDays(-7);
        return Reject("acc", P, Trips, body, "409:VEHICLE_TRIP_INVALID");
    }

    [Fact]
    public Task IT_B10_119_Negative_Odometer() => Reject("acc", P, Trips, Start(odometer: -1), "400", "409");

    [Fact]
    public async Task IT_B10_120_Zero_Odometer()
    {
        Ok(await Post("acc", Trips, Start(K.V1.VehicleId, 0)));   // V1 chưa có chuyến trước
        (await TripsOf(K.V1.VehicleId)).Last().OdometerStart.Should().Be(0);
    }

    [Fact]
    public Task IT_B10_121_Discontinued_Vehicle() => Reject("acc", P, Trips, Start(K.V3.VehicleId), "400", "409");

    [Fact]
    public Task IT_B10_122_Unknown_Vehicle() => Reject("acc", P, Trips, Start(999999), "400", "404", "409:COMMON_CONSTRAINT_VIOLATION");

    [Theory]
    [InlineData("IT_B10_123", "purpose", 301)]
    [InlineData("IT_B10_124", "driverName", 101)]
    public Task Start_Too_Long(string caseId, string field, int length)
    {
        _ = caseId;
        var body = Start();
        body[field] = Str(length);
        return Reject("acc", P, Trips, body, "400");
    }

    [Fact]
    public Task IT_B10_125_Unknown_Dispatch_Note()
    {
        var body = Start();
        body["dispatchNoteId"] = 999999;
        return Reject("acc", P, Trips, body, "400", "404", "409");
    }

    [Fact]
    public Task IT_B10_126_Missing_TripDate()
    {
        var body = Start();
        body.Remove("tripDate");
        return Reject("acc", P, Trips, body, "400");
    }

    [Fact]
    public async Task IT_B10_127_Complete()
    {
        var t = await T1Async();
        Ok(await Post("acc", Complete(t), new { OdometerEnd = 5100, FuelLiters = 9, FuelCost = 200000 }));
        var row = await Trip(t.VehicleTripId);
        (row.Status, row.OdometerEnd, row.FuelLiters, row.FuelCost, row.FuelOverNormWarning).Should()
            .Be(("COMPLETED", (int?)5100, (decimal?)9m, (decimal?)200000m, false));
    }

    [Fact]
    public async Task IT_B10_128_Fuel_Over_Norm()
    {
        var t = await T1Async();
        Ok(await Post("acc", Complete(t), new { OdometerEnd = 5100, FuelLiters = 15 }));
        (await Trip(t.VehicleTripId)).FuelOverNormWarning.Should().BeTrue();
    }

    [Fact]
    public async Task IT_B10_129_End_Equals_Start()
    {
        var t = await T1Async();
        await Reject("acc", P, Complete(t), new { OdometerEnd = 5000 }, "400", "409:COMMON_CONSTRAINT_VIOLATION");
    }

    [Fact]
    public async Task IT_B10_130_End_One_Above_Start()
    {
        var t = await T1Async();
        Ok(await Post("acc", Complete(t), new { OdometerEnd = 5001 }));
        (await Trip(t.VehicleTripId)).Status.Should().Be("COMPLETED");
    }

    [Theory]
    [InlineData("IT_B10_131", "{\"odometerEnd\":4999}", "409")]
    [InlineData("IT_B10_132", "{\"odometerEnd\":5100,\"fuelLiters\":-1}", "409")]
    [InlineData("IT_B10_133", "{\"odometerEnd\":5100,\"fuelCost\":-1}", "409")]
    [InlineData("IT_B10_134", "{\"odometerEnd\":5100,\"fuelLiters\":10000000}", null)]
    [InlineData("IT_B10_135", "{\"odometerEnd\":5100,\"fuelCost\":1e17}", null)]
    public async Task Complete_Invalid(string caseId, string json, string? alt)
    {
        _ = caseId;
        var t = await T1Async();
        await Reject("acc", P, Complete(t), System.Text.Json.JsonDocument.Parse(json).RootElement, alt is null ? ["400"] : ["400", alt]);
    }

    [Fact]
    public async Task IT_B10_136_Complete_Twice()
    {
        var t = await Seeder.Trip10Async(K.V1.VehicleId, 5000, T, 5100);
        await Reject("acc", P, Complete(t), new { OdometerEnd = 5200 }, "409");
        (await Trip(t.VehicleTripId)).OdometerEnd.Should().Be(5100);
    }

    [Fact]
    public async Task IT_B10_138_Km_Gap_Warning()
    {
        Ok(await Post("acc", Trips, Start(odometer: 1250)));
        var t = (await TripsOf(K.V2.VehicleId)).Last();
        Ok(await Post("acc", Complete(t), new { OdometerEnd = 1300 }));
        (await Trip(t.VehicleTripId)).KmGapWarning.Should().BeTrue();
    }

    [Fact]
    public async Task IT_B10_139_Warnings_Only()
    {
        var warn = await Seeder.Trip10Async(K.V2.VehicleId, 1250, T.AddDays(-1), 1300);
        warn.KmGapWarning = true;
        await Db.SaveChangesAsync();
        var clean = (await TripsOf(K.V2.VehicleId)).First();
        var r = await Read("acc", $"{Trips}?warningsOnly=true&vehicleId={K.V2.VehicleId}");
        Ids(r, "vehicleTripId").Should().Contain(warn.VehicleTripId).And.NotContain(clean.VehicleTripId);
    }

    [Fact]
    public async Task IT_B10_140_Inverted_Date_Range()
    {
        var before = await Snap();
        var r = Ok(await Get("acc", $"{Trips}?fromDate=2026-12-31&toDate=2026-12-01")); // khoảng ngược: trả rỗng
        r.Items().Should().BeEmpty();
        await Same(before);
    }

    [Fact]
    public async Task IT_B10_141_Detail_Driver_Name()
    {
        var t = await T1Async(S0.W1.EmployeeId);
        var r = await Read("acc", $"{Trips}/{t.VehicleTripId}");
        B1Json.Str(r.Data, "driverName").Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData("IT_B10_142", "wk", "POST", Trips)]
    [InlineData("IT_B10_143", "adm", "GET", Trips)]
    [InlineData("IT_B10_147", "mgr", "GET", AdVe)]
    [InlineData("IT_B10_148", "acc", "GET", AdVe)]
    [InlineData("IT_B10_149", "adm", "GET", WhVe)]
    public Task Vehicle_Rbac(string caseId, string who, string method, string url)
    {
        _ = caseId;
        return Rbac(who, new HttpMethod(method), url, method == "POST" ? Start() : null, 403);
    }

    private async Task<Api> LiveAsync(bool running, int vehicleId)
    {
        var plate = vehicleId == K.V1.VehicleId ? K.V1.PlateNumber : vehicleId == K.V2.VehicleId ? K.V2.PlateNumber : K.V3.PlateNumber;
        return await Read("adm", $"{AdVe}?running={(running ? "true" : "false")}&keyword={plate}");
    }

    [Fact]
    public async Task IT_B10_144_Running_Vehicles()
    {
        var d = await DnAsync("IN_DELIVERY");
        var t = await Seeder.Trip10Async(K.V1.VehicleId, 5000, T, dispatchNoteId: d.DispatchNoteId);
        var v = Find(await LiveAsync(true, K.V1.VehicleId), "vehicleId", K.V1.VehicleId);
        v.Should().NotBeNull();
        var e = v!.Value;
        (B1Json.Bool(e, "isRunning"), JInt(e, "openTripCount"), JInt(e, "currentTripId"), JInt(e, "odometerStart"), JStr(e, "driverName"), JStr(e, "dispatchCode"))
            .Should().Be((true, (int?)1, (int?)t.VehicleTripId, (int?)5000, "Tài xế B10", d.DispatchCode));
        Ids(await LiveAsync(true, K.V2.VehicleId), "vehicleId").Should().NotContain(K.V2.VehicleId);
    }

    [Fact]
    public async Task IT_B10_145_Idle_Vehicles()
    {
        await T1Async();
        foreach (var id in new[] { K.V2.VehicleId, K.V3.VehicleId })
        {
            var e = Find(await LiveAsync(false, id), "vehicleId", id);
            e.Should().NotBeNull();
            B1Json.Bool(e!.Value, "isRunning").Should().BeFalse();
        }

        Ids(await LiveAsync(false, K.V1.VehicleId), "vehicleId").Should().NotContain(K.V1.VehicleId);
    }

    [Fact]
    public async Task IT_B10_146_Available_Vehicles()
    {
        await T1Async();
        var r = await Read("wk", WhVe);
        Ids(r, "vehicleId").Should().Contain(K.V2.VehicleId).And.NotContain([K.V1.VehicleId, K.V3.VehicleId]);
    }

    [Fact]
    public async Task IT_B10_152_Check_Constraint_Dispatched_By()
    {
        var before = await Snap();
        var code = "XH-B10-CK" + Guid.NewGuid().ToString("N")[..8];
        var act = () => Q(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO dbo.DispatchNote (DispatchCode, OrderId, DeliveryDate, DeliveryAddress, Status, DeliveryMethod) VALUES ({code}, {O1}, {T}, N'x', 'IN_DELIVERY', 'CUSTOMER_PICKUP')"));
        (await act.Should().ThrowAsync<Microsoft.Data.SqlClient.SqlException>()).Which.Message.Should().Contain("CHECK");
        await Same(before);
    }
}
