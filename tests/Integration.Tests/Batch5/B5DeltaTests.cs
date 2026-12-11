using System.Text.Json;
using FluentAssertions;
using Integration.Tests.Batch1;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;

namespace Integration.Tests.Batch5;

/// <summary>IT_B5_123–173 — Delta: E23 sửa đơn mua, E24 budget-check, E25 giá trị thực tế, E13 không còn ActualAmount.</summary>
public sealed class B5DeltaTests(ITestOutputHelper output) : B5TestBase(output)
{
    // ------------------------------------------------------------------ seed
    // Mốc 24 giờ seed theo Clock.Now (đồng hồ giả inject vào ứng dụng).

    private async Task<PurchaseOrder> NewPoAsync(string goods, DateTime createdAt, int? orderId = null)
    {
        var po = new PurchaseOrder
        {
            PoCode = "PO-D5-" + Guid.NewGuid().ToString("N")[..8], OrderId = orderId, SupplierId = B.Su1.SupplierId, GoodsStatus = goods,
            PaymentStatus = PurchaseOrderStatuses.Unpaid, OrderDate = T, ExpectedDeliveryCount = 1, ExpectedDeliveryDate = T.AddDays(3),
            CreatedAt = createdAt, RejectReason = goods == PurchaseGoodsStatuses.Rejected ? "Hủy" : null,
        };
        Db.PurchaseOrders.Add(po);
        await Db.SaveChangesAsync();
        return po;
    }

    private async Task<(PurchaseOrder Po, PurchaseOrderLine L1, PurchaseOrderLine L2)> SeedXAsync(double hoursAgo = 1)
    {
        var po = await NewPoAsync(PurchaseGoodsStatuses.Ordered, Clock.Now.AddHours(-hoursAgo));
        var l1 = new PurchaseOrderLine { PurchaseOrderId = po.PurchaseOrderId, MaterialId = B.Ma1.MaterialId, OrderedQty = 100m, UnitPrice = 10_000m };
        var l2 = new PurchaseOrderLine { PurchaseOrderId = po.PurchaseOrderId, MaterialId = B.Ma3.MaterialId, OrderedQty = 50m, UnitPrice = 20_000m };
        Db.PurchaseOrderLines.AddRange(l1, l2);
        Db.DeliveryScheduleDates.Add(new DeliveryScheduleDate { PurchaseOrderId = po.PurchaseOrderId, SeqNo = 1, DeliveryDate = T.AddDays(3) });
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
        return (po, l1, l2);
    }

    private async Task PayAsync(int poId)
    {
        await Db.PurchaseOrders.Where(p => p.PurchaseOrderId == poId).ExecuteUpdateAsync(u => u
            .SetProperty(p => p.PaymentStatus, PurchasePaymentStatuses.PartiallyPaid).SetProperty(p => p.PaidAmount, 100_000m)
            .SetProperty(p => p.PaymentDate, T).SetProperty(p => p.PaymentMethod, PaymentMethods.BankTransfer));
        Db.PurchasePayments.Add(new PurchasePayment { PurchaseOrderId = poId, PaymentDate = T, Amount = 100_000m, PaymentMethod = PaymentMethods.BankTransfer, CreatedAt = Clock.Now });
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
    }

    private async Task ReceiptAsync(PurchaseOrder po, PurchaseOrderLine line, string status)
    {
        var confirmed = status == ReceiptStatuses.Confirmed;
        var receipt = new MaterialReceipt
        {
            ReceiptCode = "GRN-D5-" + Guid.NewGuid().ToString("N")[..8], PurchaseOrderId = po.PurchaseOrderId, Source = MaterialSources.Supplier, ReceiptDate = T,
            Status = status, SubmittedAt = Clock.Now, ConfirmedBy = confirmed ? S0.Wh.EmployeeId : null, ConfirmedAt = confirmed ? Clock.Now : null,
        };
        Db.MaterialReceipts.Add(receipt);
        await Db.SaveChangesAsync();
        Db.MaterialReceiptLines.Add(new MaterialReceiptLine { MaterialReceiptId = receipt.MaterialReceiptId, PurchaseOrderLineId = line.PurchaseOrderLineId, MaterialId = line.MaterialId, AcceptedQty = 10m });
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
    }

    private static object ELine(int id, decimal qty, decimal price) => new { PurchaseOrderLineId = id, OrderedQty = qty, UnitPrice = price };

    private static Dictionary<string, object?> Edit(PurchaseOrderLine l1, PurchaseOrderLine l2, string? reason = "NCC báo đổi giá") => new()
    {
        ["OrderDate"] = T, ["ExpectedDeliveryCount"] = 2, ["ExpectedDeliveryDates"] = new[] { T.AddDays(7), T.AddDays(12) }, ["Note"] = "Sửa SL",
        ["Lines"] = new[] { ELine(l1.PurchaseOrderLineId, 120m, 10_000m), ELine(l2.PurchaseOrderLineId, 50m, 19_000m) },
        ["Reason"] = reason,
    };

    private Task<Api> PutPo(int id, object body, string who = "manager") => Call(who, Put, $"{PO}/{id}", body);

    private async Task AssertEditedAsync(PurchaseOrder po, PurchaseOrderLine l1, PurchaseOrderLine l2)
    {
        var now = await PoAsync(po.PurchaseOrderId);
        (now.OrderDate, now.ExpectedDeliveryCount, now.ExpectedDeliveryDate, now.ExpectedDeliveryDateTo, now.Note)
            .Should().Be(((DateOnly?)T, (short?)2, (DateOnly?)T.AddDays(7), (DateOnly?)T.AddDays(12), "Sửa SL"));
        now.RowVer.Should().NotEqual(po.RowVer);
        now.SupplierId.Should().Be(po.SupplierId);
        var lines = await PolsAsync(po.PurchaseOrderId);
        lines.Single(x => x.PurchaseOrderLineId == l1.PurchaseOrderLineId).OrderedQty.Should().Be(120m);
        var second = lines.Single(x => x.PurchaseOrderLineId == l2.PurchaseOrderLineId);
        (second.UnitPrice, second.Amount, second.MaterialId).Should().Be((19_000m, (decimal?)950_000m, l2.MaterialId));
        await using var db = NewDb();
        (await db.DeliveryScheduleDates.AsNoTracking().Where(d => d.PurchaseOrderId == po.PurchaseOrderId).OrderBy(d => d.SeqNo).Select(d => (int)d.SeqNo).ToListAsync())
            .Should().Equal(1, 2);
    }

    private async Task AssertEditOkAsync(string who = "manager", double hoursAgo = 1)
    {
        var x = await SeedXAsync(hoursAgo);
        var r = await PutPo(x.Po.PurchaseOrderId, Edit(x.L1, x.L2), who);
        r.Code.Should().Be(200, r.ToString());
        r.Root.GetProperty("success").GetBoolean().Should().BeTrue();
        await AssertEditedAsync(x.Po, x.L1, x.L2);
    }

    private static void Refused(Api r) => r.Code.Should().BeInRange(400, 499, r.ToString());

    // ------------------------------------------------------------------ E23

    [Fact] public Task IT_B5_123_Manager_Edits_Purchase_Order() => AssertEditOkAsync();
    [Fact] public Task IT_B5_124_Admin_Edits_Purchase_Order() => AssertEditOkAsync("admin");
    [Fact] public Task IT_B5_125_Edit_Just_Inside_24_Hours() => AssertEditOkAsync(hoursAgo: 24 - 1.0 / 60);

    [Fact]
    public async Task IT_B5_126_Edit_After_24_Hours_Is_Refused()
    {
        var x = await SeedXAsync(24 + 1.0 / 60);
        var before = await Snap5();
        Refused(await PutPo(x.Po.PurchaseOrderId, Edit(x.L1, x.L2)));
        await Unchanged(before);
    }

    [Fact]
    public async Task IT_B5_127_Edit_With_Confirmed_Receipt_Is_Refused()
    {
        var x = await SeedXAsync();
        await ReceiptAsync(x.Po, x.L1, ReceiptStatuses.Confirmed);
        var before = await Snap5();
        Refused(await PutPo(x.Po.PurchaseOrderId, Edit(x.L1, x.L2)));
        await Unchanged(before);
    }

    [Fact]
    public async Task IT_B5_128_Edit_With_Pending_Receipt()
    {
        var x = await SeedXAsync();
        await ReceiptAsync(x.Po, x.L1, ReceiptStatuses.Pending);
        var before = await Snap5();
        var r = await PutPo(x.Po.PurchaseOrderId, Edit(x.L1, x.L2));
        r.ShouldNotBeServerError();
        if (r.Code == 200) await AssertEditedAsync(x.Po, x.L1, x.L2);
        else { Refused(r); await Unchanged(before); }
    }

    [Fact]
    public async Task IT_B5_129_Edit_Paid_Order_Is_Refused()
    {
        var x = await SeedXAsync();
        await PayAsync(x.Po.PurchaseOrderId);
        var before = await Snap5();
        Refused(await PutPo(x.Po.PurchaseOrderId, Edit(x.L1, x.L2)));
        await Unchanged(before);
    }

    private async Task AssertBadEditAsync(Func<PurchaseOrderLine, PurchaseOrderLine, Dictionary<string, object?>> body)
    {
        var x = await SeedXAsync();
        var before = await Snap5();
        var r = await PutPo(x.Po.PurchaseOrderId, body(x.L1, x.L2));
        r.Code.Should().Be(400, r.ToString());
        await Unchanged(before);
    }

    [Fact]
    public async Task IT_B5_130_Edit_Without_Reason_Returns_400()
    {
        await AssertBadEditAsync((a, b) => Edit(a, b, ""));
        await AssertBadEditAsync((a, b) => { var d = Edit(a, b); d.Remove("Reason"); return d; });
    }

    [Fact]
    public async Task IT_B5_131_Reason_Of_500_Characters_Is_Accepted()
    {
        var x = await SeedXAsync();
        var r = await PutPo(x.Po.PurchaseOrderId, Edit(x.L1, x.L2, new string('ạ', 500)));
        r.Code.Should().Be(200, r.ToString());
        await AssertEditedAsync(x.Po, x.L1, x.L2);
    }

    [Fact]
    public Task IT_B5_132_Reason_Of_501_Characters_Returns_400() => AssertBadEditAsync((a, b) => Edit(a, b, new string('ạ', 501)));

    [Fact]
    public async Task IT_B5_133_Supplier_Cannot_Be_Changed()
    {
        var x = await SeedXAsync();
        var body = Edit(x.L1, x.L2);
        body["SupplierId"] = B.Su2.SupplierId;
        var r = await PutPo(x.Po.PurchaseOrderId, body);
        r.Code.Should().BeOneOf(new[] { 200, 400 }, r.ToString());
        (await PoAsync(x.Po.PurchaseOrderId)).SupplierId.Should().Be(B.Su1.SupplierId);
    }

    [Fact]
    public async Task IT_B5_134_Line_Of_Another_Order_Is_Refused()
    {
        var x = await SeedXAsync();
        var z = await SeedXAsync();
        var before = await Snap5();
        var r = await PutPo(x.Po.PurchaseOrderId, Edit(x.L1, z.L2));
        r.Code.Should().BeOneOf(new[] { 400, 404 }, r.ToString());
        await Unchanged(before);
    }

    [Fact]
    public async Task IT_B5_135_Missing_Line_Is_Never_Deleted()
    {
        var x = await SeedXAsync();
        var body = Edit(x.L1, x.L2);
        body["Lines"] = new[] { ELine(x.L1.PurchaseOrderLineId, 120m, 10_000m) };
        var r = await PutPo(x.Po.PurchaseOrderId, body);
        r.Code.Should().BeOneOf(new[] { 200, 400 }, r.ToString());
        var l2 = (await PolsAsync(x.Po.PurchaseOrderId)).Single(l => l.PurchaseOrderLineId == x.L2.PurchaseOrderLineId);
        (l2.MaterialId, l2.OrderedQty).Should().Be((x.L2.MaterialId, 50m));
    }

    [Fact]
    public Task IT_B5_136_Delivery_Dates_Must_Match_Count() =>
        AssertBadEditAsync((a, b) => { var d = Edit(a, b); d["ExpectedDeliveryDates"] = new[] { T.AddDays(7) }; return d; });

    [Fact]
    public async Task IT_B5_137_Invalid_Quantity_Or_Price_Returns_400()
    {
        foreach (var (qty, price) in new[] { (0m, 10_000m), (-1m, 10_000m), (100m, -1m) })
            await AssertBadEditAsync((a, b) =>
            {
                var d = Edit(a, b);
                d["Lines"] = new[] { ELine(a.PurchaseOrderLineId, qty, price), ELine(b.PurchaseOrderLineId, 50m, 20_000m) };
                return d;
            });
    }

    [Fact]
    public async Task IT_B5_138_Edit_Changes_RowVer_So_Old_Reprice_Conflicts()
    {
        var x = await SeedXAsync();
        var get = await Call("manager", Get, $"{TRK}/{x.Po.PurchaseOrderId}");
        get.Code.Should().Be(200, get.ToString());
        var rv0 = await RvAsync(x.Po.PurchaseOrderId);
        var edit = await PutPo(x.Po.PurchaseOrderId, Edit(x.L1, x.L2));
        edit.Code.Should().Be(200, edit.ToString());

        var r = await Call("manager", Post, $"{TRK}/{x.Po.PurchaseOrderId}/reprice", Rep(rv0, [RLine(x.L1.PurchaseOrderLineId, 1_000m)]));

        r.Code.Should().Be(409, r.ToString());
        await AssertEditedAsync(x.Po, x.L1, x.L2);
        (await PolsAsync(x.Po.PurchaseOrderId)).Single(l => l.PurchaseOrderLineId == x.L1.PurchaseOrderLineId).UnitPrice.Should().Be(10_000m);
    }

    [Fact]
    public async Task IT_B5_139_Accountant_And_WarehouseKeeper_Cannot_Edit()
    {
        var x = await SeedXAsync();
        var before = await Snap5();
        foreach (var who in new[] { "accountant", "warehouse" })
        {
            var r = await PutPo(x.Po.PurchaseOrderId, Edit(x.L1, x.L2), who);
            r.Code.Should().Be(403, r.ToString());
        }

        await Unchanged(before);
    }

    [Fact]
    public async Task IT_B5_140_Anonymous_Cannot_Edit()
    {
        var x = await SeedXAsync();
        var before = await Snap5();
        var r = await PutAsync($"{PO}/{x.Po.PurchaseOrderId}", null, Edit(x.L1, x.L2));
        r.Code.Should().Be(401, r.ToString());
        await Unchanged(before);
    }

    [Fact]
    public async Task IT_B5_141_Edit_Unknown_Order_Returns_404()
    {
        var x = await SeedXAsync();
        var before = await Snap5();
        var r = await PutPo(await MissingPoIdAsync(), Edit(x.L1, x.L2));
        r.Code.Should().Be(404, r.ToString());
        await Unchanged(before);
    }

    private async Task<(Api Po, Api Trk)> ViewsAsync(int id)
    {
        var po = await Call("manager", Get, $"{PO}/{id}");
        var trk = await Call("manager", Get, $"{TRK}/{id}");
        po.Code.Should().Be(200, po.ToString());
        trk.Code.Should().Be(200, trk.ToString());
        return (po, trk);
    }

    private static bool? Permission(Api r, string name) => B1Json.Bool(B1Json.Prop(r.Data, "permissions")!.Value, name);

    [Fact]
    public async Task IT_B5_142_Editable_Order_Exposes_Edit_Flags()
    {
        var x = await SeedXAsync();
        var before = await Snap5();
        var (po, trk) = await ViewsAsync(x.Po.PurchaseOrderId);
        B1Json.Bool(po.Data, "canEdit").Should().BeTrue(po.Body);
        B1Json.Str(po.Data, "orderDate").Should().Be(T.ToString("yyyy-MM-dd"));
        Arr(po.Data, "expectedDeliveryDates").Select(d => d.GetString()).Should().Equal(T.AddDays(3).ToString("yyyy-MM-dd"));
        Permission(trk, "canEditOrder").Should().BeTrue(trk.Body);
        await Unchanged(before);
    }

    [Fact]
    public async Task IT_B5_143_Expired_Or_Paid_Order_Is_Not_Editable()
    {
        var old = await SeedXAsync(25);
        var paid = await SeedXAsync();
        await PayAsync(paid.Po.PurchaseOrderId);
        var before = await Snap5();
        foreach (var id in new[] { old.Po.PurchaseOrderId, paid.Po.PurchaseOrderId })
        {
            var (po, trk) = await ViewsAsync(id);
            B1Json.Bool(po.Data, "canEdit").Should().BeFalse(po.Body);
            Permission(trk, "canEditOrder").Should().BeFalse(trk.Body);
        }

        await Unchanged(before);
    }

    // ------------------------------------------------------------------ E24 budget-check

    private async Task OrderPoAsync(int orderId, int orderMaterialId, string goods, decimal qty)
    {
        var po = await NewPoAsync(goods, Clock.Now.AddDays(-1), orderId);
        Db.PurchaseOrderLines.Add(new PurchaseOrderLine { PurchaseOrderId = po.PurchaseOrderId, OrderMaterialId = orderMaterialId, OrderedQty = qty, UnitPrice = 10_000m });
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
    }

    /// <summary>Đơn OD1: gia công 10 000 000, ngưỡng NVL = percent %; đã có đơn mua 600 000.</summary>
    private async Task<int> SeedBudgetAsync(decimal? percent = 10m)
    {
        var id = D.Od1.OrderId;
        await Db.OrderLines.Where(l => l.OrderLineId == D.Ol1.OrderLineId).ExecuteUpdateAsync(u => u.SetProperty(l => l.CmtUnitPrice, 66_000m));
        await Db.OrderLines.Where(l => l.OrderLineId == D.Ol2.OrderLineId).ExecuteUpdateAsync(u => u.SetProperty(l => l.CmtUnitPrice, 68_000m));
        await Db.CustomerOrders.Where(o => o.OrderId == id).ExecuteUpdateAsync(u => u.SetProperty(o => o.MaterialBudgetPercent, percent));
        var om = new OrderMaterial { OrderId = id, MaterialId = B.Ma1.MaterialId, RequiredQty = 1000m, CustomerQty = 0m };
        Db.OrderMaterials.Add(om);
        await Db.SaveChangesAsync();
        await OrderPoAsync(id, om.OrderMaterialId, PurchaseGoodsStatuses.Ordered, 60m);
        await using var db = NewDb();
        (await db.OrderLines.AsNoTracking().Where(l => l.OrderId == id).SumAsync(l => l.OrderedQty * l.CmtUnitPrice)).Should().Be(10_000_000m, "seed SEED-BUDGET");
        return id;
    }

    private Task<Api> Budget(string query, string who = "manager") => Call(who, Get, $"{PO}/budget-check?{query}");

    private async Task AssertBudgetAsync(int orderId, string amount, bool over)
    {
        var before = await Snap5();
        var r = await Budget($"orderId={orderId}&amount={amount}");
        r.Code.Should().Be(200, r.ToString());
        r.Data.EnumerateObject().Select(p => p.Name).Should().Equal("isOverBudget");
        B1Json.Bool(r.Data, "isOverBudget").Should().Be(over, r.Body);
        await Unchanged(before);
    }

    [Fact] public async Task IT_B5_144_Within_Budget() => await AssertBudgetAsync(await SeedBudgetAsync(), "300000", false);
    [Fact] public async Task IT_B5_145_Over_Budget() => await AssertBudgetAsync(await SeedBudgetAsync(), "500000", true);
    [Fact] public async Task IT_B5_146_Exactly_At_Budget() => await AssertBudgetAsync(await SeedBudgetAsync(), "400000", false);
    [Fact] public async Task IT_B5_147_One_Cent_Over_Budget() => await AssertBudgetAsync(await SeedBudgetAsync(), "400000.01", true);
    [Fact] public async Task IT_B5_148_No_Budget_Percent_Never_Over() => await AssertBudgetAsync(await SeedBudgetAsync(null), "99999999", false);

    [Fact]
    public async Task IT_B5_149_Rejected_Purchase_Order_Is_Not_Counted()
    {
        var id = await SeedBudgetAsync();
        await using var db = NewDb();
        var om = await db.OrderMaterials.AsNoTracking().Where(o => o.OrderId == id && o.MaterialId == B.Ma1.MaterialId).Select(o => o.OrderMaterialId).SingleAsync();
        await OrderPoAsync(id, om, PurchaseGoodsStatuses.Rejected, 50m);
        await AssertBudgetAsync(id, "300000", false);
    }

    [Fact] public async Task IT_B5_150_Zero_Percent_Budget() => await AssertBudgetAsync(await SeedBudgetAsync(0m), "1", true);

    [Fact]
    public async Task IT_B5_151_Unknown_Order_Returns_404()
    {
        var before = await Snap5();
        var r = await Budget("orderId=999999999&amount=1000");
        r.Code.Should().Be(404, r.ToString());
        await Unchanged(before);
    }

    [Fact]
    public async Task IT_B5_152_Missing_OrderId_Or_Bad_Amount_Returns_400()
    {
        var id = await SeedBudgetAsync();
        var before = await Snap5();
        // Chốt Spec: thiếu orderId → 404; amount sai kiểu → 400.
        foreach (var (query, expected) in new[] { ("amount=1000", 404), ($"orderId={id}&amount=abc", 400) })
        {
            var r = await Budget(query);
            r.Code.Should().Be(expected, r.ToString());
        }

        await Unchanged(before);
    }

    [Fact]
    public async Task IT_B5_153_Zero_Or_Negative_Amount()
    {
        var id = await SeedBudgetAsync();
        var before = await Snap5();
        foreach (var amount in new[] { "0", "-1" })
        {
            var r = await Budget($"orderId={id}&amount={amount}");
            r.ShouldNotBeServerError();
            r.Code.Should().BeOneOf(new[] { 200, 400 }, r.ToString());
            if (r.Code == 200) B1Json.Bool(r.Data, "isOverBudget").Should().BeFalse(r.Body);
        }

        await Unchanged(before);
    }

    [Fact]
    public async Task IT_B5_154_Accountant_Cannot_Check_Budget()
    {
        var id = await SeedBudgetAsync();
        var before = await Snap5();
        var r = await Budget($"orderId={id}&amount=1", "accountant");
        r.Code.Should().Be(403, r.ToString());
        await Unchanged(before);
    }

    // ------------------------------------------------------------------ E25 giá trị thực tế

    /// <summary>SEED-PO-Y: đơn Chốt không bù; setHoursAgo != null thì đã nhập 850 000 trước đó.</summary>
    private async Task<int> SeedYAsync(double? setHoursAgo = null, string goods = PurchaseGoodsStatuses.ClosedShort)
    {
        var po = await NewPoAsync(goods, Clock.Now.AddDays(-5));
        Db.PurchaseOrderLines.Add(new PurchaseOrderLine { PurchaseOrderId = po.PurchaseOrderId, MaterialId = B.Ma1.MaterialId, OrderedQty = 100m, UnitPrice = 10_000m });
        if (setHoursAgo is { } h)
        {
            po.ActualAmount = 850_000m;
            po.ActualAmountSetAt = Clock.Now.AddHours(-h);
        }

        await Db.SaveChangesAsync();
        await AddProofAsync(po.PurchaseOrderId);
        Db.ChangeTracker.Clear();
        return po.PurchaseOrderId;
    }

    private static Dictionary<string, object?> Actual(byte[]? rowVer, decimal amount = 850_000m, string? reason = null) =>
        new() { ["Amount"] = amount, ["Reason"] = reason, ["RowVer"] = rowVer };

    private Task<Api> SetActual(int id, object body, string who = "accountant") => Call(who, Put, $"{PAY}/{id}/actual-amount", body);

    private async Task<(decimal?, DateTime?)> ActualOfAsync(int id)
    {
        var po = await PoAsync(id);
        return (po.ActualAmount, po.ActualAmountSetAt);
    }

    [Fact]
    public async Task IT_B5_155_First_Actual_Amount_Needs_No_Reason()
    {
        var id = await SeedYAsync();
        var rv = await RvAsync(id);
        var r = await SetActual(id, Actual(rv));
        r.Code.Should().Be(200, r.ToString());
        var po = await PoAsync(id);
        po.ActualAmount.Should().Be(850_000m);
        po.ActualAmountSetAt.Should().NotBeNull();
        var dbNow = (await Db.Database.SqlQueryRaw<DateTime>("SELECT dbo.fn_VnNow() AS [Value]").ToListAsync()).Single();
        new[] { Math.Abs((po.ActualAmountSetAt!.Value - Clock.Now).TotalMinutes), Math.Abs((po.ActualAmountSetAt!.Value - dbNow).TotalMinutes) }
            .Min().Should().BeLessThanOrEqualTo(1);
        po.RowVer.Should().NotEqual(rv);
    }

    private async Task AssertAdjustedAsync(double setHoursAgo)
    {
        var id = await SeedYAsync(setHoursAgo);
        var setAt = (await PoAsync(id)).ActualAmountSetAt;
        var r = await SetActual(id, Actual(await RvAsync(id), 900_000m, "Hóa đơn điều chỉnh"));
        r.Code.Should().Be(200, r.ToString());
        (await ActualOfAsync(id)).Should().Be(((decimal?)900_000m, setAt));
    }

    private async Task AssertActualRefusedAsync(int id, decimal amount, string? reason, int? code = 400)
    {
        var before = await ActualOfAsync(id);
        var snap = await Snap5();
        var r = await SetActual(id, Actual(await RvAsync(id), amount, reason));
        if (code is { } c) r.Code.Should().Be(c, r.ToString());
        else Refused(r);
        (await ActualOfAsync(id)).Should().Be(before);
        await Unchanged(snap);
    }

    [Fact] public Task IT_B5_156_Adjust_With_Reason_Keeps_First_SetAt() => AssertAdjustedAsync(2);
    [Fact] public async Task IT_B5_157_Adjust_Without_Reason_Returns_400() => await AssertActualRefusedAsync(await SeedYAsync(2), 900_000m, null);
    [Fact] public Task IT_B5_158_Adjust_Just_Inside_24_Hours() => AssertAdjustedAsync(24 - 1.0 / 60);

    [Fact]
    public async Task IT_B5_159_Adjust_After_24_Hours_Is_Refused() =>
        await AssertActualRefusedAsync(await SeedYAsync(24 + 1.0 / 60), 900_000m, "Hóa đơn điều chỉnh", null);

    [Fact] public async Task IT_B5_160_Zero_Amount_Returns_400() => await AssertActualRefusedAsync(await SeedYAsync(), 0m, null);
    [Fact] public async Task IT_B5_161_Negative_Amount_Returns_400() => await AssertActualRefusedAsync(await SeedYAsync(), -1m, null);

    [Fact]
    public async Task IT_B5_162_Smallest_Positive_Amount_Is_Accepted()
    {
        var id = await SeedYAsync();
        var r = await SetActual(id, Actual(await RvAsync(id), 0.01m));
        r.Code.Should().Be(200, r.ToString());
        (await PoAsync(id)).ActualAmount.Should().Be(0.01m);
    }

    [Fact]
    public async Task IT_B5_163_Reason_Of_501_Characters_Returns_400() => await AssertActualRefusedAsync(await SeedYAsync(2), 900_000m, new string('ạ', 501));

    [Fact]
    public async Task IT_B5_164_Normal_Order_Cannot_Take_Actual_Amount() =>
        await AssertActualRefusedAsync(await SeedYAsync(goods: PurchaseGoodsStatuses.Ordered), 100_000m, null, null);

    [Fact]
    public async Task IT_B5_165_Stale_RowVer_Returns_409()
    {
        var id = await SeedYAsync();
        var stale = await RvAsync(id);
        await BumpAsync(id);
        var before = await Snap5();
        var r = await SetActual(id, Actual(stale));
        r.Code.Should().Be(409, r.ToString());
        (await ActualOfAsync(id)).Should().Be(((decimal?)null, (DateTime?)null));
        await Unchanged(before);
    }

    [Fact]
    public async Task IT_B5_166_Admin_And_Manager_Cannot_Set_Actual_Amount()
    {
        var id = await SeedYAsync();
        var before = await Snap5();
        foreach (var who in new[] { "admin", "manager" })
        {
            var r = await SetActual(id, Actual(await RvAsync(id)), who);
            r.Code.Should().Be(403, r.ToString());
        }

        (await ActualOfAsync(id)).Should().Be(((decimal?)null, (DateTime?)null));
        await Unchanged(before);
    }

    [Fact]
    public async Task IT_B5_167_Unknown_Order_Actual_Amount_Returns_404()
    {
        var rv = await RvAsync(await SeedYAsync());
        var before = await Snap5();
        var r = await SetActual(await MissingPoIdAsync(), Actual(rv));
        r.Code.Should().Be(404, r.ToString());
        await Unchanged(before);
    }

    private async Task<Api> PaymentViewAsync(int id)
    {
        var r = await Call("accountant", Get, $"{PAY}/{id}");
        r.Code.Should().Be(200, r.ToString());
        return r;
    }

    [Fact]
    public async Task IT_B5_168_Payment_View_Exposes_Actual_Amount_Flags()
    {
        var y = await SeedYAsync();
        var w = await SeedYAsync(goods: PurchaseGoodsStatuses.Ordered);
        var first = await PaymentViewAsync(y);
        Permission(first, "canSetActualAmount").Should().BeTrue(first.Body);
        B1Json.Str(first.Data, "actualAmountSetAt").Should().BeNull();
        var set = await SetActual(y, Actual(await RvAsync(y)));
        set.Code.Should().Be(200, set.ToString());
        var before = await Snap5();
        B1Json.Str((await PaymentViewAsync(y)).Data, "actualAmountSetAt").Should().NotBeNull();
        var normal = await PaymentViewAsync(w);
        Permission(normal, "canSetActualAmount").Should().BeFalse(normal.Body);
        await Unchanged(before);
    }

    // ------------------------------------------------------------------ E13 sau delta

    private Task<Api> ConfirmAsync(int id, Dictionary<string, object?> body) => Call("accountant", Post, $"{PAY}/{id}/confirm", body);

    [Fact]
    public async Task IT_B5_169_Closed_Short_Order_Needs_Actual_Amount_Before_Payment()
    {
        var id = await SeedYAsync();
        var before = await Snap5();
        Refused(await ConfirmAsync(id, Conf(await RvAsync(id), 850_000m)));
        (await PaysAsync(id)).Should().BeEmpty();
        var po = await PoAsync(id);
        po.PaymentStatus.Should().Be(PurchaseOrderStatuses.Unpaid);
        po.PaidAmount.Should().BeNull();
        await Unchanged(before);
    }

    private async Task AssertPaidAfterActualAsync(decimal? extraActual)
    {
        var id = await SeedYAsync();
        var set = await SetActual(id, Actual(await RvAsync(id)));
        set.Code.Should().Be(200, set.ToString());
        var body = Conf(await RvAsync(id), 850_000m);
        if (extraActual is { } extra) body["ActualAmount"] = extra;
        var r = await ConfirmAsync(id, body);
        r.Code.Should().Be(200, r.ToString());
        (await PaysAsync(id)).Should().ContainSingle().Which.Amount.Should().Be(850_000m);
        var po = await PoAsync(id);
        po.PaymentStatus.Should().NotBe(PurchaseOrderStatuses.Unpaid);
        po.ActualAmount.Should().Be(850_000m);
    }

    [Fact] public Task IT_B5_170_Payment_After_Actual_Amount_Succeeds() => AssertPaidAfterActualAsync(null);
    [Fact] public Task IT_B5_171_ActualAmount_In_Confirm_Body_Is_Ignored() => AssertPaidAfterActualAsync(1m);

    [Fact]
    public async Task IT_B5_172_Normal_Order_Pays_Without_Actual_Amount()
    {
        var id = await SeedYAsync(goods: PurchaseGoodsStatuses.Ordered);
        var r = await ConfirmAsync(id, Conf(await RvAsync(id), 1_000_000m));
        r.Code.Should().Be(200, r.ToString());
        (await PaysAsync(id)).Should().ContainSingle();
        (await PoAsync(id)).ActualAmount.Should().BeNull();
    }

    [Fact]
    public async Task IT_B5_173_Check_Constraint_Rejects_Zero_Actual_Amount()
    {
        var id = await SeedYAsync();
        var act = () => Db.Database.ExecuteSqlAsync($"UPDATE dbo.PurchaseOrder SET ActualAmount = 0 WHERE PurchaseOrderId = {id}");
        (await act.Should().ThrowAsync<Microsoft.Data.SqlClient.SqlException>()).Which.Message.Should().Contain("CK_PO_ActualAmount");
        (await PoAsync(id)).ActualAmount.Should().BeNull();
    }
}
