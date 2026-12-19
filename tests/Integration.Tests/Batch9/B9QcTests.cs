using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;
using static Integration.Tests.Batch9.B9Url;

namespace Integration.Tests.Batch9;

/// <summary>IT_B9_146–162, 164–170 — phiếu QC.</summary>
public sealed class B9QcTests(ITestOutputHelper output) : B9TestBase(output)
{
    private static readonly HttpMethod P = HttpMethod.Post, U = HttpMethod.Put;

    private Dictionary<string, object?> Body(int qty = 15) => new()
    {
        ["workDate"] = T, ["shiftCode"] = "MORNING", ["batchTime"] = "09:30:00", ["orderLineId"] = K.Ol1.OrderLineId, ["finishedQty"] = qty,
    };

    private Task SewnAsync(int qty = 15) => ProducedAsync(30, qty, op: K.Op2);

    /// <summary>Hạn sửa là 24 giờ kể từ CreatedAt (DEV-ALL-248): đợt cũ hơn thì đặt CreatedAt lùi lại.</summary>
    private async Task<QcBatch> Qb1Async(DateTime? createdAt = null)
    {
        await SewnAsync(20);
        var q = await QcAsync();
        if (createdAt is not null)
        {
            q.CreatedAt = createdAt.Value;
            await Db.SaveChangesAsync();
        }

        return (await Qcs()).Single();
    }

    private Dictionary<string, object?> Edit(QcBatch q, int qty = 12, string? reason = "Đếm lại") => new() { ["finishedQty"] = qty, ["reason"] = reason, ["rowVer"] = B64(q.RowVer) };

    [Fact]
    public async Task IT_B9_146_Create_Qc_Batch()
    {
        await SewnAsync();
        Ok(await Post("qa", Qc, Body()));
        var q = (await Qcs()).Should().ContainSingle().Subject;
        (q.SewingTeamId, q.InspectorId, q.FinishedQty).Should().Be((TS, K.Qa.EmployeeId, 15));
        q.EditDeadline.Should().Be(q.CreatedAt.AddHours(24));   // hạn sửa 24 giờ kể từ lúc tạo đợt
    }

    [Fact]
    public async Task IT_B9_147_Qa_Cannot_Spoof_Team()
    {
        await SewnAsync();
        var body = Body();
        body["sewingTeamId"] = TS2;
        var r = await Post("qa", Qc, body);
        Expect(r, "200", "403");
        var rows = await Qcs();
        rows.Should().NotContain(x => x.SewingTeamId == TS2);
        if (r.Code == 200) rows.Should().ContainSingle(x => x.SewingTeamId == TS);
    }

    [Fact]
    public async Task IT_B9_148_Duplicate_Batch()
    {
        await SewnAsync(20);
        await QcAsync(5);
        await Reject("qa", P, Qc, Body(5), "409:QC_BATCH_DUPLICATE");
        (await Qcs()).Should().ContainSingle();
    }

    [Fact]
    public async Task IT_B9_149_Zero_Qty()
    {
        await SewnAsync();
        await Reject("qa", P, Qc, Body(0), "400", "409:COMMON_CONSTRAINT_VIOLATION");
    }

    [Fact]
    public async Task IT_B9_150_Negative_Qty()
    {
        await SewnAsync();
        await Deny("qa", P, Qc, Body(-3), 400, 409);
    }

    [Fact]
    public async Task IT_B9_151_Above_Sewn()
    {
        await SewnAsync();
        // Đặc tả mới: số đạt chỉ bị chặn khi vượt số tổ đã nhận (on-line), không chặn theo số đã may.
        var r = await Post("qa", Qc, Body(16));
        r.Code.Should().Be(200, r.ToString());
    }

    [Fact]
    public async Task IT_B9_152_Missing_BatchTime()
    {
        await SewnAsync();
        var body = Body();
        body.Remove("batchTime");
        var before = await Snap();
        var r = await Post("qa", Qc, body);
        Expect(r, "400", "200");
        if (r.Code == 400) await Same(before);
        else (await Qcs()).Single().BatchTime.Should().Be(TimeOnly.MinValue);
    }

    [Fact]
    public async Task IT_B9_153_Locked_Period()
    {
        await SewnAsync();
        var body = Body();
        body["workDate"] = new DateOnly(2026, 10, 15);
        await Reject("qa", P, Qc, body, "409:PRODUCTION_PERIOD_LOCKED");
    }

    [Fact]
    public async Task IT_B9_154_Update()
    {
        var q = await Qb1Async();
        Ok(await Put("qa", $"{Qc}/{q.QcBatchId}", Edit(q)));
        var x = (await Qcs()).Single();
        x.FinishedQty.Should().Be(12);
        x.UpdatedAt.Should().NotBeNull();
        x.RowVer.Should().NotEqual(q.RowVer);
    }

    [Fact]
    public async Task IT_B9_155_Update_After_Deadline()
    {
        var q = await Qb1Async(Clock.Now.AddHours(-25));
        await Deny("qa", U, $"{Qc}/{q.QcBatchId}", Edit(q), 403);
    }

    [Fact]
    public async Task IT_B9_154a_Update_Without_Reason_Is_Rejected()
    {
        var q = await Qb1Async();
        await Deny("qa", U, $"{Qc}/{q.QcBatchId}", Edit(q, 12, null), 400);
        (await Qcs()).Single().FinishedQty.Should().Be(q.FinishedQty);
    }

    [Fact]
    public async Task IT_B9_156_Update_Stale_RowVer()
    {
        var q = await Qb1Async();
        await Db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.QcBatch SET FinishedQty = FinishedQty WHERE QcBatchId = {q.QcBatchId}");
        await Reject("qa", U, $"{Qc}/{q.QcBatchId}", Edit(q), "409:COMMON_CONCURRENCY_CONFLICT");
    }

    [Fact]
    public async Task IT_B9_157_Manager_Update()
    {
        var q = await Qb1Async();
        var audit = await LastAuditAsync();
        Ok(await Put("mgr", $"{MQc}/{q.QcBatchId}", Edit(q, 10, "Đếm lại")));
        (await Qcs()).Single().FinishedQty.Should().Be(10);
        (await AuditsAfter(audit)).Should().NotBeEmpty();
    }

    [Fact]
    public async Task IT_B9_158_Qa_Cannot_Edit_Other_Team()
    {
        await QcAsync(5, TS2, K.Qa2.EmployeeId);
        var q = (await Qcs()).Single();
        await Deny("qa", U, $"{Qc}/{q.QcBatchId}", Edit(q, 4), 403, 404);
    }

    [Fact]
    public async Task IT_B9_159_Qa_Delete()
    {
        var q = await Qb1Async();
        Ok(await Post("qa", $"{Qc}/{q.QcBatchId}/delete", new { Reason = "Ghi nhầm", RowVer = B64(q.RowVer) }));
        (await Qcs()).Should().BeEmpty();
    }

    [Fact]
    public async Task IT_B9_160_Delete_Negative_Batch()
    {
        await Qb1Async();
        var d = await DefectAsync("QC_LOSS", 1);
        var neg = await QcAsync(-1, time: new TimeOnly(10, 0), defectId: d.DefectRecordId);
        var row = (await Qcs()).Single(x => x.QcBatchId == neg.QcBatchId);
        await Deny("qa", P, $"{Qc}/{row.QcBatchId}/delete", new { Reason = "x", RowVer = B64(row.RowVer) }, 400, 409);
    }

    [Fact]
    public async Task IT_B9_161_Delete_In_Locked_Period()
    {
        await Seeder.UpsertPeriodAsync8("2026-10", "OPEN");
        var q = await QcAsync(5, date: new DateOnly(2026, 10, 15));
        await Seeder.UpsertPeriodAsync8("2026-10", "LOCKED");
        var row = (await Qcs()).Single();
        await Reject("qa", P, $"{Qc}/{q.QcBatchId}/delete", new { Reason = "x", RowVer = B64(row.RowVer) }, "409:PRODUCTION_PERIOD_LOCKED");
    }

    [Fact]
    public async Task IT_B9_162_Manager_Delete()
    {
        var q = await Qb1Async();
        var audit = await LastAuditAsync();
        Ok(await Post("mgr", $"{MQc}/{q.QcBatchId}/delete", new { Reason = "Trùng", RowVer = B64(q.RowVer) }));
        (await Qcs()).Should().BeEmpty();
        (await AuditsAfter(audit)).Should().NotBeEmpty();
    }

    [Fact]
    public async Task IT_B9_164_List_Own_Team()
    {
        var mine = await QcAsync(5);
        var other = await QcAsync(5, TS2, K.Qa2.EmployeeId);
        var r = await Read("qa", $"{Qc}?workDate={T:yyyy-MM-dd}");
        IdSet(r, "qcBatchId").Should().Contain(mine.QcBatchId).And.NotContain(other.QcBatchId);
    }

    [Fact]
    public async Task IT_B9_165_On_Line()
    {
        await SewnAsync(17);
        var r = await Read("qa", $"{Qc}/on-line?orderLineId={K.Ol1.OrderLineId}");
        // Đặc tả mới: on-line tính từ số tổ đã nhận (100), không phải số đã may.
        r.Body.Should().Contain("\"onLine\":100");
    }

    [Fact]
    public async Task IT_B9_166_On_Line_Other_Team()
    {
        await SewnAsync(17);
        await AllocAsync(50, workerId: W3, op: K.Op2, teamId: TS2);
        await OutputAsync(43, W3, K.Op2, TS2);
        var before = await Snap();
        var r = await Get("qa", $"{Qc}/on-line?orderLineId={K.Ol1.OrderLineId}&sewingTeamId={TS2}");
        Expect(r, "403", "404", "200");
        r.Body.Should().NotContain(":43");
        await Same(before);
    }

    [Fact]
    public async Task IT_B9_167_Manager_List()
    {
        var mine = await QcAsync(5);
        var other = await QcAsync(5, TS2, K.Qa2.EmployeeId);
        var r = await Read("mgr", $"{MQc}?sewingTeamId={TS2}&orderLineId={K.Ol1.OrderLineId}");
        IdSet(r, "qcBatchId").Should().Contain(other.QcBatchId).And.NotContain(mine.QcBatchId);
    }

    [Theory]
    [InlineData("IT_B9_168", "adm", "POST", Qc)]
    [InlineData("IT_B9_169", "qa", "PUT", MQc + "/{id}")]
    [InlineData("IT_B9_170", "tl_s", "POST", Qc)]
    public async Task Qc_Rbac(string caseId, string who, string method, string url)
    {
        _ = caseId;
        var q = await Qb1Async();
        await Rbac(who, new HttpMethod(method), url.Replace("{id}", q.QcBatchId.ToString()), method == "PUT" ? Edit(q) : Body(), 403);
    }
}
