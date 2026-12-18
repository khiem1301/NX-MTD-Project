using FluentAssertions;
using Integration.Tests.Batch1;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;
using static Integration.Tests.Batch12.B12Url;

namespace Integration.Tests.Batch12;

/// <summary>IT_B12_001–017, 019–030, 032–042, 132 — thanh toán đơn.</summary>
public sealed class B12OrderPaymentTests(ITestOutputHelper output) : B12TestBase(output)
{
    private static readonly HttpMethod Pu = HttpMethod.Put;
    private int Id => O1.O.OrderId;

    private Task<Api> List(string state) => Read("acc", $"{Pay}?state={state}&page=1&pageSize=100&keyword={O1.O.OrderCode}");

    [Fact]
    public async Task IT_B12_001_List_NotSet()
    {
        var r = await List("NotSet");
        r.Items().Should().Contain(e => JInt(e, "orderId") == Id).And.OnlyContain(e => JStr(e, "state") == "NotSet");
    }

    [Fact]
    public async Task IT_B12_002_Detail()
    {
        var r = await Read("acc", $"{Pay}/{Id}");
        JDec(r.Data, "orderAmount").Should().Be(10_000_000m);
        JDec(r.Data, "finalAmount").Should().BeNull();
        r.Data.GetProperty("payments").GetArrayLength().Should().Be(0);
        JStr(r.Data, "rowVer").Should().NotBeNullOrEmpty();
        r.Body.Should().NotContainEquivalentOf("cmtUnitPrice");
    }

    [Fact]
    public Task IT_B12_003_Not_Found() => Deny("acc", G, $"{Pay}/999999", null, 404);

    [Fact]
    public async Task IT_B12_004_Unknown_State()
    {
        var before = await Snap();
        var r = await Get("acc", $"{Pay}?state=Foo");
        Expect(r, "200", "400");
        if (r.Code == 200) r.Items().Should().BeEmpty();
        await Same(before);
    }

    private async Task<object> Final(decimal amount, string? reason, string? ver = null) => new { amount, reason, rowVer = ver ?? await RowVer1() };

    private async Task<Api> PutFinal(object body) => await Put("acc", $"{Pay}/{Id}/final-amount", body);

    [Fact]
    public async Task IT_B12_005_Set_Final()
    {
        var old = await RowVer1();
        var audit = await LastAuditAsync();
        Ok(await PutFinal(await Final(9_500_000, "Trừ 500k hàng lỗi")));
        var o = await Order(Id);
        (o.FinalAmount, o.FinalAmountReason).Should().Be(((decimal?)9_500_000m, "Trừ 500k hàng lỗi"));
        var dbNow = (await Q(db => db.Database.SqlQueryRaw<DateTime>("SELECT dbo.fn_VnNow() AS Value").ToListAsync()))[0];
        o.FinalAmountSetAt.Should().NotBeNull();
        new[] { Clock.Now, dbNow }.Should().Contain(n => (n - o.FinalAmountSetAt!.Value).Duration() < TimeSpan.FromMinutes(5));
        B64(o.RowVer).Should().NotBe(old);
        (await AuditedAfter(audit)).Should().BeTrue();
    }

    [Fact]
    public async Task IT_B12_006_First_Time_Without_Reason()
    {
        var r = await PutFinal(await Final(9_500_000, null));
        Expect(r, "200", "400", "409:COMMON_CONSTRAINT_VIOLATION");
        var o = await Order(Id);
        if (r.Code == 200) o.FinalAmountReason.Should().NotBeNull();
        else o.FinalAmount.Should().BeNull();
    }

    [Theory]
    [InlineData("IT_B12_007", -500000, "Khách trả lại hàng")]
    [InlineData("IT_B12_008", 0, "Bù trừ hết")]
    public async Task Final_Boundary(string caseId, int amount, string reason)
    {
        _ = caseId;
        Ok(await PutFinal(await Final(amount, reason)));
        (await Order(Id)).FinalAmount.Should().Be(amount);
    }

    [Fact]
    public async Task IT_B12_009_Edit_Final()
    {
        await SetFinalAsync();
        var setAt = O1.O.FinalAmountSetAt;
        Ok(await PutFinal(await Final(9_600_000, "Điều chỉnh lại")));
        var o = await Order(Id);
        (o.FinalAmount, o.FinalAmountReason, o.FinalAmountSetAt).Should().Be(((decimal?)9_600_000m, "Điều chỉnh lại", setAt));
    }

    [Fact]
    public async Task IT_B12_010_Edit_Without_Reason()
    {
        await SetFinalAsync();
        await Reject("acc", Pu, $"{Pay}/{Id}/final-amount", await Final(9_600_000, null), "400");
        (await Order(Id)).FinalAmount.Should().Be(9_500_000m);
    }

    [Fact]
    public async Task IT_B12_011_Edit_After_24h()
    {
        await SetFinalAsync(Clock.Now.AddHours(-24).AddMinutes(-1));
        await Reject("acc", Pu, $"{Pay}/{Id}/final-amount", await Final(9_600_000, "Sửa"), "409", "400");
    }

    [Fact]
    public async Task IT_B12_012_Edit_Before_24h()
    {
        await SetFinalAsync(Clock.Now.AddHours(-24).AddMinutes(1));
        Ok(await PutFinal(await Final(9_600_000, "Sửa")));
        (await Order(Id)).FinalAmount.Should().Be(9_600_000m);
    }

    private async Task<string> StaleAsync()
    {
        var old = await RowVer1();
        O1.O.Note = "đổi";
        await Db.SaveChangesAsync();
        return old;
    }

    [Fact]
    public async Task IT_B12_013_Stale_RowVer()
    {
        var old = await StaleAsync();
        await Reject("acc", Pu, $"{Pay}/{Id}/final-amount", await Final(9_500_000, "x", old), "409:COMMON_CONCURRENCY_CONFLICT");
    }

    [Fact]
    public async Task IT_B12_014_Reason_500()
    {
        Ok(await PutFinal(await Final(9_500_000, Str(500))));
        (await Order(Id)).FinalAmountReason.Should().HaveLength(500);
    }

    [Fact]
    public async Task IT_B12_015_Reason_501() => await Reject("acc", Pu, $"{Pay}/{Id}/final-amount", await Final(9_500_000, Str(501)), "400");

    [Fact]
    public async Task IT_B12_016_Amount_Overflow() => await Reject("acc", Pu, $"{Pay}/{Id}/final-amount",
        $"{{\"amount\":1e17,\"reason\":\"x\",\"rowVer\":\"{await RowVer1()}\"}}", "400");

    [Fact]
    public async Task IT_B12_017_Order_Not_Delivered()
    {
        // Đặc tả mới: đơn chưa giao vẫn chốt được giá trị (app không kiểm trạng thái đơn).
        var r = await PutFinal2(O2.O.OrderId, new { amount = 1000, reason = "x", rowVer = B64(O2.O.RowVer) });
        r.Code.Should().Be(200, r.ToString());
    }

    private async Task<Api> PutFinal2(int orderId, object body) => await Put("acc", $"{Pay}/{orderId}/final-amount", body);

    private async Task<Dictionary<string, object?>> Payment(decimal amount = 5_000_000, string method = "BankTransfer", string note = "Đợt 1") => new()
    {
        ["paymentDate"] = T, ["amount"] = amount, ["paymentMethod"] = method, ["paymentNote"] = note, ["rowVer"] = await RowVer1(),
    };

    private async Task<Api> AddPay(Dictionary<string, object?> body) => await Post("acc", $"{Pay}/{Id}/payments", body);

    [Fact]
    public async Task IT_B12_019_Add_Payment()
    {
        await SetFinalAsync();
        var old = await RowVer1();
        var audit = await LastAuditAsync();
        Ok(await AddPay(await Payment()));
        var p = (await Payments(Id)).Should().ContainSingle().Subject;
        (p.Amount, p.PaymentMethod, p.UpdatedAt, p.EditReason).Should().Be((5_000_000m, "BANK_TRANSFER", (DateTime?)null, (string?)null));
        p.CreatedAt.Should().NotBe(default);
        (await RowVer1()).Should().NotBe(old);
        (await AuditedAfter(audit)).Should().BeTrue();
    }

    [Fact]
    public async Task IT_B12_020_Partial_State()
    {
        await SetFinalAsync();
        await AddPaymentAsync(Id, 5_000_000);
        var r = await List("Partial");
        var row = r.Items().Single(e => JInt(e, "orderId") == Id);
        (JStr(row, "state"), JDec(row, "paidAmount")).Should().Be(("Partial", (decimal?)5_000_000m));
    }

    [Fact]
    public async Task IT_B12_021_Settled()
    {
        await SetFinalAsync();
        await AddPaymentAsync(Id, 5_000_000);
        Ok(await AddPay(await Payment(4_500_000)));
        JStr(Ok(await Get("acc", $"{Pay}/{Id}")).Data, "state").Should().Be("Settled");
        var list = await Payments(Id);
        list.Should().HaveCount(2);
        list.Sum(x => x.Amount).Should().Be(9_500_000m);
    }

    [Fact]
    public async Task IT_B12_022_Above_Final()
    {
        await SetFinalAsync();
        await AddPaymentAsync(Id, 9_500_000);
        var r = await AddPay(await Payment(1));
        Expect(r, "200", "400");
        (await Payments(Id)).Should().HaveCount(r.Code == 200 ? 2 : 1);
    }

    [Theory]
    [InlineData("IT_B12_023", 0, "BankTransfer", 0, "409:COMMON_CONSTRAINT_VIOLATION")]
    [InlineData("IT_B12_026", 100, "Card", 0, "409:COMMON_CONSTRAINT_VIOLATION")]
    [InlineData("IT_B12_028", 100, "Cash", 501, null)]
    public async Task Bad_Payment(string caseId, int amount, string method, int noteLength, string? alt)
    {
        _ = caseId;
        await SetFinalAsync();
        var body = await Payment(amount, method, noteLength > 0 ? Str(noteLength) : "x");
        await Reject("acc", P, $"{Pay}/{Id}/payments", body, alt is null ? ["400"] : ["400", alt]);
    }

    [Fact]
    public async Task IT_B12_024_Refund()
    {
        await SetFinalAsync();
        var r = await AddPay(await Payment(-1_000_000, note: "Hoàn tiền"));
        Expect(r, "200", "400");
        if (r.Code == 200) (await Payments(Id)).Single().Amount.Should().Be(-1_000_000m);
    }

    [Fact]
    public async Task IT_B12_025_Upper_Method()
    {
        await SetFinalAsync();
        var r = await AddPay(await Payment(method: "BANK_TRANSFER"));
        Expect(r, "200", "400");
        if (r.Code == 200) (await Payments(Id)).Single().PaymentMethod.Should().Be("BANK_TRANSFER");
    }

    [Fact]
    public async Task IT_B12_027_Missing_PaymentDate()
    {
        await SetFinalAsync();
        var body = await Payment();
        body.Remove("paymentDate");
        await Reject("acc", P, $"{Pay}/{Id}/payments", body, "400");
    }

    [Fact]
    public async Task IT_B12_029_Payment_Stale_RowVer()
    {
        await SetFinalAsync();
        var body = await Payment();
        await StaleAsync();
        await Reject("acc", P, $"{Pay}/{Id}/payments", body, "409:COMMON_CONCURRENCY_CONFLICT");
    }

    [Fact]
    public async Task IT_B12_030_Payment_Without_Final()
    {
        var r = await AddPay(await Payment());
        Expect(r, "200", "400", "409");
        (await Payments(Id)).Should().HaveCount(r.Code == 200 ? 1 : 0);
    }

    private async Task<(int PaymentId, Dictionary<string, object?> Body)> EditableAsync(DateTime? createdAt = null)
    {
        await SetFinalAsync();
        var p = await AddPaymentAsync(Id, 5_000_000, createdAt);
        var body = await Payment(5_200_000, "Cash", "Sửa");
        body["reason"] = "Nhập nhầm số";
        return (p.OrderPaymentId, body);
    }

    private string Edit(int paymentId) => $"{Pay}/{Id}/payments/{paymentId}";

    [Fact]
    public async Task IT_B12_032_Edit_Payment()
    {
        var (pid, body) = await EditableAsync();
        var old = await RowVer1();
        var audit = await LastAuditAsync();
        Ok(await Put("acc", Edit(pid), body));
        var p = (await Payments(Id)).Single();
        (p.Amount, p.PaymentMethod, p.EditReason).Should().Be((5_200_000m, "CASH", "Nhập nhầm số"));
        p.UpdatedAt.Should().NotBeNull();
        (await AuditedAfter(audit)).Should().BeTrue();
        (await RowVer1()).Should().NotBe(old);
    }

    [Fact]
    public async Task IT_B12_033_Edit_Without_Reason()
    {
        var (pid, body) = await EditableAsync();
        body.Remove("reason");
        await Reject("acc", Pu, Edit(pid), body, "400");
        (await Payments(Id)).Single().UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task IT_B12_034_Edit_Payment_After_24h()
    {
        var (pid, body) = await EditableAsync(Clock.Now.AddHours(-24).AddMinutes(-1));
        await Reject("acc", Pu, Edit(pid), body, "409", "400");
    }

    [Fact]
    public async Task IT_B12_035_Edit_Payment_Before_24h()
    {
        var (pid, body) = await EditableAsync(Clock.Now.AddHours(-24).AddMinutes(1));
        Ok(await Put("acc", Edit(pid), body));
        (await Payments(Id)).Single().Amount.Should().Be(5_200_000m);
    }

    [Fact]
    public async Task IT_B12_036_Payment_Of_Other_Order()
    {
        var (_, body) = await EditableAsync();
        await Reject("acc", Pu, Edit(Op9.OrderPaymentId), body, "404", "400");
    }

    [Fact]
    public async Task IT_B12_037_Edit_To_Zero()
    {
        var (pid, body) = await EditableAsync();
        body["amount"] = 0;
        await Reject("acc", Pu, Edit(pid), body, "400", "409");
    }

    [Fact]
    public async Task IT_B12_038_Edit_Stale_RowVer()
    {
        var (pid, body) = await EditableAsync();
        await StaleAsync();
        await Reject("acc", Pu, Edit(pid), body, "409:COMMON_CONCURRENCY_CONFLICT");
    }

    [Fact]
    public async Task IT_B12_039_No_Delete_Endpoint()
    {
        var (pid, _) = await EditableAsync();
        var before = await Snap();
        var r = await Del("acc", Edit(pid));
        r.Code.Should().BeOneOf([404, 405], r.ToString());
        await Same(before);
    }

    [Theory]
    [InlineData("IT_B12_040", "adm", "GET", 403)]
    [InlineData("IT_B12_041", "mgr", "PUT", 403)]
    [InlineData("IT_B12_042", "anonymous", "GET", 401)]
    public async Task Payment_Rbac(string caseId, string who, string method, int code)
    {
        _ = caseId;
        var url = method == "PUT" ? $"{Pay}/{Id}/final-amount" : Pay;
        await Rbac(who, new HttpMethod(method), url, method == "PUT" ? await Final(1, "x") : null, code);
    }

    [Fact]
    public async Task IT_B12_132_Check_Edit_Reason()
    {
        var before = await Snap();
        var act = () => Q(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO dbo.OrderPayment (OrderId, PaymentDate, Amount, PaymentMethod, UpdatedAt, EditReason) VALUES ({Id}, {T}, 1, 'CASH', {Clock.Now}, NULL)"));
        (await act.Should().ThrowAsync<Microsoft.Data.SqlClient.SqlException>()).Which.Message.Should().Contain("CHECK");
        await Same(before);
    }
}
