using Microsoft.EntityFrameworkCore;
using FluentAssertions;
using Integration.Tests.Batch1;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;

namespace Integration.Tests.Batch3;

/// <summary>IT_B3_132–160, 164–167 — vòng đời đơn giá, UQ_PieceRate, trigger trg_PieceRate_Approved. 139, 161–163 nằm ở B3ConcurrencyTests.</summary>
public sealed class B3PieceRatesTests(ITestOutputHelper output) : B3TestBase(output)
{
    private static readonly HttpMethod Get = HttpMethod.Get, Post = HttpMethod.Post, Put = HttpMethod.Put;
    private const string Max = "9999999999999999.99";

    private static decimal Dec(string s) => decimal.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    private static DateOnly Today => DateOnly.FromDateTime(VnNow());

    private async Task AssertRateUnchanged(PieceRate expected)
    {
        var now = await RateAsync(expected.PieceRateId);
        (now.Rate, now.Status, now.EffectiveDate, now.SubmittedAt, now.ApprovedAt, now.DecisionNote)
            .Should().Be((expected.Rate, expected.Status, expected.EffectiveDate, expected.SubmittedAt, expected.ApprovedAt, expected.DecisionNote));
    }

    // ---------------------------------------------------------------- 132–139 tạo

    // ---------------------------------------------------------------- 140–149 sửa, gửi duyệt

    // ---------------------------------------------------------------- 150–160 duyệt / từ chối

    // ---------------------------------------------------------------- 164–167 truy vấn

    [Fact]
    public async Task IT_B3_164_Admin_Never_Sees_Drafts_Even_When_Filtering_For_Them()
    {
        var before = await Snap();
        var all = await Adm(Get, A + "piece-rates");
        var draft = await Adm(Get, A + "piece-rates?Status=Draft");

        all.Code.Should().Be(200, all.ToString());
        all.Items().Select(i => B1Json.Int(i, "pieceRateId")).Should().NotContain(P.PrD1.PieceRateId);
        all.Items().Select(i => B1Json.Str(i, "status")!.ToUpperInvariant().Replace("_", "")).Should().NotContain("DRAFT");
        draft.ShouldNotBeServerError();
        if (draft.Code == 200) draft.Items().Select(i => B1Json.Int(i, "pieceRateId")).Should().NotContain(P.PrD1.PieceRateId);
        await AssertSame(before);
    }

    [Fact]
    public async Task IT_B3_165_Accountant_Filters_By_Status()
    {
        // Dữ liệu DEMO còn trong DB (đơn giá chờ duyệt có sẵn) làm lệch danh sách lọc: chuyển tạm sang bị từ chối trong transaction của ca này (rollback cuối ca).
        await Db.PieceRates.Where(x => x.Status == "PENDING_APPROVAL" && x.PieceRateId != P.PrP1.PieceRateId && x.PieceRateId != P.PrP9.PieceRateId)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.Status, "REJECTED").SetProperty(x => x.DecisionNote, "DEMO"));
        var before = await Snap();
        var all = await Acc(Get, AC + "piece-rates");
        var pending = await Acc(Get, AC + "piece-rates?Status=PendingApproval");
        var upper = await Acc(Get, AC + "piece-rates?Status=PENDING_APPROVAL");
        var junk = await Acc(Get, AC + "piece-rates?Status=Xyz");

        all.Code.Should().Be(200, all.ToString());
        pending.Code.Should().Be(200, pending.ToString());
        pending.Items().Select(i => B1Json.Int(i, "pieceRateId")!.Value).Should().BeEquivalentTo([P.PrP1.PieceRateId, P.PrP9.PieceRateId]);
        upper.ShouldNotBeServerError();
        junk.ShouldNotBeServerError();
        junk.Code.Should().BeOneOf(200, 400);
        if (junk.Code == 200) junk.Items().Should().BeEmpty();
        Note($"Accountant thấy bản nháp: {all.Items().Any(i => B1Json.Int(i, "pieceRateId") == P.PrD1.PieceRateId)}; PENDING_APPROVAL → {upper.Code}");
        await AssertSame(before);
    }

    [Fact]
    public async Task IT_B3_166_Cross_Product_Filter_Returns_Empty()
    {
        var before = await Snap();
        var r = await Acc(Get, AC + $"piece-rates?ProductId={B.Pr1.ProductId}&OperationId={P.Op9.OperationId}");

        r.Code.Should().Be(200, r.ToString());
        r.Items().Should().BeEmpty();
        r.Body.Should().NotContain("2100");
        await AssertSame(before);
    }

    [Fact]
    public async Task IT_B3_167_Operation_List_Carries_Rate_Info()
    {
        // Delta: route duyệt đã bỏ, seed trạng thái APPROVED thẳng vào DB.
        var approved = await RateAsync(P.PrA1.PieceRateId);
        await Db.PieceRates.Where(x => x.PieceRateId == P.PrP1.PieceRateId)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.Status, "APPROVED").SetProperty(x => x.ApprovedAt, approved.ApprovedAt));

        var r = await Acc(Get, AC + $"operations?productId={B.Pr1.ProductId}");

        r.Code.Should().Be(200, r.ToString());
        var op2 = r.Items().Single(i => B1Json.Str(i, "operationCode") == "CD02");
        new[] { "currentRate", "nextRate", "upcomingRate" }.Any(k => B1Json.Prop(op2, k) is { ValueKind: not System.Text.Json.JsonValueKind.Null }).Should().BeTrue();
        // Đặc tả mới: khi đã có giá duyệt mới hơn thì không hiện lý do từ chối cũ trên danh sách công đoạn.
        op2.GetRawText().Should().NotContain("Sai giá");
        (await RateAsync(P.PrR1.PieceRateId)).DecisionNote.Should().Be("Sai giá");
    }
}
