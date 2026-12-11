using FluentAssertions;
using Integration.Tests.Batch1;
using NX_MTD.Domain.Constants;
using Xunit.Abstractions;

namespace Integration.Tests.Batch6;

/// <summary>IT_B6_126–134 — Delta: <c>noReplenishReason</c> trong danh sách thiếu giao. SD1 = R.Sd1, SD2 = R.Sd9 (đều chưa xử lý).</summary>
public sealed class B6DeltaTests(ITestOutputHelper output) : B6TestBase(output)
{
    private const string Reason = "NCC hết hàng, không giao bù";

    private async Task<System.Text.Json.JsonElement> ItemAsync(string who, string url, int requestId)
    {
        var r = await Call(who, Get, url + "?PageSize=100");
        r.Code.Should().Be(200, r.ToString());
        return r.Items().Single(i => B1Json.Int(i, "requestId") == requestId);
    }

    private static string? ReasonOf(System.Text.Json.JsonElement item)
    {
        B1Json.Prop(item, "noReplenishReason").Should().NotBeNull("danh sách phải có trường noReplenishReason");
        return B1Json.Str(item, "noReplenishReason");
    }

    private Task<Api> NoReplenish(string? note) => Resolve(R.Sd1.RequestId, ResolveBody("NO_REPLENISH", null, note, count: null));

    private async Task ResolveNoReplenishAndAssertAsync(string note)
    {
        var res = await NoReplenish(note);
        res.Code.Should().Be(200, res.ToString());

        var item = await ItemAsync("manager", SDM, R.Sd1.RequestId);

        ReasonOf(item).Should().Be(note);
        var db = await ReqAsync(R.Sd1.RequestId);
        db!.ShortageResolution.Should().Be("NO_REPLENISH");
        new[] { db.ResultNote, db.DecisionNote }.Should().Contain(note);
    }

    [Fact]
    public async Task IT_B6_126_Manager_List_Shows_NoReplenish_Reason()
    {
        await ResolveNoReplenishAndAssertAsync(Reason);
        B1Json.Str(await ItemAsync("manager", SDM, R.Sd1.RequestId), "resolution").Should().Be("NO_REPLENISH");
    }

    [Fact]
    public async Task IT_B6_127_WarehouseKeeper_List_Shows_Same_Reason()
    {
        (await NoReplenish(Reason)).Code.Should().Be(200);
        var before = await Snap6();

        var item = await ItemAsync("warehouse", SDW, R.Sd1.RequestId);

        ReasonOf(item).Should().Be(Reason);
        await Unchanged6(before);
    }

    [Fact]
    public async Task IT_B6_128_Replenish_Has_No_NoReplenish_Reason()
    {
        var res = await Resolve(R.Sd9.RequestId, ResolveBody("REPLENISH", [Rep(R.Rl9.RequestLineId, R.Rl9.Quantity)], "Giao bù đợt 2", count: 1));
        res.Code.Should().Be(200, res.ToString());

        var item = await ItemAsync("manager", SDM, R.Sd9.RequestId);

        ReasonOf(item).Should().BeNull();
        (await ReqAsync(R.Sd9.RequestId))!.ShortageResolution.Should().Be("REPLENISH");
    }

    [Fact]
    public async Task IT_B6_129_Unresolved_Request_Has_Null_Resolution_And_Reason()
    {
        var before = await Snap6();

        var item = await ItemAsync("manager", SDM, R.Sd1.RequestId);

        ReasonOf(item).Should().BeNull();
        B1Json.Str(item, "resolution").Should().BeNull();
        await Unchanged6(before);
    }

    [Fact]
    public async Task IT_B6_130_NoReplenish_Without_Note_Returns_Null_Reason()
    {
        var res = await NoReplenish(null);
        // Chốt Spec: chốt không bù bắt buộc có lý do.
        res.Code.Should().Be(400, res.ToString());
        (await ReqAsync(R.Sd1.RequestId))!.ShortageResolution.Should().BeNull();
    }

    [Fact]
    public Task IT_B6_131_Reason_Keeps_Vietnamese_And_Special_Characters() =>
        ResolveNoReplenishAndAssertAsync("Hàng lỗi 30% – NCC \"Phú Thịnh\" & đối tác <A>");

    [Fact]
    public Task IT_B6_132_Reason_Of_1000_Characters_Is_Kept() => ResolveNoReplenishAndAssertAsync(Vn(499) + "x");   // Chốt Spec: lý do tối đa 500 ký tự

    [Fact]
    public async Task IT_B6_133_Reason_Of_1001_Characters_Is_Rejected()
    {
        var before = await Snap6();

        var res = await NoReplenish(Vn(1000) + "x");

        Graceful(res, 400);
        await Unchanged6(before);
    }

    [Fact]
    public async Task IT_B6_134_Detail_ResultNote_Matches_List_Reason()
    {
        (await NoReplenish(Reason)).Code.Should().Be(200);
        var before = await Snap6();

        var detail = await Call("manager", Get, $"{SDM}/{R.Sd1.RequestId}");

        detail.Code.Should().Be(200, detail.ToString());
        B1Json.Str(detail.Data, "resultNote").Should().Be(ReasonOf(await ItemAsync("manager", SDM, R.Sd1.RequestId)));
        await Unchanged6(before);
    }
}
