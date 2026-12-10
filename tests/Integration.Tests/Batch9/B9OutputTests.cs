using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;
using static Integration.Tests.Batch9.B9Url;

namespace Integration.Tests.Batch9;

/// <summary>IT_B9_085–103, 105–111 — sản lượng.</summary>
public sealed class B9OutputTests(ITestOutputHelper output) : B9TestBase(output)
{
    private static readonly HttpMethod P = HttpMethod.Post, G = HttpMethod.Get;

    private object Row(int qty, int? workerId = null, Operation? op = null, byte[]? ver = null) =>
        new { OperationId = (op ?? K.Op1).OperationId, WorkerId = workerId ?? W1, Quantity = qty, RowVer = ver is null ? null : B64(ver) };

    private Dictionary<string, object?> Body(object[]? rows = null, string shift = "MORNING", bool excess = false, string? reason = null) => new()
    {
        ["workDate"] = T, ["shiftCode"] = shift, ["orderLineId"] = K.Ol1.OrderLineId, ["rows"] = rows ?? [Row(20)], ["transferExcess"] = excess, ["reason"] = reason,
    };

    private async Task<OutputRecord> R1Async(DateTime? deadline = null)
    {
        await AllocAsync();
        return await OutputAsync(20, deadline: deadline);
    }

    [Fact]
    public async Task IT_B9_085_Save_Output()
    {
        await AssignAsync();
        await AllocAsync();
        Ok(await Post("tl_s", OutUrl, Body()));
        var o = (await Outputs()).Should().ContainSingle().Subject;
        (o.SewingTeamId, o.Quantity, o.PieceRateId, o.Status, o.IsOutsideAssignment, o.NoAttendanceWarning).Should().Be((TS, 20, K.Pr1.PieceRateId, "SAVED", false, false));
        o.EditDeadline.Date.Should().BeOneOf(T.AddDays(1).ToDateTime(TimeOnly.MinValue), T.AddDays(2).ToDateTime(TimeOnly.MinValue));
    }

    [Fact]
    public async Task IT_B9_086_Output_Equal_To_Cap()
    {
        await AllocAsync();
        Ok(await Post("tl_s", OutUrl, Body([Row(30)])));
        (await Outputs()).Single().Quantity.Should().Be(30);
    }

    [Fact]
    public async Task IT_B9_087_Output_Above_Cap()
    {
        await AllocAsync();
        await Reject("tl_s", P, OutUrl, Body([Row(31)]), "409:OUTPUT_EXCEEDS_CAP");
    }

    [Fact]
    public async Task IT_B9_088_Transfer_Excess()
    {
        await AllocAsync();
        await AllocAsync(10, workerId: W2);
        Ok(await Post("tl_s", OutUrl, Body([Row(31)], excess: true)));
        (await Outputs()).Single(x => x.WorkerId == W1).Quantity.Should().Be(31);
        var rows = await Allocs();
        rows.Count.Should().BeGreaterThan(2, "có phiếu chuyển phần dư");
        rows.Where(x => x.Status != "REJECTED").Sum(x => x.MovementType == "HANDOVER" ? x.Quantity : -x.Quantity).Should().BeLessThanOrEqualTo(100);
    }

    [Fact]
    public async Task IT_B9_089_Update_With_RowVer()
    {
        var r1 = await R1Async();
        var v1 = (await Outputs()).Single().RowVer;
        Ok(await Post("tl_s", OutUrl, Body([Row(25, ver: v1)])));
        var o = (await Outputs()).Should().ContainSingle().Subject;
        (o.OutputRecordId, o.Quantity).Should().Be((r1.OutputRecordId, 25));
        o.UpdatedAt.Should().NotBeNull();
        o.RowVer.Should().NotEqual(v1);
    }

    [Fact]
    public async Task IT_B9_090_Zero_Deletes()
    {
        await R1Async();
        Ok(await Post("tl_s", OutUrl, Body([Row(0, ver: (await Outputs()).Single().RowVer)])));
        (await Outputs()).Should().BeEmpty();
    }

    [Fact]
    public async Task IT_B9_091_Stale_RowVer()
    {
        var r1 = await R1Async();
        var v1 = (await Outputs()).Single().RowVer;
        r1.Quantity = 22;
        await Db.SaveChangesAsync();
        await Reject("tl_s", P, OutUrl, Body([Row(25, ver: v1)]), "409:COMMON_CONCURRENCY_CONFLICT");
        (await Outputs()).Single().Quantity.Should().Be(22);
    }

    [Fact]
    public async Task IT_B9_092_Same_Key_Without_RowVer()
    {
        await R1Async();
        var r = await Post("tl_s", OutUrl, Body([Row(25)]));
        Expect(r, "409:COMMON_DUPLICATE", "409:COMMON_CONCURRENCY_CONFLICT", "200");
        (await Outputs()).Should().ContainSingle();
    }

    [Fact]
    public async Task IT_B9_093_Shift_All()
    {
        await AllocAsync();
        await Reject("tl_s", P, OutUrl, Body(shift: "ALL"), "400", "409:COMMON_CONSTRAINT_VIOLATION");
    }

    [Fact]
    public async Task IT_B9_094_Shift_Lowercase()
    {
        await AllocAsync();
        Ok(await Post("tl_s", OutUrl, Body(shift: "morning"))); // mã ca không phân biệt hoa thường
        (await Outputs()).Single().ShiftCode.Should().Be("MORNING");
    }

    [Fact]
    public async Task IT_B9_095_Operation_Without_Rate()
    {
        await AllocAsync(op: K.Op4);
        await Deny("tl_s", P, OutUrl, Body([Row(5, op: K.Op4)]), 400, 409);
    }

    [Fact]
    public async Task IT_B9_096_No_Attendance_Warning()
    {
        await Db.DailyTimesheets.Where(x => x.EmployeeId == W2 && x.WorkDate == T).ExecuteDeleteAsync();
        await AllocAsync(workerId: W2);
        Ok(await Post("tl_s", OutUrl, Body([Row(10, W2)])));
        (await Outputs()).Single().NoAttendanceWarning.Should().BeTrue();
    }

    [Fact]
    public async Task IT_B9_097_Outside_Assignment()
    {
        await AssignAsync();
        await AllocAsync(op: K.Op2);
        Ok(await Post("tl_s", OutUrl, Body([Row(10, op: K.Op2)])));
        (await Outputs()).Single().IsOutsideAssignment.Should().BeTrue();
    }

    [Fact]
    public async Task IT_B9_098_Edit_After_Deadline_Without_Reason()
    {
        await R1Async(Clock.Now.AddDays(-1));
        await Deny("tl_s", P, OutUrl, Body([Row(25, ver: (await Outputs()).Single().RowVer)]), 403);
    }

    [Fact]
    public async Task IT_B9_099_Edit_After_Deadline_With_Reason()
    {
        await R1Async(Clock.Now.AddDays(-1));
        var audit = await LastAuditAsync();
        var r = await Post("tl_s", OutUrl, Body([Row(25, ver: (await Outputs()).Single().RowVer)], reason: "Bổ sung số liệu"));
        Expect(r, "403:PRODUCTION_EDIT_DEADLINE_PASSED"); // quá hạn: tổ trưởng không sửa được dù có lý do
        (await Outputs()).Single().Quantity.Should().NotBe(25);
        (await AuditsAfter(audit)).Should().BeEmpty();
    }

    [Fact]
    public async Task IT_B9_100_Team_Leader_Cannot_Spoof_Team()
    {
        await AllocAsync();
        var body = Body();
        body["sewingTeamId"] = TS2;
        Ok(await Post("tl_s", OutUrl, body));
        (await Outputs()).Single().SewingTeamId.Should().Be(TS);
    }

    [Fact]
    public async Task IT_B9_101_Locked_Period()
    {
        await AllocAsync();
        var body = Body();
        body["workDate"] = new DateOnly(2026, 10, 15);
        var r = await Reject("tl_s", P, OutUrl, body, "409");
        r.ErrorCode.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task IT_B9_102_Second_Row_Above_Cap_Rolls_Back()
    {
        await AllocAsync();
        await AllocAsync(10, workerId: W2);
        await Deny("tl_s", P, OutUrl, Body([Row(10), Row(999, W2)]), 400, 409);
    }

    [Fact]
    public async Task IT_B9_103_Missing_WorkDate()
    {
        await AllocAsync();
        var body = Body();
        body.Remove("workDate");
        await Deny("tl_s", P, OutUrl, body, 400);
        (await Outputs()).Should().BeEmpty();
    }

    [Fact]
    public async Task IT_B9_105_Manager_Saves_For_Team()
    {
        await AllocAsync();
        var audit = await LastAuditAsync();
        var body = Body();
        body["sewingTeamId"] = TS;
        Ok(await Post("mgr", MOut, body));
        (await Outputs()).Single().SewingTeamId.Should().Be(TS);
        (await AuditsAfter(audit)).Should().NotBeEmpty();
    }

    [Fact]
    public async Task IT_B9_106_Manager_Without_Team()
    {
        await AllocAsync();
        await Deny("mgr", P, MOut, Body(), 400);
    }

    [Fact]
    public async Task IT_B9_107_Grid()
    {
        await ProducedAsync();
        var r = await Read("tl_s", $"{OutUrl}/grid?workDate={T:yyyy-MM-dd}&shiftCode=MORNING&orderLineId={K.Ol1.OrderLineId}&allDay=false");
        r.Body.Should().Contain(":20").And.Contain("rowVer").And.Contain(B64((await Outputs()).Single().RowVer).Replace("+", "\\u002B"));
    }

    [Fact]
    public async Task IT_B9_108_Manager_Grid_All_Day()
    {
        await AllocAsync(40);
        await OutputAsync(13);
        var r = await Read("mgr", $"{MOut}/grid?workDate={T:yyyy-MM-dd}&orderLineId={K.Ol1.OrderLineId}&allDay=true&sewingTeamId={TS}");
        r.Body.Should().Contain(":13");
    }

    [Fact]
    public async Task IT_B9_109_Grid_Without_Date()
    {
        await ProducedAsync();
        await Deny("tl_s", G, $"{OutUrl}/grid?orderLineId={K.Ol1.OrderLineId}", null, 400);
    }

    [Theory]
    [InlineData("IT_B9_110", "adm", OutUrl)]
    [InlineData("IT_B9_111", "tl_s", MOut)]
    public Task Output_Rbac(string caseId, string who, string url)
    {
        _ = caseId;
        return Rbac(who, P, url, Body(), 403);
    }
}
