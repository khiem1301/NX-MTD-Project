using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;
using static Integration.Tests.Batch8.B8Url;

namespace Integration.Tests.Batch8;

/// <summary>IT_B8_026–054, 056, 057 — nhận / từ chối / tra cứu phiếu cấp.</summary>
public sealed class B8IssueReceiveTests(ITestOutputHelper output) : B8TestBase(output)
{
    private static readonly HttpMethod P = HttpMethod.Post, G = HttpMethod.Get;
    private string Confirm(MaterialIssue i) => $"{TlI}/{i.MaterialIssueId}/confirm";
    private string RejectUrl(MaterialIssue i) => $"{TlI}/{i.MaterialIssueId}/reject";

    private static object Full(List<MaterialIssueLine> l, decimal q1 = 100, string? reason = null, decimal q2 = 200) =>
        Lines(CL(l[0].MaterialIssueLineId, q1, reason), CL(l[1].MaterialIssueLineId, q2));

    [Fact]
    public async Task IT_B8_026_Confirm_Full()
    {
        var (i, l) = await I1Async();
        var ver = (await IssueAsync(i.MaterialIssueId)).RowVer;
        Ok(await Post("tl_c", Confirm(i), Full(l)));
        var after = await IssueAsync(i.MaterialIssueId);
        (after.Status, after.ReceivedBy).Should().Be(("RECEIVED", S0.Tl2.EmployeeId));
        after.ReceivedAt.Should().NotBeNull();
        after.RowVer.Should().NotEqual(ver);
        (await IssueLinesAsync(i.MaterialIssueId)).Should().OnlyContain(x => x.ConfirmedQty == x.IssuedQty);
        var st = await StAsync("MATERIAL_ISSUE", i.MaterialIssueId);
        st.Select(x => x.QtyChange).Should().BeEquivalentTo([-100m, -200m]);
        st.Should().OnlyContain(x => x.BalanceAfter == x.StockBalance.OnHandQty);
        (await OnHand(K.M1.MaterialId)).Should().Be(400);
        (await OnHand(K.M2.MaterialId)).Should().Be(800);
    }

    [Fact]
    public async Task IT_B8_027_Confirm_With_Discrepancy()
    {
        var (i, l) = await I1Async();
        Ok(await Post("tl_c", Confirm(i), Full(l, 90, "Thiếu 10m")));
        var line = (await IssueLinesAsync(i.MaterialIssueId))[0];
        line.ConfirmedQty.Should().Be(90);
        line.DiscrepancyReason.Should().Be("Thiếu 10m");
        (await OnHand(K.M1.MaterialId)).Should().Be(410);
    }

    [Theory]
    [InlineData("IT_B8_028", "90", 0)]
    [InlineData("IT_B8_029", "100.001", 6)]
    [InlineData("IT_B8_031", "-1", 6)]
    [InlineData("IT_B8_033", "90", 501)]
    public async Task Invalid_Confirm_Leaves_Db_Untouched(string caseId, string qty, int reasonLength)
    {
        var (i, l) = await I1Async();
        var body = Full(l, decimal.Parse(qty, System.Globalization.CultureInfo.InvariantCulture), reasonLength == 0 ? null : Str(reasonLength));
        if (caseId == "IT_B8_028") await Reject("tl_c", P, Confirm(i), body, "409:WAREHOUSE_INVALID_REFERENCE");
        else if (caseId == "IT_B8_033") await Deny("tl_c", P, Confirm(i), body, 400);
        else await Deny("tl_c", P, Confirm(i), body, 400, 409);
        (await IssueAsync(i.MaterialIssueId)).Status.Should().Be("PENDING_RECEIPT");
    }

    [Fact]
    public async Task IT_B8_030_Confirm_Zero_For_One_Line()
    {
        var (i, l) = await I1Async();
        Ok(await Post("tl_c", Confirm(i), Full(l, 0, "Không nhận")));
        (await IssueLinesAsync(i.MaterialIssueId))[0].ConfirmedQty.Should().Be(0);
        (await StAsync("MATERIAL_ISSUE", i.MaterialIssueId)).Should().OnlyContain(x => x.StockBalance.MaterialId == K.M2.MaterialId);
        (await OnHand(K.M1.MaterialId)).Should().Be(500);
    }

    [Fact]
    public async Task IT_B8_032_Discrepancy_Reason_500_Chars()
    {
        var (i, l) = await I1Async();
        Ok(await Post("tl_c", Confirm(i), Full(l, 90, Str(500))));
        (await IssueLinesAsync(i.MaterialIssueId))[0].DiscrepancyReason.Should().HaveLength(500);
    }

    [Fact]
    public async Task IT_B8_034_Confirm_With_Line_Of_Other_Issue()
    {
        var (i, _) = await I1Async();
        var (_, l2) = await I1Async();
        await Deny("tl_c", P, Confirm(i), Lines(CL(l2[0].MaterialIssueLineId, 100)), 409);
    }

    [Fact]
    public async Task IT_B8_035_Confirm_Missing_Line()
    {
        var (i, l) = await I1Async();
        await Deny("tl_c", P, Confirm(i), Lines(CL(l[0].MaterialIssueLineId, 100)), 409);
    }

    [Fact]
    public async Task IT_B8_036_Confirm_Twice()
    {
        var (i, l) = await I1Async();
        Ok(await Post("tl_c", Confirm(i), Full(l)));
        await Deny("tl_c", P, Confirm(i), Full(l), 409);
        (await StAsync("MATERIAL_ISSUE", i.MaterialIssueId)).Should().HaveCount(2);
        (await OnHand(K.M1.MaterialId)).Should().Be(400);
    }

    [Fact]
    public async Task IT_B8_038_Confirm_By_Other_Team()
    {
        var (i, l) = await I1Async();
        var r = await Deny("tl_s2", P, Confirm(i), Full(l), 403, 404);
        r.Body.Should().NotContain(i.IssueCode);
    }

    [Fact]
    public async Task IT_B8_039_Confirm_When_Stock_Dropped_Below_Issued()
    {
        var (i, l) = await I1Async();
        await ReceivedAsync(TC, K.M1.MaterialId, 450);
        await Reject("tl_c", P, Confirm(i), Full(l), "409:WAREHOUSE_INSUFFICIENT_STOCK");
        (await IssueAsync(i.MaterialIssueId)).Status.Should().Be("PENDING_RECEIPT");
        (await StAsync("MATERIAL_ISSUE", i.MaterialIssueId)).Should().BeEmpty();
        (await OnHand(K.M1.MaterialId)).Should().Be(50);
    }

    [Fact]
    public async Task IT_B8_040_Reject_Issue()
    {
        var rq = new Request
        {
            RequestCode = "YC-B8-" + Guid.NewGuid().ToString("N")[..8], RequestTypeCode = "MATERIAL_REQUISITION", Status = "COMPLETED", OrderId = K.O1.OrderId,
            CreatedByTeamId = TC, CreatedBy = S0.Tl2.EmployeeId, CreatedAt = Clock.Now, CompletedAt = Clock.Now,
        };
        Db.Requests.Add(rq);
        await Db.SaveChangesAsync();
        var (i, _) = await I1Async();
        i.RequestId = rq.RequestId;
        await Db.SaveChangesAsync();

        Ok(await Post("tl_c", RejectUrl(i), new { Reason = "Sai màu" }));

        var after = await IssueAsync(i.MaterialIssueId);
        (after.Status, after.RejectReason).Should().Be(("REJECTED", "Sai màu"));
        // Đặc tả mới: từ chối phiếu xuất không mở lại yêu cầu, yêu cầu vẫn COMPLETED.
        (await Q(db => db.Requests.AsNoTracking().SingleAsync(x => x.RequestId == rq.RequestId))).Status.Should().Be("COMPLETED");
        (await OnHand(K.M1.MaterialId)).Should().Be(500);
    }

    [Theory]
    [InlineData("IT_B8_041", 0)]
    [InlineData("IT_B8_043", 501)]
    public async Task Invalid_Reject_Reason(string caseId, int length)
    {
        _ = caseId;
        var (i, _) = await I1Async();
        await Deny("tl_c", P, RejectUrl(i), new { Reason = Str(length) }, 400);
        (await IssueAsync(i.MaterialIssueId)).Status.Should().Be("PENDING_RECEIPT");
    }

    [Fact]
    public async Task IT_B8_042_Reject_Reason_500_Chars()
    {
        var (i, _) = await I1Async();
        Ok(await Post("tl_c", RejectUrl(i), new { Reason = Str(500) }));
        (await IssueAsync(i.MaterialIssueId)).RejectReason.Should().HaveLength(500);
    }

    [Fact]
    public async Task IT_B8_044_Reject_Received_Issue()
    {
        var i = await ReceivedAsync(TC, K.M1.MaterialId, 100);
        await Deny("tl_c", P, RejectUrl(i), new { Reason = "x" }, 409);
    }

    [Fact]
    public async Task IT_B8_045_Reject_By_Other_Team()
    {
        var (i, _) = await I1Async();
        await Deny("tl_s2", P, RejectUrl(i), new { Reason = "x" }, 403, 404);
    }

    [Fact]
    public async Task IT_B8_046_Team_List_Only_Own_Team()
    {
        var (i1, _) = await I1Async();
        var (i3, _) = await I1Async(TS);
        var r = await Read("tl_c", TlI + "?pageSize=100");
        var ids = IdSet(r, "materialIssueId");
        ids.Should().Contain(i1.MaterialIssueId).And.NotContain(i3.MaterialIssueId);
        (await Q(db => db.MaterialIssues.AsNoTracking().Where(x => ids.Contains(x.MaterialIssueId)).ToListAsync())).Should().OnlyContain(x => x.ReceivingTeamId == TC);
    }

    [Theory]
    [InlineData("IT_B8_047", "")]
    [InlineData("IT_B8_054", "/excel")]
    public async Task Other_Team_Issue_Is_Hidden(string caseId, string suffix)
    {
        _ = caseId;
        var (i3, _) = await I1Async(TS);
        var r = await Deny("tl_c", G, $"{TlI}/{i3.MaterialIssueId}{suffix}", null, 403, 404);
        r.Body.Should().NotContain(i3.IssueCode);
    }

    [Fact]
    public async Task IT_B8_048_List_Filters()
    {
        var (i1, _) = await I1Async();
        var received = await ReceivedAsync(TC, K.M1.MaterialId, 10);
        var r = await Read("wk", $"{WkI}?status=PENDING_RECEIPT&warehouseType=MATERIAL&orderId={K.O1.OrderId}");
        var ids = IdSet(r, "materialIssueId");
        ids.Should().Contain(i1.MaterialIssueId).And.NotContain(received.MaterialIssueId);
        (await Q(db => db.MaterialIssues.AsNoTracking().Where(x => ids.Contains(x.MaterialIssueId)).ToListAsync()))
            .Should().OnlyContain(x => x.Status == "PENDING_RECEIPT" && x.WarehouseType == "MATERIAL" && x.OrderId == K.O1.OrderId);
    }

    [Theory]
    [InlineData("IT_B8_049", "?pageSize=101")]
    [InlineData("IT_B8_050", "?pageSize=0&page=0")]
    public async Task Paging_Boundary(string caseId, string query)
    {
        _ = caseId;
        await I1Async();
        var before = await Snap();
        var r = await Get("wk", WkI + query);
        Expect(r, "200", "400");
        if (r.Code == 200) r.Items().Count.Should().BeInRange(1, caseId == "IT_B8_049" ? 100 : 20);
        await Same(before);
    }

    [Theory]
    [InlineData("IT_B8_051", "")]
    [InlineData("IT_B8_053", "/excel")]
    public async Task Unknown_Issue_Returns_404(string caseId, string suffix)
    {
        _ = caseId;
        var r = await Deny("wk", G, $"{WkI}/{await MissingIssueIdAsync()}{suffix}", null, 404);
        r.IsJson.Should().BeTrue();
        NX(r).Should().BeFalse();
    }

    private static bool? NX(Integration.Tests.Batch1.Api r) => Integration.Tests.Batch1.B1Json.Bool(r.Root, "success");

    [Fact]
    public async Task IT_B8_052_Export_Issue_Excel()
    {
        var (i, _) = await I1Async();
        var before = await Snap();
        var (res, _) = await SendAsAsync("wk", G, $"{WkI}/{i.MaterialIssueId}/excel");
        ((int)res.StatusCode).Should().Be(200);
        res.Content.Headers.ContentType!.MediaType.Should().Be("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        (await res.Content.ReadAsByteArrayAsync()).Should().NotBeEmpty();
        await Same(before);
    }

    [Theory]
    [InlineData("IT_B8_056", "mgr")]
    [InlineData("IT_B8_057", "wk")]
    public async Task Confirm_Forbidden_For_Role(string caseId, string who)
    {
        _ = caseId;
        var (i, l) = await I1Async();
        await Rbac(who, P, Confirm(i), Full(l), 403);
    }
}
