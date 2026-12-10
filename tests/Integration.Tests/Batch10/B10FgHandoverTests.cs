using System.Text.Json;
using FluentAssertions;
using Xunit.Abstractions;
using static Integration.Tests.Batch10.B10Url;

namespace Integration.Tests.Batch10;

/// <summary>IT_B10_001–011, 014–015, 017–037, 039–049, 150 — bàn giao thành phẩm.</summary>
public sealed class B10FgHandoverTests(ITestOutputHelper output) : B10TestBase(output)
{
    private object Create(int? orderId = null, int? productId = null, params (int Line, int Qty)[] lines) => new
    {
        OrderId = orderId ?? O1, ProductId = productId ?? K.O1.ProductId, Lines = lines.Select(l => new { OrderLineId = l.Line, HandedQty = l.Qty }),
    };

    private object Single(int qty) => Create(lines: (Ol1.OrderLineId, qty));

    [Fact]
    public async Task IT_B10_001_Create()
    {
        var r = Ok(await Post("qa", QaFg, Create(lines: [(Ol1.OrderLineId, 50), (Ol2.OrderLineId, 20)])));
        var h = (await Handovers(O1)).Should().ContainSingle().Subject;
        h.HandoverCode.Should().StartWith("TP");
        r.Body.Should().Contain("success");
        (h.Status, h.InspectorId, h.ConfirmedBy).Should().Be(("PENDING", K.Qa.EmployeeId, (int?)null));
        h.HandedAt.Should().NotBe(default);
        h.FgHandoverLines.Should().HaveCount(2).And.OnlyContain(l => l.ConfirmedQty == null);
        (await StockTx("FG_HANDOVER", h.FgHandoverId)).Should().BeEmpty();
    }

    [Fact]
    public async Task IT_B10_002_Handover_All_Available()
    {
        Ok(await Post("qa", QaFg, Single(80)));
        (await Handovers(O1)).Single().FgHandoverLines.Single().HandedQty.Should().Be(80);
    }

    [Theory]
    [InlineData("IT_B10_003", 81, "409:FG_HANDOVER_EXCEEDS_QC")]
    [InlineData("IT_B10_004", 0, "409:COMMON_CONSTRAINT_VIOLATION")]
    [InlineData("IT_B10_005", -1, "409")]
    public async Task Create_Bad_Qty(string caseId, int qty, string alt)
    {
        _ = caseId;
        await Reject("qa", P, QaFg, Single(qty), "400", alt);
    }

    [Fact]
    public Task IT_B10_006_Duplicate_Line() =>
        Reject("qa", P, QaFg, Create(lines: [(Ol1.OrderLineId, 10), (Ol1.OrderLineId, 5)]), "400", "409:COMMON_DUPLICATE");

    [Fact]
    public Task IT_B10_007_Line_Of_Other_Order() => Reject("qa", P, QaFg, Create(lines: (Ol9.OrderLineId, 5)), "409:WAREHOUSE_INVALID_REFERENCE");

    [Fact]
    public Task IT_B10_008_Product_Not_In_Order() => Reject("qa", P, QaFg, Create(productId: K.O2.ProductId, lines: (Ol1.OrderLineId, 5)), "409:WAREHOUSE_INVALID_REFERENCE");

    [Fact]
    public Task IT_B10_009_Unknown_Order() =>
        Reject("qa", P, QaFg, Create(orderId: 999999, lines: (Ol1.OrderLineId, 5)), "400", "404", "409:COMMON_CONSTRAINT_VIOLATION");

    [Fact]
    public Task IT_B10_010_Empty_Lines() => Reject("qa", P, QaFg, Create(), "400");

    [Fact]
    public Task IT_B10_011_Rollback_On_Unknown_Line() =>
        Deny("qa", P, QaFg, Create(lines: [(Ol1.OrderLineId, 10), (999999, 5)]), 400, 404, 409);

    [Fact]
    public async Task IT_B10_014_Handover_All()
    {
        var r = Ok(await Post("qa", $"{QaFg}/handover-all"));
        r.Body.Should().Contain("handoverCodes");
        var list = await Handovers(O1);
        list.Should().ContainSingle().Which.Status.Should().Be("PENDING");
        list[0].FgHandoverLines.Select(l => (l.OrderLineId, l.HandedQty)).Should().BeEquivalentTo(new[] { (Ol1.OrderLineId, 80), (Ol2.OrderLineId, 40) });
    }

    [Fact]
    public async Task IT_B10_015_Handover_All_Twice()
    {
        Ok(await Post("qa", $"{QaFg}/handover-all"));
        var before = await Snap();
        var r = await Post("qa", $"{QaFg}/handover-all");
        Expect(r, "409:FG_HANDOVER_EXCEEDS_QC"); // không còn gì để bàn giao
        await Same(before);
    }

    [Fact]
    public Task IT_B10_017_Handover_All_Without_Team() => Reject("qa0", P, $"{QaFg}/handover-all", null, "400", "403");

    [Fact]
    public async Task IT_B10_018_Handoverable()
    {
        var r = await Read("qa", $"{QaFg}/handoverable?orderId={O1}");
        LineValue(r, Ol1, "remainingQty").Should().Be(80);
        LineValue(r, Ol2, "remainingQty").Should().Be(40);
    }

    [Fact]
    public async Task IT_B10_019_Handoverable_Without_Order()
    {
        var before = await Snap();
        var r = await Get("qa", $"{QaFg}/handoverable");
        Expect(r, "404");
        
        await Same(before);
    }

    [Fact]
    public async Task IT_B10_020_Handoverable_Other_Team()
    {
        var before = await Snap();
        var r = await Get("qa", $"{QaFg}/handoverable?orderId={K.O2.O.OrderId}");
        Expect(r, "200", "403");
        if (r.Code == 200) r.Items().Should().BeEmpty("không lộ số liệu của TS2");
        await Same(before);
    }

    [Fact]
    public async Task IT_B10_021_Team_Handoverable()
    {
        var r = await Read("qa", $"{QaFg}/team-handoverable");
        r.Body.Should().Contain($"\"orderLineId\":{Ol1.OrderLineId},").And.NotContain($"\"orderLineId\":{Ol9.OrderLineId},");
    }

    [Fact]
    public async Task IT_B10_022_Team_Handoverable_Without_Team()
    {
        var r = await Get("qa0", $"{QaFg}/team-handoverable");
        Expect(r, "403:PRODUCTION_FORBIDDEN"); // QA/QC chưa thuộc tổ may
        r.Data.ValueKind.Should().BeOneOf([JsonValueKind.Null, JsonValueKind.Undefined], r.ToString());
    }

    [Fact]
    public async Task IT_B10_023_List_Own_Only()
    {
        var h1 = await H1Async();
        var h9 = await H9Async();
        var r = await Read("qa", QaFg);
        Ids(r, "fgHandoverId").Should().Contain(h1.FgHandoverId).And.NotContain(h9.FgHandoverId);
    }

    [Fact]
    public async Task IT_B10_024_Detail_Of_Other_Inspector()
    {
        var h9 = await H9Async();
        var r = await Deny("qa", G, $"{QaFg}/{h9.FgHandoverId}", null, 403, 404);
        r.Body.Should().NotContain(h9.HandoverCode);
    }

    [Fact]
    public async Task IT_B10_025_List_Filters()
    {
        var pending = await H1Async(ol1: 10, ol2: 5);
        var cancelled = await H1Async("CANCELLED", 10, 5);
        var r = await Read("qa", $"{QaFg}?status=PENDING&orderId={O1}");
        Ids(r, "fgHandoverId").Should().Contain(pending.FgHandoverId).And.NotContain(cancelled.FgHandoverId);
    }

    [Fact]
    public async Task IT_B10_026_Cancel()
    {
        var h = await H1Async();
        Ok(await Post("qa", $"{QaFg}/{h.FgHandoverId}/cancel"));
        (await Handover(h.FgHandoverId)).Status.Should().Be("CANCELLED");
        LineValue(Ok(await Get("qa", $"{QaFg}/handoverable?orderId={O1}")), Ol1, "remainingQty").Should().Be(80);
    }

    [Fact]
    public async Task IT_B10_027_Cancel_Of_Other_Inspector()
    {
        var h9 = await H9Async();
        await Deny("qa", P, $"{QaFg}/{h9.FgHandoverId}/cancel", null, 403, 404);
        (await Handover(h9.FgHandoverId)).Status.Should().Be("PENDING");
    }

    [Fact]
    public async Task IT_B10_028_Cancel_Confirmed()
    {
        var h = await H1Async("CONFIRMED");
        await Reject("qa", P, $"{QaFg}/{h.FgHandoverId}/cancel", null, "409");
    }

    private async Task<(int Id, int Fl1, int Fl2)> PendingAsync()
    {
        var h = await Handover((await H1Async()).FgHandoverId);
        return (h.FgHandoverId, h.FgHandoverLines.Single(l => l.OrderLineId == Ol1.OrderLineId).FgHandoverLineId,
            h.FgHandoverLines.Single(l => l.OrderLineId == Ol2.OrderLineId).FgHandoverLineId);
    }

    private static object Confirm(int fl1, int q1, string? reason, int fl2, int q2 = 20) => new
    {
        Lines = new object[]
        {
            new { FgHandoverLineId = fl1, ConfirmedQty = q1, DiscrepancyReason = reason },
            new { FgHandoverLineId = fl2, ConfirmedQty = q2, DiscrepancyReason = (string?)null },
        },
    };

    [Fact]
    public async Task IT_B10_029_Confirm()
    {
        var (id, f1, f2) = await PendingAsync();
        Ok(await Post("wk", $"{WhFg}/{id}/confirm", Confirm(f1, 50, null, f2)));
        var h = await Handover(id);
        (h.Status, h.ConfirmedBy).Should().Be(("CONFIRMED", (int?)Wh));
        h.ConfirmedAt.Should().NotBeNull();
        h.FgHandoverLines.Should().OnlyContain(l => l.ConfirmedQty == l.HandedQty);
        (await OnHand(Ol1)).Should().Be(50);
        (await OnHand(Ol2)).Should().Be(20);
        var tx = await StockTx("FG_HANDOVER", id);
        tx.Select(x => x.QtyChange).Should().BeEquivalentTo(new[] { 50m, 20m });
        tx.Should().OnlyContain(x => x.BalanceAfter == x.QtyChange);
    }

    [Fact]
    public async Task IT_B10_030_Confirm_With_Discrepancy()
    {
        var (id, f1, f2) = await PendingAsync();
        Ok(await Post("wk", $"{WhFg}/{id}/confirm", Confirm(f1, 48, "2 áo lỗi", f2)));
        (await Handover(id)).FgHandoverLines.Single(l => l.FgHandoverLineId == f1).ConfirmedQty.Should().Be(48);
        (await OnHand(Ol1)).Should().Be(48);
    }

    [Fact]
    public async Task IT_B10_031_Discrepancy_Without_Reason()
    {
        var (id, f1, f2) = await PendingAsync();
        await Reject("wk", P, $"{WhFg}/{id}/confirm", Confirm(f1, 48, null, f2), "409:WAREHOUSE_INVALID_REFERENCE");
    }

    [Fact]
    public async Task IT_B10_032_Confirm_Above_Handed()
    {
        var (id, f1, f2) = await PendingAsync();
        var r = await Post("wk", $"{WhFg}/{id}/confirm", Confirm(f1, 51, "Dư", f2));
        Expect(r, "200", "400", "409");
        if (r.Code != 200) return;
        (await StockTx("FG_HANDOVER", id)).Should().Contain(x => x.QtyChange == 51m);
        (await OnHand(Ol1)).Should().Be(51);
    }

    [Theory]
    [InlineData("IT_B10_033", -1, 0)]
    [InlineData("IT_B10_035", 48, 501)]
    public async Task Confirm_Invalid(string caseId, int qty, int reasonLength)
    {
        var (id, f1, f2) = await PendingAsync();
        var body = Confirm(f1, qty, reasonLength > 0 ? Str(reasonLength) : "Lệch", f2);
        await Reject("wk", P, $"{WhFg}/{id}/confirm", body, caseId == "IT_B10_033" ? ["400", "409"] : ["400"]);
    }

    [Fact]
    public async Task IT_B10_034_Confirm_Zero_Line()
    {
        var (id, f1, f2) = await PendingAsync();
        Ok(await Post("wk", $"{WhFg}/{id}/confirm", Confirm(f1, 0, "Không nhận", f2)));
        (await StockTx("FG_HANDOVER", id)).Select(x => x.QtyChange).Should().BeEquivalentTo(new[] { 20m });
    }

    [Fact]
    public async Task IT_B10_036_Line_Of_Other_Handover()
    {
        var h1 = await H1Async(ol1: 30, ol2: 10);
        var other = await Handover((await H1Async(ol1: 10, ol2: 5)).FgHandoverId);
        var fl9 = other.FgHandoverLines.First().FgHandoverLineId;
        await Reject("wk", P, $"{WhFg}/{h1.FgHandoverId}/confirm",
            new { Lines = new[] { new { FgHandoverLineId = fl9, ConfirmedQty = 10, DiscrepancyReason = "x" } } }, "409:WAREHOUSE_INVALID_REFERENCE");
    }

    [Theory]
    [InlineData("IT_B10_037", "CONFIRMED")]
    [InlineData("IT_B10_039", "CANCELLED")]
    public async Task Confirm_Wrong_Status(string caseId, string status)
    {
        _ = caseId;
        var h = await Handover((await H1Async(status)).FgHandoverId);
        var body = new { Lines = h.FgHandoverLines.Select(l => new { l.FgHandoverLineId, ConfirmedQty = l.HandedQty, DiscrepancyReason = (string?)null }) };
        await Reject("wk", P, $"{WhFg}/{h.FgHandoverId}/confirm", body, "409");
    }

    [Fact]
    public async Task IT_B10_040_Reject()
    {
        var h = await H1Async();
        Ok(await Post("wk", $"{WhFg}/{h.FgHandoverId}/reject", new { Reason = "Sai số lượng" }));
        var row = await Handover(h.FgHandoverId);
        (row.Status, row.RejectReason).Should().Be(("REJECTED", "Sai số lượng"));
        (await OnHand(Ol1)).Should().Be(0);
        (await StockTx("FG_HANDOVER", h.FgHandoverId)).Should().BeEmpty();
    }

    [Fact]
    public async Task IT_B10_041_Reject_Without_Reason()
    {
        var h = await H1Async();
        await Reject("wk", P, $"{WhFg}/{h.FgHandoverId}/reject", new { Reason = "" }, "400", "409:COMMON_CONSTRAINT_VIOLATION");
    }

    [Fact]
    public async Task IT_B10_042_Reject_Reason_500()
    {
        var h = await H1Async();
        Ok(await Post("wk", $"{WhFg}/{h.FgHandoverId}/reject", new { Reason = Str(500) }));
        (await Handover(h.FgHandoverId)).RejectReason.Should().HaveLength(500);
    }

    [Fact]
    public async Task IT_B10_043_Reject_Reason_501()
    {
        var h = await H1Async();
        await Reject("wk", P, $"{WhFg}/{h.FgHandoverId}/reject", new { Reason = Str(501) }, "400");
    }

    [Fact]
    public async Task IT_B10_044_Reject_Confirmed()
    {
        var h = await H1Async("CONFIRMED");
        await Reject("wk", P, $"{WhFg}/{h.FgHandoverId}/reject", new { Reason = "x" }, "409");
    }

    [Fact]
    public async Task IT_B10_045_Warehouse_List()
    {
        var mine = await H1Async(ol1: 10, ol2: 5);
        var other = await Seeder.Handover10Async(K.O1, K.Qa2.EmployeeId, "PENDING", Wh, default, (Ol1, 5));
        var done = await H1Async("CANCELLED", 5, 5);
        var r = await Read("wk", $"{WhFg}?status=PENDING&orderId={O1}");
        Ids(r, "fgHandoverId").Should().Contain([mine.FgHandoverId, other.FgHandoverId]).And.NotContain(done.FgHandoverId);
    }

    [Theory]
    [InlineData("IT_B10_046", "adm", "POST", WhFg + "/{0}/confirm", 403)]
    [InlineData("IT_B10_047", "qa", "POST", WhFg + "/{0}/confirm", 403)]
    [InlineData("IT_B10_048", "adm", "POST", QaFg, 403)]
    [InlineData("IT_B10_049", "mgr", "GET", QaFg, 403)]
    [InlineData("IT_B10_150", "anonymous", "GET", QaFg, 401)]
    public async Task Fg_Rbac(string caseId, string who, string method, string url, int code)
    {
        _ = caseId;
        var h = await H1Async();
        object? body = method == "POST" ? Single(5) : null;
        await Rbac(who, new HttpMethod(method), string.Format(url, h.FgHandoverId), body, code);
    }
}
