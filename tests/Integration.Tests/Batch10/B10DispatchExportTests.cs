using FluentAssertions;
using Integration.Tests.Batch1;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;
using static Integration.Tests.Batch10.B10Url;

namespace Integration.Tests.Batch10;

/// <summary>IT_B10_074–087, 089–109, 151 — xuất kho, trả lại, xác nhận giao.</summary>
public sealed class B10DispatchExportTests(ITestOutputHelper output) : B10TestBase(output)
{
    private static Dictionary<string, object?> Pickup(DispatchNote d, string method = "CUSTOMER_PICKUP") =>
        new() { ["rowVer"] = B64(d.RowVer), ["deliveryMethod"] = method };

    private Dictionary<string, object?> Vehicle(DispatchNote d, int? vehicleId = null, int odometer = 5000) => new()
    {
        ["rowVer"] = B64(d.RowVer), ["deliveryMethod"] = "COMPANY_VEHICLE", ["vehicleId"] = vehicleId ?? K.V1.VehicleId,
        ["driverName"] = "Nguyễn Văn A", ["odometerStart"] = odometer,
    };

    private static string Export(DispatchNote d) => $"{WhDn}/{d.DispatchNoteId}/export";
    private static string Rej(DispatchNote d) => $"{WhDn}/{d.DispatchNoteId}/reject";
    private static string Confirm(DispatchNote d) => $"{AcDn}/{d.DispatchNoteId}/confirm-delivery";
    private static object Received(DispatchNote d, DateOnly? date) => new { CustomerReceivedDate = date, RowVer = B64(d.RowVer) };

    [Fact]
    public async Task IT_B10_074_Export_Pickup()
    {
        var d = await DnAsync();
        Ok(await Post("wk", Export(d), Pickup(d)));
        var row = await Dn(d.DispatchNoteId);
        (row.Status, row.DispatchedBy, row.DeliveryMethod).Should().Be(("IN_DELIVERY", (int?)Wh, "CUSTOMER_PICKUP"));
        row.DispatchedAt.Should().NotBeNull();
        row.RowVer.Should().NotEqual(d.RowVer);
        (await StockTx("DISPATCH_NOTE", d.DispatchNoteId)).Select(x => x.QtyChange).Should().BeEquivalentTo(new[] { -30m });
        (await OnHand(Ol1)).Should().Be(20);
        (await Q(db => db.VehicleTrips.AnyAsync(x => x.DispatchNoteId == d.DispatchNoteId))).Should().BeFalse();
        (await OrderStatus(O1)).Should().Be("IN_DELIVERY");
    }

    [Fact]
    public async Task IT_B10_075_Export_Company_Vehicle()
    {
        var d = await DnAsync();
        Ok(await Post("wk", Export(d), Vehicle(d)));
        (await Dn(d.DispatchNoteId)).DeliveryMethod.Should().Be("COMPANY_VEHICLE");
        var t = (await TripsOf(K.V1.VehicleId)).Should().ContainSingle().Subject;
        (t.Status, t.DispatchNoteId, t.OdometerStart, t.DriverName, t.DriverEmployeeId).Should()
            .Be(("STARTED", (int?)d.DispatchNoteId, 5000, "Nguyễn Văn A", (int?)null));
        (await OnHand(Ol1)).Should().Be(20);
    }

    [Theory]
    [InlineData("IT_B10_076", "vehicleId")]
    [InlineData("IT_B10_077", "odometerStart")]
    [InlineData("IT_B10_078", "driverName")]
    public async Task Export_Missing_Vehicle_Field(string caseId, string field)
    {
        _ = caseId;
        var d = await DnAsync();
        var body = Vehicle(d);
        body.Remove(field);
        await Reject("wk", P, Export(d), body, "400");
    }

    [Fact]
    public async Task IT_B10_079_Discontinued_Vehicle()
    {
        var d = await DnAsync();
        await Reject("wk", P, Export(d), Vehicle(d, K.V3.VehicleId), "400", "409");
    }

    [Fact]
    public async Task IT_B10_080_Vehicle_Busy()
    {
        var d = await DnAsync();
        await Seeder.Trip10Async(K.V1.VehicleId, 4000, T);
        await Reject("wk", P, Export(d), Vehicle(d), "400", "409");
    }

    [Fact]
    public async Task IT_B10_081_Negative_Odometer()
    {
        var d = await DnAsync();
        await Reject("wk", P, Export(d), Vehicle(d, odometer: -1), "400", "409");
    }

    [Fact]
    public async Task IT_B10_082_Odometer_Below_Previous()
    {
        var d = await DnAsync();
        var r = await Post("wk", Export(d), Vehicle(d, K.V2.VehicleId, 1050));
        Expect(r, "200", "400");
        if (r.Code != 200) return;
        (await TripsOf(K.V2.VehicleId)).Last().KmGapWarning.Should().BeTrue();
    }

    [Fact]
    public async Task IT_B10_083_Unknown_Method()
    {
        var d = await DnAsync();
        await Reject("wk", P, Export(d), Pickup(d, "TRUCK"), "400", "409:COMMON_CONSTRAINT_VIOLATION");
    }

    [Fact]
    public async Task IT_B10_084_PascalCase_Method()
    {
        var d = await DnAsync();
        var r = await Post("wk", Export(d), Pickup(d, "CustomerPickup"));
        Expect(r, "200", "400");
        if (r.Code == 200) (await Dn(d.DispatchNoteId)).DeliveryMethod.Should().Be("CUSTOMER_PICKUP");
    }

    [Fact]
    public async Task IT_B10_085_Export_Stale_RowVer()
    {
        var d = await DnAsync();
        var body = Pickup(d);
        d.Note = "đổi";
        await Db.SaveChangesAsync();
        await Reject("wk", P, Export(d), body, "409:COMMON_CONCURRENCY_CONFLICT");
    }

    [Theory]
    [InlineData("IT_B10_086", "IN_DELIVERY")]
    [InlineData("IT_B10_087", "CANCELLED")]
    public async Task Export_Wrong_Status(string caseId, string status)
    {
        _ = caseId;
        var d = await DnAsync(status);
        await Reject("wk", P, Export(d), Pickup(d), "409");
    }

    [Fact]
    public async Task IT_B10_089_Stock_Gone_Before_Export()
    {
        var d = await DnAsync();
        // Một phiếu khác đã xuất mất 40 → tồn OL1 còn 10.
        await Seeder.PostAsync8("FINISHED", null, Ol1.OrderLineId, null, "DISPATCH_NOTE", int.MaxValue - 89, -40m, T);
        await Reject("wk", P, Export(d), Vehicle(d), "409:WAREHOUSE_INSUFFICIENT_STOCK");
        (await OnHand(Ol1)).Should().Be(10);
    }

    [Fact]
    public async Task IT_B10_090_Reject()
    {
        var d = await DnAsync();
        Ok(await Post("wk", Rej(d), new { Reason = "Thiếu thông tin xe", RowVer = B64(d.RowVer) }));
        var row = await Dn(d.DispatchNoteId);
        (row.Status, row.RejectReason).Should().Be(("REJECTED", "Thiếu thông tin xe"));
        LineValue(Ok(await Get("mgr", $"{MgDn}/dispatchable?orderId={O1}")), Ol1, "availableQty").Should().Be(50);
    }

    [Theory]
    [InlineData("IT_B10_091", -1)]
    [InlineData("IT_B10_092", 501)]
    public async Task Reject_Bad_Reason(string caseId, int length)
    {
        var d = await DnAsync();
        object body = length < 0 ? new { RowVer = B64(d.RowVer) } : new { Reason = Str(length), RowVer = B64(d.RowVer) };
        await Reject("wk", P, Rej(d), body, caseId == "IT_B10_091" ? ["400", "409:COMMON_CONSTRAINT_VIOLATION"] : ["400"]);
    }

    [Fact]
    public async Task IT_B10_093_Reject_In_Delivery()
    {
        var d = await DnAsync("IN_DELIVERY");
        await Reject("wk", P, Rej(d), new { Reason = "x", RowVer = B64(d.RowVer) }, "409");
    }

    [Fact]
    public async Task IT_B10_094_Excel()
    {
        var d = await DnAsync();
        var before = await Snap();
        var (res, _) = await SendAsAsync("wk", G, $"{WhDn}/{d.DispatchNoteId}/excel", null);
        ((int)res.StatusCode).Should().Be(200);
        res.Content.Headers.ContentType!.MediaType.Should().Contain("spreadsheetml");
        await Same(before);
    }

    [Fact]
    public async Task IT_B10_095_Excel_Not_Found()
    {
        var r = await Deny("acc", G, $"{AcDn}/999999/excel", null, 404);
        r.IsJson.Should().BeTrue(r.ToString());
    }

    [Theory]
    [InlineData("IT_B10_096", "adm", "export", 403)]
    [InlineData("IT_B10_097", "mgr", "export", 403)]
    [InlineData("IT_B10_107", "adm", "confirm", 403)]
    [InlineData("IT_B10_151", "anonymous", "confirm", 401)]
    public async Task Dispatch_Rbac(string caseId, string who, string action, int code)
    {
        _ = caseId;
        var d = await DnAsync(action == "export" ? "PENDING" : "IN_DELIVERY");
        if (action == "export") await Rbac(who, P, Export(d), Pickup(d), code);
        else await Rbac(who, P, Confirm(d), Received(d, T), code);
    }

    [Fact]
    public async Task IT_B10_098_Confirm_Delivery()
    {
        var d = await DnAsync("IN_DELIVERY");
        Ok(await Post("acc", Confirm(d), Received(d, T)));
        var row = await Dn(d.DispatchNoteId);
        (row.Status, row.CustomerReceivedDate).Should().Be(("DELIVERED", (DateOnly?)T));
        (await OrderStatus(O1)).Should().Be("PARTIALLY_DELIVERED");
    }

    [Fact]
    public async Task IT_B10_099_Order_Fully_Delivered()
    {
        await Seeder.Qc10Async(S0.TSew02.TeamId, Ol1, K.Qa2, 20);
        await Seeder.Qc10Async(S0.TSew02.TeamId, Ol2, K.Qa2, 10);
        await Seeder.StockIn10Async(K.O1, K.Qa.EmployeeId, Wh, default, (Ol1, 100), (Ol2, 50));
        await Seeder.Dispatch10Async(K.O1, "DELIVERED", Wh, default, (Ol1, 70), (Ol2, 30));
        var last = await Seeder.Dispatch10Async(K.O1, "IN_DELIVERY", Wh, default, (Ol1, 30), (Ol2, 20));
        Ok(await Post("acc", Confirm(last), Received(last, T)));
        (await OrderStatus(O1)).Should().Be("DELIVERED");
    }

    [Theory]
    [InlineData("IT_B10_100", null)]
    [InlineData("IT_B10_101", -1)]
    [InlineData("IT_B10_102", 1)]
    public async Task Confirm_Bad_Date(string caseId, int? offset)
    {
        _ = caseId;
        var d = await DnAsync("IN_DELIVERY");
        object body = offset is null ? new { RowVer = B64(d.RowVer) } : Received(d, T.AddDays(offset.Value));
        await Reject("acc", P, Confirm(d), body, caseId == "IT_B10_101" ? "409:WAREHOUSE_INVALID_REFERENCE" : "400");
    }

    [Fact]
    public async Task IT_B10_103_Confirm_Pending()
    {
        var d = await DnAsync();
        await Reject("acc", P, Confirm(d), Received(d, T), "409");
    }

    [Fact]
    public async Task IT_B10_104_Confirm_Stale_RowVer()
    {
        var d = await DnAsync("IN_DELIVERY");
        var body = Received(d, T);
        d.Note = "đổi";
        await Db.SaveChangesAsync();
        await Reject("acc", P, Confirm(d), body, "409:COMMON_CONCURRENCY_CONFLICT");
    }

    [Fact]
    public async Task IT_B10_105_Confirm_Without_Attachment()
    {
        var d = await DnAsync("IN_DELIVERY");
        await Db.Attachments.Where(x => x.OwnerType == "DISPATCH_NOTE" && x.OwnerId == d.DispatchNoteId && x.Purpose == "SIGNED_DELIVERY_NOTE").ExecuteDeleteAsync();
        var r = await Post("acc", Confirm(d), Received(d, T));
        Expect(r, "409:DISPATCH_DELIVERY_PHOTO_REQUIRED"); // bắt buộc ảnh biên bản
        (await Dn(d.DispatchNoteId)).Status.Should().Be("IN_DELIVERY");
    }

    [Fact]
    public async Task IT_B10_106_Confirm_Twice()
    {
        var d = await DnAsync("DELIVERED");
        await Reject("acc", P, Confirm(d), Received(d, T), "409");
        (await Dn(d.DispatchNoteId)).CustomerReceivedDate.Should().Be(T);
    }

    [Fact]
    public async Task IT_B10_108_Detail_With_Trip()
    {
        var d = await DnAsync("IN_DELIVERY");
        await Seeder.Trip10Async(K.V1.VehicleId, 5000, T, dispatchNoteId: d.DispatchNoteId);
        var r = await Read("acc", $"{AcDn}/{d.DispatchNoteId}");
        B1Json.Str(r.Data, "vehiclePlate").Should().Be(K.V1.PlateNumber);
        B1Json.Str(r.Data, "driverName").Should().Be("Tài xế B10");
    }

    [Fact]
    public async Task IT_B10_109_Accountant_List_Filters()
    {
        var shipped = await DnAsync("IN_DELIVERY", 10);
        var pending = await Seeder.Dispatch10Async(K.O1, "PENDING", Wh, default, (Ol1, 5));
        var r = await Read("acc", $"{AcDn}?status=IN_DELIVERY&orderId={O1}");
        Ids(r, "dispatchNoteId").Should().Contain(shipped.DispatchNoteId).And.NotContain(pending.DispatchNoteId);
    }
}
