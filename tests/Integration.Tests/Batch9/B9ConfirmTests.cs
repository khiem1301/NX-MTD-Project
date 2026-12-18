using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;
using static Integration.Tests.Batch9.B9Url;

namespace Integration.Tests.Batch9;

/// <summary>IT_B9_060–079, 081–084, 173 — xác nhận / từ chối phiếu giao.</summary>
public sealed class B9ConfirmTests(ITestOutputHelper output) : B9TestBase(output)
{
    private static readonly HttpMethod P = HttpMethod.Post;
    private static string Behalf(int id) => $"{Wa}/{id}/confirm-on-behalf";
    private static object Reason(string s) => new { OnBehalfReason = s };

    [Fact]
    public async Task IT_B9_060_Confirm_On_Behalf()
    {
        var a = await AllocAsync(30, "PENDING");
        Ok(await Post("tl_s", Behalf(a.WorkAllocationId), Reason("w1 không có điện thoại")));
        var x = await Alloc(a.WorkAllocationId);
        (x.Status, x.ConfirmMode, x.OnBehalfReason, x.ConfirmedQty).Should().Be(("CONFIRMED", "ON_BEHALF", "w1 không có điện thoại", 30));
        x.ConfirmedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task IT_B9_061_On_Behalf_Empty_Reason()
    {
        var a = await AllocAsync(30, "PENDING");
        await Reject("tl_s", P, Behalf(a.WorkAllocationId), Reason(""), "400", "409:COMMON_CONSTRAINT_VIOLATION");
        (await Alloc(a.WorkAllocationId)).Status.Should().Be("PENDING");
    }

    [Fact]
    public async Task IT_B9_062_On_Behalf_Reason_500()
    {
        var a = await AllocAsync(30, "PENDING");
        Ok(await Post("tl_s", Behalf(a.WorkAllocationId), Reason(Str(500))));
        (await Alloc(a.WorkAllocationId)).OnBehalfReason.Should().HaveLength(500);
    }

    [Fact]
    public async Task IT_B9_063_On_Behalf_Reason_501()
    {
        var a = await AllocAsync(30, "PENDING");
        await Deny("tl_s", P, Behalf(a.WorkAllocationId), Reason(Str(501)), 400);
    }

    [Fact]
    public async Task IT_B9_064_Confirm_All_Of_Worker()
    {
        for (var i = 0; i < 3; i++) await AllocAsync(10, "PENDING");
        Ok(await Post("tl_s", $"{Wa}/workers/{W1}/confirm-on-behalf", Reason("Xác nhận hộ cuối ca")));
        (await Allocs()).Should().HaveCount(3).And.OnlyContain(x => x.Status == "CONFIRMED" && x.ConfirmMode == "ON_BEHALF");
    }

    [Theory]
    [InlineData("IT_B9_065", false)]
    [InlineData("IT_B9_066", true)]
    public async Task Other_Team_Cannot_Be_Confirmed(string caseId, bool byWorker)
    {
        _ = caseId;
        var a = await AllocAsync(10, "PENDING", W3, teamId: TS2);
        await Deny("tl_s", P, byWorker ? $"{Wa}/workers/{W3}/confirm-on-behalf" : Behalf(a.WorkAllocationId), Reason("x"), 403, 404);
    }

    [Fact]
    public async Task IT_B9_067_On_Behalf_Already_Confirmed()
    {
        var a = await AllocAsync();
        await Deny("tl_s", P, Behalf(a.WorkAllocationId), Reason("x"), 409);
    }

    [Theory]
    [InlineData("IT_B9_068", false)]
    [InlineData("IT_B9_069", true)]
    public async Task Worker_Sees_Only_Own(string caseId, bool spoof)
    {
        _ = caseId;
        var mine = await AllocAsync(10, "PENDING");
        var other = await AllocAsync(10, "PENDING", W2);
        var r = await Read("w1", spoof ? $"{Wkr}?workerId={W2}" : Wkr);
        // Đặc tả mới: tham số workerId giả mạo làm danh sách rỗng (không rò rỉ phân công của người khác).
        if (spoof) IdSet(r, "workAllocationId").Should().NotContain(other.WorkAllocationId);
        else IdSet(r, "workAllocationId").Should().Contain(mine.WorkAllocationId).And.NotContain(other.WorkAllocationId);
    }

    [Fact]
    public async Task IT_B9_070_Worker_Confirm()
    {
        var a = await AllocAsync(30, "PENDING");
        Ok(await Post("w1", $"{Wkr}/{a.WorkAllocationId}/confirm"));
        var x = await Alloc(a.WorkAllocationId);
        (x.Status, x.ConfirmMode, x.ConfirmedQty).Should().Be(("CONFIRMED", "WORKER", 30));
        x.ConfirmedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task IT_B9_071_Confirm_Other_Worker()
    {
        var a = await AllocAsync(10, "PENDING", W2);
        await Deny("w1", P, $"{Wkr}/{a.WorkAllocationId}/confirm", null, 403, 404);
        (await Alloc(a.WorkAllocationId)).Status.Should().Be("PENDING");
    }

    [Fact]
    public async Task IT_B9_072_Confirm_Batch()
    {
        var a = await AllocAsync(10, "PENDING");
        var b = await AllocAsync(12, "PENDING");
        Ok(await Post("w1", $"{Wkr}/confirm-batch", new { WorkAllocationIds = new[] { a.WorkAllocationId, b.WorkAllocationId } }));
        (await Allocs()).Should().OnlyContain(x => x.Status == "CONFIRMED" && x.ConfirmMode == "WORKER");
    }

    [Fact]
    public async Task IT_B9_073_Batch_With_Other_Worker()
    {
        var a = await AllocAsync(10, "PENDING");
        var b = await AllocAsync(10, "PENDING", W2);
        await Deny("w1", P, $"{Wkr}/confirm-batch", new { WorkAllocationIds = new[] { a.WorkAllocationId, b.WorkAllocationId } }, 403, 404, 400);
        (await Alloc(a.WorkAllocationId)).Status.Should().Be("PENDING");
    }

    [Fact]
    public async Task IT_B9_074_Batch_With_Confirmed()
    {
        var a = await AllocAsync(10, "PENDING");
        var b = await AllocAsync(10);
        await Deny("w1", P, $"{Wkr}/confirm-batch", new { WorkAllocationIds = new[] { a.WorkAllocationId, b.WorkAllocationId } }, 409, 400);
        (await Alloc(a.WorkAllocationId)).Status.Should().Be("PENDING");
    }

    [Fact]
    public Task IT_B9_075_Batch_Empty() => Deny("w1", P, $"{Wkr}/confirm-batch", new { WorkAllocationIds = Array.Empty<int>() }, 400);

    [Fact]
    public async Task IT_B9_076_Worker_Reject()
    {
        var a = await AllocAsync(30, "PENDING");
        Ok(await Post("w1", $"{Wkr}/{a.WorkAllocationId}/reject", new { Reason = "Không nhận đủ bộ" }));
        var x = await Alloc(a.WorkAllocationId);
        (x.Status, x.RejectReason).Should().Be(("REJECTED", "Không nhận đủ bộ"));
    }

    [Fact]
    public async Task IT_B9_077_Reject_Empty_Reason()
    {
        var a = await AllocAsync(30, "PENDING");
        await Reject("w1", P, $"{Wkr}/{a.WorkAllocationId}/reject", new { Reason = "" }, "400", "409:COMMON_CONSTRAINT_VIOLATION");
    }

    [Fact]
    public async Task IT_B9_078_Reject_Reason_501()
    {
        var a = await AllocAsync(30, "PENDING");
        await Deny("w1", P, $"{Wkr}/{a.WorkAllocationId}/reject", new { Reason = Str(501) }, 400);
    }

    [Fact]
    public async Task IT_B9_079_Reject_Confirmed()
    {
        var a = await AllocAsync();
        await Deny("w1", P, $"{Wkr}/{a.WorkAllocationId}/reject", new { Reason = "x" }, 409);
    }

    [Theory]
    [InlineData("IT_B9_081", "tl_s", 403)]
    [InlineData("IT_B9_173", "anonymous", 401)]
    public async Task Worker_Confirm_Rbac(string caseId, string who, int code)
    {
        _ = caseId;
        var a = await AllocAsync(30, "PENDING");
        await Rbac(who, P, $"{Wkr}/{a.WorkAllocationId}/confirm", null, code);
    }

    [Fact]
    public async Task IT_B9_082_Auto_Confirm_After_61_Minutes()
    {
        var a = await AllocAsync(30, "PENDING", createdAt: Clock.Now.AddMinutes(-61));
        // Đặc tả mới: tự xác nhận do tác vụ nền chạy (không còn xảy ra khi đọc danh sách); gọi tác vụ rồi đọc lại.
        await Scope.ServiceProvider.GetRequiredService<NX_MTD.Application.Interfaces.IWorkAllocationAutoConfirmService>().RunAsync(default);
        var r = Ok(await Get("w1", Wkr));
        var item = r.Items().Single(x => JInt(x, "workAllocationId") == a.WorkAllocationId);
        JStr(item, "status").Should().BeEquivalentTo("CONFIRMED", r.Body);
        var x = await Alloc(a.WorkAllocationId);
        (x.Status, x.ConfirmMode).Should().Be(("CONFIRMED", "SYSTEM"));
    }

    [Fact]
    public async Task IT_B9_083_No_Auto_Confirm_At_59_Minutes()
    {
        var a = await AllocAsync(30, "PENDING", createdAt: Clock.Now.AddMinutes(-59));
        var r = await Read("w1", Wkr);
        var item = r.Items().Single(x => JInt(x, "workAllocationId") == a.WorkAllocationId);
        JStr(item, "status").Should().BeEquivalentTo("PENDING", r.Body);
    }

    [Fact]
    public async Task IT_B9_084_Piece_Holdings()
    {
        await ProducedAsync(30, 20);
        var r = await Read("tl_s", $"/api/v1/team-leader/piece-holdings?orderId={K.O1.OrderId}");
        var cap = await Q(db => db.Database.SqlQueryRaw<string>(
            "SELECT (SELECT * FROM dbo.vw_WorkerOutputCap WHERE WorkerId = {0} AND OperationId = {1} FOR JSON PATH) AS Value", W1, K.Op1.OperationId).ToListAsync());
        cap[0].Should().Contain("30");
        // Đặc tả mới: "đang giữ" tính theo số tổ đã nhận (received - QC - phế phẩm) theo tổ và dòng đơn.
        r.Body.Should().Contain("\"onLineQty\":100");
    }
}
