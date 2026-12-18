using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;
using static Integration.Tests.Batch8.B8Url;

namespace Integration.Tests.Batch8;

/// <summary>IT_B8_060–079, 081–085 — phiếu trả.</summary>
public sealed class B8ReturnTests(ITestOutputHelper output) : B8TestBase(output)
{
    private static readonly HttpMethod P = HttpMethod.Post, G = HttpMethod.Get;

    /// <summary>Tổ cắt trả NVL phải chọn lệnh cắt: thêm workOrderId vào body.</summary>
    private Dictionary<string, object?> WithWorkOrder(object body)
    {
        var map = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object?>>(System.Text.Json.JsonSerializer.Serialize(body))!;
        map["workOrderId"] = K.Wo.WorkOrderId;
        return map;
    }

    private static object R(int materialId, decimal qty) => new { MaterialId = materialId, ReturnedQty = qty };

    private object ReturnBody(string? note, params object[] lines) =>
        new { WarehouseType = "MATERIAL", OrderId = K.O1.OrderId, Note = note, Lines = lines };

    private Task<MaterialReturn> NewReturnAsync(Integration.Tests.Batch1.Api r) => ReturnRowAsync(IdOf(r, "materialReturnId"));

    private Task<List<MaterialReturnLine>> ReturnLinesAsync(int id) =>
        Q(db => db.MaterialReturnLines.AsNoTracking().Where(x => x.MaterialReturnId == id).OrderBy(x => x.MaterialReturnLineId).ToListAsync());

    private static string ConfirmUrl(MaterialReturn r) => $"{WkR}/{r.MaterialReturnId}/confirm";
    private static string RejectUrl(MaterialReturn r) => $"{WkR}/{r.MaterialReturnId}/reject";
    private static string CancelUrl(MaterialReturn r) => $"{TlR}/{r.MaterialReturnId}/cancel";

    private static object Full(List<MaterialReturnLine> l, decimal q1 = 20, string? reason = null) =>
        Lines(RL(l[0].MaterialReturnLineId, q1, reason), RL(l[1].MaterialReturnLineId, 5));

    [Fact]
    public async Task IT_B8_060_Create_Material_Return()
    {
        await ReceivedAsync(TC, K.M1.MaterialId, 100);
        var m1 = await OnHand(K.M1.MaterialId);
        var ret = await NewReturnAsync(Ok(await Post("tl_c", TlR, WithWorkOrder(ReturnBody("Trả thừa", R(K.M1.MaterialId, 20), R(K.M9.MaterialId, 5))))));
        ret.ReturnCode.Should().StartWith("TV");
        (ret.Status, ret.ReturningTeamId, ret.MaterialIssueId).Should().Be(("PENDING", TC, (int?)null));
        (await ReturnLinesAsync(ret.MaterialReturnId)).Should().HaveCount(2).And.OnlyContain(x => x.ConfirmedQty == null);
        (await OnHand(K.M1.MaterialId)).Should().Be(m1);
        (await OnHand(K.M9.MaterialId)).Should().Be(0);
    }

    [Fact]
    public async Task IT_B8_061_Sewing_Team_Returns_SemiFinished()
    {
        var issue = new MaterialIssue
        {
            IssueCode = "PC-B8-" + Guid.NewGuid().ToString("N")[..8], WarehouseType = "SEMI_FINISHED", OrderId = K.O1.OrderId, ReceivingTeamId = TS, IssueDate = T,
            IssuedBy = S0.Wh.EmployeeId, Status = "RECEIVED", ReceivedBy = S0.Tl1.EmployeeId, ReceivedAt = Clock.Now, CreatedAt = Clock.Now,
        };
        Db.MaterialIssues.Add(issue);
        await Db.SaveChangesAsync();
        Db.MaterialIssueLines.Add(new MaterialIssueLine
        {
            MaterialIssueId = issue.MaterialIssueId, OrderLineId = K.Ol1.OrderLineId, ProductComponentMaterialId = K.Pcm1.ProductComponentMaterialId, IssuedQty = 50, ConfirmedQty = 50,
        });
        await Db.SaveChangesAsync();
        await Seeder.PostAsync8("SEMI_FINISHED", null, K.Ol1.OrderLineId, K.Pcm1.ProductComponentMaterialId, "MATERIAL_ISSUE", issue.MaterialIssueId, -50, T);

        // Dòng trả không kèm chi tiết (khác dòng tổ đã nhận): app coi là hàng tổ không giữ.
        await Reject("tl_s", P, TlR, new { WarehouseType = "SEMI_FINISHED", OrderId = K.O1.OrderId, Lines = new[] { new { OrderLineId = K.Ol1.OrderLineId, ReturnedQty = 5 } } },
            "409:WAREHOUSE_INVALID_REFERENCE");
        (await Q(db => db.MaterialReturns.CountAsync(x => x.ReturningTeamId == TS))).Should().Be(0);
    }

    [Fact]
    public async Task IT_B8_062_Return_Zero_Qty()
    {
        await ReceivedAsync(TC, K.M1.MaterialId, 100);
        await Deny("tl_c", P, TlR, ReturnBody(null, R(K.M1.MaterialId, 0)), 400, 409);
    }

    [Fact]
    public async Task IT_B8_063_Return_Duplicate_Material()
    {
        await ReceivedAsync(TC, K.M1.MaterialId, 100);
        await Reject("tl_c", P, TlR, ReturnBody(null, R(K.M1.MaterialId, 5), R(K.M1.MaterialId, 6)), "400", "409:COMMON_DUPLICATE");
    }

    [Fact]
    public async Task IT_B8_064_Return_Line_With_Both_Keys()
    {
        await ReceivedAsync(TC, K.M1.MaterialId, 100);
        await Deny("tl_c", P, TlR, ReturnBody(null, new { MaterialId = K.M1.MaterialId, OrderLineId = K.Ol1.OrderLineId, ReturnedQty = 5 }), 400, 409);
    }

    [Fact]
    public async Task IT_B8_065_Return_More_Than_Held()
    {
        await ReceivedAsync(TC, K.M1.MaterialId, 100);
        await Reject("tl_c", P, TlR, WithWorkOrder(ReturnBody(null, R(K.M1.MaterialId, 150))), "409:RETURN_EXCEEDS_ISSUED");
    }

    [Fact]
    public async Task IT_B8_066_Note_500_Chars()
    {
        await ReceivedAsync(TC, K.M1.MaterialId, 100);
        var ret = await NewReturnAsync(Ok(await Post("tl_c", TlR, WithWorkOrder(ReturnBody(Str(500), R(K.M1.MaterialId, 5))))));
        ret.Note.Should().HaveLength(500);
    }

    [Fact]
    public async Task IT_B8_067_Note_501_Chars()
    {
        await ReceivedAsync(TC, K.M1.MaterialId, 100);
        await Deny("tl_c", P, TlR, ReturnBody(Str(501), R(K.M1.MaterialId, 5)), 400);
    }

    [Fact]
    public async Task IT_B8_068_Return_Unknown_Material()
    {
        await ReceivedAsync(TC, K.M1.MaterialId, 100);
        await Deny("tl_c", P, TlR, ReturnBody(null, R(await MissingMaterialIdAsync(), 5)), 400, 404, 409);
    }

    [Fact]
    public async Task IT_B8_069_Returnable_Lists_Held_Items()
    {
        await ReceivedAsync(TC, K.M1.MaterialId, 100);
        await ReceivedAsync(TC, K.M2.MaterialId, 200);
        // Đặc tả mới: tổ cắt trả NVL theo lệnh cắt (workOrderId), không theo đơn hàng.
        var r = await Read("tl_c", $"{TlR}/returnable?warehouseType=MATERIAL&workOrderId={K.Wo.WorkOrderId}");
        decimal? Qty(int materialId) => r.Items().Where(x => JInt(x, "materialId") == materialId)
            .Select(x => JDec(x, "remainingQty") ?? JDec(x, "returnableQty") ?? JDec(x, "holdingQty") ?? JDec(x, "availableQty") ?? JDec(x, "qty")).FirstOrDefault();
        Qty(K.M1.MaterialId).Should().Be(100, r.Body);
        Qty(K.M2.MaterialId).Should().Be(200, r.Body);
    }

    [Fact]
    public Task IT_B8_070_Returnable_Without_WarehouseType() => Deny("tl_c", G, $"{TlR}/returnable", null, 400);

    [Fact]
    public async Task IT_B8_071_Cancel_Pending_Return()
    {
        var (rt, _) = await Rt1HeldAsync();
        var m1 = await OnHand(K.M1.MaterialId);
        Ok(await Post("tl_c", CancelUrl(rt)));
        (await ReturnRowAsync(rt.MaterialReturnId)).Status.Should().Be("CANCELLED");
        (await OnHand(K.M1.MaterialId)).Should().Be(m1);
    }

    [Fact]
    public async Task IT_B8_072_Cancel_Confirmed_Return()
    {
        var (rt, _) = await Rt1HeldAsync();
        rt.Status = "CONFIRMED";
        rt.ConfirmedBy = S0.Wh.EmployeeId;
        rt.ConfirmedAt = Clock.Now;
        await Db.SaveChangesAsync();
        await Deny("tl_c", P, CancelUrl(rt), null, 409);
        (await ReturnRowAsync(rt.MaterialReturnId)).Status.Should().Be("CONFIRMED");
    }

    [Fact]
    public async Task IT_B8_073_Cancel_By_Other_Team()
    {
        var (rt, _) = await Rt1HeldAsync();
        await Deny("tl_s2", P, CancelUrl(rt), null, 403, 404);
        (await ReturnRowAsync(rt.MaterialReturnId)).Status.Should().Be("PENDING");
    }

    [Fact]
    public async Task IT_B8_074_Team_Return_List_Only_Own()
    {
        var (rt1, _) = await Rt1Async();
        var (rt2, _) = await Rt1Async(TS);
        var r = await Read("tl_c", TlR + "?pageSize=100");
        var ids = IdSet(r, "materialReturnId");
        ids.Should().Contain(rt1.MaterialReturnId).And.NotContain(rt2.MaterialReturnId);
        (await Q(db => db.MaterialReturns.AsNoTracking().Where(x => ids.Contains(x.MaterialReturnId)).ToListAsync())).Should().OnlyContain(x => x.ReturningTeamId == TC);
    }

    [Fact]
    public async Task IT_B8_075_Other_Team_Return_Is_Hidden()
    {
        var (rt2, _) = await Rt1Async(TS);
        var r = await Deny("tl_c", G, $"{TlR}/{rt2.MaterialReturnId}", null, 403, 404);
        r.Body.Should().NotContain(rt2.ReturnCode);
    }

    [Fact]
    public async Task IT_B8_076_Confirm_Return_Full()
    {
        var (rt, l) = await Rt1HeldAsync();
        var m1 = await OnHand(K.M1.MaterialId);
        Ok(await Post("wk", ConfirmUrl(rt), Full(l)));
        var after = await ReturnRowAsync(rt.MaterialReturnId);
        (after.Status, after.ConfirmedBy).Should().Be(("CONFIRMED", S0.Wh.EmployeeId));
        after.ConfirmedAt.Should().NotBeNull();
        (await StAsync("MATERIAL_RETURN", rt.MaterialReturnId)).Select(x => x.QtyChange).Should().BeEquivalentTo([20m, 5m]);
        (await OnHand(K.M1.MaterialId)).Should().Be(m1 + 20);
        (await OnHand(K.M9.MaterialId)).Should().Be(5);
    }

    [Fact]
    public async Task IT_B8_077_Confirm_Return_With_Shortfall()
    {
        var (rt, l) = await Rt1HeldAsync();
        var m1 = await OnHand(K.M1.MaterialId);
        Ok(await Post("wk", ConfirmUrl(rt), Full(l, 18, "Hụt 2m")));
        (await ReturnLinesAsync(rt.MaterialReturnId))[0].ConfirmedQty.Should().Be(18);
        (await OnHand(K.M1.MaterialId)).Should().Be(m1 + 18);
    }

    [Fact]
    public async Task IT_B8_078_Confirm_Shortfall_Without_Reason()
    {
        var (rt, l) = await Rt1HeldAsync();
        await Deny("wk", P, ConfirmUrl(rt), Full(l, 18), 400, 409);
        (await ReturnRowAsync(rt.MaterialReturnId)).Status.Should().Be("PENDING");
        (await StAsync("MATERIAL_RETURN", rt.MaterialReturnId)).Should().BeEmpty();
    }

    [Fact]
    public async Task IT_B8_079_Confirm_More_Than_Returned()
    {
        var (rt, l) = await Rt1HeldAsync();
        var m1 = await OnHand(K.M1.MaterialId);
        var before = await Snap();
        var r = await Post("wk", ConfirmUrl(rt), Full(l, 25, "Nhận dư"));
        Expect(r, "200", "400", "409");
        if (r.Code != 200) { await Same(before); return; }
        (await StAsync("MATERIAL_RETURN", rt.MaterialReturnId)).Should().Contain(x => x.QtyChange == 25);
        (await OnHand(K.M1.MaterialId)).Should().Be(m1 + 25);
    }

    [Fact]
    public async Task IT_B8_081_Reject_Return()
    {
        var (rt, _) = await Rt1HeldAsync();
        var m1 = await OnHand(K.M1.MaterialId);
        Ok(await Post("wk", RejectUrl(rt), new { Reason = "Sai mặt hàng" }));
        var after = await ReturnRowAsync(rt.MaterialReturnId);
        (after.Status, after.RejectReason, after.ConfirmedBy).Should().Be(("REJECTED", "Sai mặt hàng", S0.Wh.EmployeeId));
        (await OnHand(K.M1.MaterialId)).Should().Be(m1);
    }

    [Fact]
    public async Task IT_B8_082_Reject_Return_Without_Reason()
    {
        var (rt, _) = await Rt1HeldAsync();
        await Deny("wk", P, RejectUrl(rt), new { }, 400);
        (await ReturnRowAsync(rt.MaterialReturnId)).Status.Should().Be("PENDING");
    }

    [Fact]
    public async Task IT_B8_083_Confirm_Cancelled_Return()
    {
        var (rt, l) = await Rt1HeldAsync();
        rt.Status = "CANCELLED";
        await Db.SaveChangesAsync();
        await Deny("wk", P, ConfirmUrl(rt), Full(l), 409);
        (await StAsync("MATERIAL_RETURN", rt.MaterialReturnId)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("IT_B8_084", "adm")]
    [InlineData("IT_B8_085", "tl_c")]
    public async Task Confirm_Return_Forbidden(string caseId, string who)
    {
        _ = caseId;
        var (rt, l) = await Rt1HeldAsync();
        await Rbac(who, P, ConfirmUrl(rt), Full(l), 403);
    }
}
