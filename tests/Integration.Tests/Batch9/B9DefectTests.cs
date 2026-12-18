using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;
using static Integration.Tests.Batch9.B9Url;

namespace Integration.Tests.Batch9;

/// <summary>IT_B9_112–126, 128–145, 171, 172 — lỗi may.</summary>
public sealed class B9DefectTests(ITestOutputHelper output) : B9TestBase(output)
{
    private static readonly HttpMethod P = HttpMethod.Post, G = HttpMethod.Get, U = HttpMethod.Put;

    private Dictionary<string, object?> Body(string type = "Rework", int qty = 2, string reason = "SkippedStitch", string? note = null) => new()
    {
        ["workDate"] = T, ["shiftCode"] = "MORNING", ["orderLineId"] = K.Ol1.OrderLineId, ["operationId"] = K.Op1.OperationId,
        ["responsibleWorkerId"] = W1, ["defectType"] = type, ["quantity"] = qty, ["reasonCode"] = reason, ["reasonNote"] = note,
    };

    private object Edit(byte[] ver, string type = "Rework", string? reason = null) => new
    {
        OperationId = K.Op1.OperationId, ResponsibleWorkerId = W1, DefectType = type, Quantity = 3, ReasonCode = "CrookedSeam", Reason = reason, RowVer = B64(ver),
    };

    private async Task<DefectRecord> CreateOkAsync(Dictionary<string, object?> body)
    {
        await ProducedAsync();
        Ok(await Post("tl_s", Df, body));
        return (await Defects()).Should().ContainSingle().Subject;
    }

    private async Task<DefectRecord> D1Async(DateTime? deadline = null, string status = "RECORDED")
    {
        await ProducedAsync();
        var d = await DefectAsync(deadline: deadline, status: status);
        return await Defect(d.DefectRecordId);
    }

    [Fact]
    public async Task IT_B9_112_Record_Rework()
    {
        var d = await CreateOkAsync(Body());
        (d.DefectType, d.DefectReasonCode, d.Status, d.RecordedBy, d.SewingTeamId).Should().Be(("REWORK", "SKIPPED_STITCH", "RECORDED", S0.Tl1.EmployeeId, TS));
        d.DefectCode.Should().NotBeNullOrWhiteSpace();
        d.EditDeadline.Should().BeCloseTo(Clock.Now.AddHours(24), TimeSpan.FromHours(1));
        (await Q(db => db.DefectRecords.CountAsync(x => x.DefectCode == d.DefectCode))).Should().Be(1);
    }

    [Theory]
    [InlineData("IT_B9_113", "Scrap", "Torn", "SCRAP")]
    [InlineData("IT_B9_114", "OutputErr", "WrongSize", "OUTPUT_ERR")]
    public async Task Record_Priced_Defect(string caseId, string type, string reason, string dbType)
    {
        _ = caseId;
        // Mã lý do được coi là "Khác" nên bắt buộc ghi chú.
        var d = await CreateOkAsync(Body(type, 1, reason, caseId == "IT_B9_114" ? "Ghi chú lỗi" : null));
        d.DefectType.Should().Be(dbType);
        d.PieceRateId.Should().NotBeNull();
    }

    [Fact]
    public async Task IT_B9_115_Record_QcLoss()
    {
        await ProducedAsync(30, 20, op: K.Op2);
        await QcAsync(10);
        var body = Body("QcLoss", 1, "Stained", "Ghi chú lỗi");
        body["responsibleWorkerId"] = K.Qa.EmployeeId;
        Ok(await Post("tl_s", Df, body));
        var d = (await Defects()).Should().ContainSingle().Subject;
        d.OperationId.Should().BeNull();
        (await Qcs()).Should().ContainSingle(x => x.DefectRecordId == d.DefectRecordId && x.FinishedQty == -1);
    }

    [Fact]
    public async Task IT_B9_116_Other_Without_Note()
    {
        await ProducedAsync();
        await Reject("tl_s", P, Df, Body(reason: "Other"), "400", "409:COMMON_CONSTRAINT_VIOLATION");
    }

    [Fact]
    public async Task IT_B9_117_Note_500() => (await CreateOkAsync(Body(reason: "Other", note: Str(500)))).ReasonNote.Should().HaveLength(500);

    [Fact]
    public async Task IT_B9_118_Note_501()
    {
        await ProducedAsync();
        await Deny("tl_s", P, Df, Body(reason: "Other", note: Str(501)), 400);
    }

    [Fact]
    public async Task IT_B9_119_Uppercase_Type()
    {
        await ProducedAsync();
        var before = await Snap();
        var r = await Post("tl_s", Df, Body("REWORK"));
        Expect(r, "400", "200");
        if (r.Code == 400) await Same(before);
        else (await Defects()).Single().DefectType.Should().Be("REWORK");
    }

    [Fact]
    public async Task IT_B9_120_Unknown_Type()
    {
        await ProducedAsync();
        await Deny("tl_s", P, Df, Body("Broken"), 400);
    }

    [Fact]
    public async Task IT_B9_121_Zero_Quantity()
    {
        await ProducedAsync();
        await Deny("tl_s", P, Df, Body(qty: 0), 400, 409);
    }

    private async Task<int> LimitAsync()
    {
        var r = await Read("tl_s", $"{Df}/limit?orderLineId={K.Ol1.OrderLineId}&defectType=Scrap&operationId={K.Op1.OperationId}&responsibleWorkerId={W1}&workDate={T:yyyy-MM-dd}");
        var limit = r.Data.ValueKind == System.Text.Json.JsonValueKind.Number ? r.Data.GetInt32()
            : JInt(r.Data, "limit") ?? JInt(r.Data, "maxQuantity") ?? JInt(r.Data, "remaining") ?? JInt(r.Data, "maxQty") ?? -1;
        limit.Should().BeGreaterThanOrEqualTo(0, r.Body);
        return limit;
    }

    [Fact]
    public async Task IT_B9_122_Limit()
    {
        await ProducedAsync();
        // Đặc tả mới: hạn mức phế phẩm theo số tổ đã nhận (on-line), không theo số công nhân đã làm.
        (await LimitAsync()).Should().BeLessThanOrEqualTo(100).And.BeGreaterThan(0);
    }

    [Fact]
    public async Task IT_B9_123_Above_Limit()
    {
        await ProducedAsync();
        await Reject("tl_s", P, Df, Body("Scrap", await LimitAsync() + 1, "Torn"), "400", "409:COMMON_DB_RULE");
    }

    [Fact]
    public async Task IT_B9_124_At_Limit()
    {
        await ProducedAsync();
        var limit = await LimitAsync();
        Ok(await Post("tl_s", Df, Body("Scrap", limit, "Torn")));
        (await Defects()).Single().Quantity.Should().Be(limit);
    }

    [Fact]
    public async Task IT_B9_125_Worker_Of_Other_Team()
    {
        await ProducedAsync();
        var body = Body();
        body["responsibleWorkerId"] = W3;
        await Deny("tl_s", P, Df, body, 409);
    }

    [Fact]
    public async Task IT_B9_126_Locked_Period()
    {
        await ProducedAsync();
        var body = Body();
        body["workDate"] = new DateOnly(2026, 10, 15);
        await Reject("tl_s", P, Df, body, "409:PRODUCTION_PERIOD_LOCKED");
    }

    [Fact]
    public async Task IT_B9_128_Update_Defect()
    {
        var d = await D1Async();
        var audit = await LastAuditAsync();
        Ok(await Put("tl_s", $"{Df}/{d.DefectRecordId}", Edit(d.RowVer)));
        var x = await Defect(d.DefectRecordId);
        (x.Quantity, x.DefectReasonCode).Should().Be((3, "CROOKED_SEAM"));
        x.UpdatedAt.Should().NotBeNull();
        x.RowVer.Should().NotEqual(d.RowVer);
        (await AuditsAfter(audit)).Should().NotBeEmpty();
    }

    [Fact]
    public async Task IT_B9_129_Update_After_Deadline()
    {
        var d = await D1Async(Clock.Now.AddHours(-1));
        await Deny("tl_s", U, $"{Df}/{d.DefectRecordId}", Edit(d.RowVer), 409, 400, 403);
    }

    [Fact]
    public async Task IT_B9_130_Update_Stale_RowVer()
    {
        var d = await D1Async();
        await Db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.DefectRecord SET Quantity = Quantity WHERE DefectRecordId = {d.DefectRecordId}");
        await Reject("tl_s", U, $"{Df}/{d.DefectRecordId}", Edit(d.RowVer), "409:COMMON_CONCURRENCY_CONFLICT");
    }

    [Fact]
    public async Task IT_B9_131_Manager_Update_Without_Reason()
    {
        var d = await D1Async();
        await Deny("mgr", U, $"{MDf}/{d.DefectRecordId}", Edit(d.RowVer), 400);
    }

    [Fact]
    public async Task IT_B9_132_Manager_Update_With_Reason()
    {
        var d = await D1Async();
        var audit = await LastAuditAsync();
        Ok(await Put("mgr", $"{MDf}/{d.DefectRecordId}", Edit(d.RowVer, reason: "Điều chỉnh theo biên bản")));
        (await Defect(d.DefectRecordId)).Quantity.Should().Be(3);
        var rows = await AuditsAfter(audit);
        rows.Should().NotBeEmpty();
        System.Text.Json.JsonSerializer.Serialize(rows, new System.Text.Json.JsonSerializerOptions
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles,
        }).Should().Contain("Điều chỉnh theo biên bản");
    }

    [Fact]
    public async Task IT_B9_133_Change_Rework_To_QcLoss()
    {
        await ProducedAsync(30, 20, op: K.Op2);
        await ProducedAsync();
        await QcAsync(10);
        var d = await Defect((await DefectAsync()).DefectRecordId);
        var r = await Put("tl_s", $"{Df}/{d.DefectRecordId}", Edit(d.RowVer, "QcLoss"));
        Expect(r, "200", "400");
        if (r.Code != 200) return;
        (await Defect(d.DefectRecordId)).OperationId.Should().BeNull();
        (await Qcs()).Should().Contain(x => x.DefectRecordId == d.DefectRecordId && x.FinishedQty < 0);
    }

    [Theory]
    [InlineData("IT_B9_134", false)]
    [InlineData("IT_B9_139", true)]
    public async Task Other_Team_Defect(string caseId, bool cancel)
    {
        _ = caseId;
        var d = await Defect((await DefectAsync(workerId: W3, teamId: TS2)).DefectRecordId);
        if (cancel) await Deny("tl_s", P, $"{Df}/{d.DefectRecordId}/cancel", new { Reason = "x", RowVer = B64(d.RowVer) }, 403, 404);
        else await Deny("tl_s", U, $"{Df}/{d.DefectRecordId}", Edit(d.RowVer), 403, 404);
    }

    [Fact]
    public async Task IT_B9_135_Cancel_Without_Reason()
    {
        var d = await D1Async();
        await Deny("tl_s", P, $"{Df}/{d.DefectRecordId}/cancel", new { RowVer = B64(d.RowVer) }, 400);
    }

    [Fact]
    public async Task IT_B9_136_Cancel()
    {
        var d = await D1Async();
        var audit = await LastAuditAsync();
        Ok(await Post("tl_s", $"{Df}/{d.DefectRecordId}/cancel", new { Reason = "Ghi nhầm", RowVer = B64(d.RowVer) }));
        (await Defect(d.DefectRecordId)).Status.Should().Be("CANCELLED");
        (await AuditsAfter(audit)).Should().NotBeEmpty();
    }

    [Fact]
    public async Task IT_B9_137_Cancel_QcLoss_Removes_Negative_Batch()
    {
        await ProducedAsync(30, 20, op: K.Op2);
        await QcAsync(10);
        var d = await Defect((await DefectAsync("QC_LOSS", 1)).DefectRecordId);
        await QcAsync(-1, time: new TimeOnly(10, 0), defectId: d.DefectRecordId);
        Ok(await Post("tl_s", $"{Df}/{d.DefectRecordId}/cancel", new { Reason = "Ghi nhầm", RowVer = B64(d.RowVer) }));
        (await Defect(d.DefectRecordId)).Status.Should().Be("CANCELLED");
        (await Qcs()).Should().NotContain(x => x.DefectRecordId == d.DefectRecordId);
    }

    [Fact]
    public async Task IT_B9_138_Cancel_Twice()
    {
        var d = await D1Async(status: "CANCELLED");
        await Deny("tl_s", P, $"{Df}/{d.DefectRecordId}/cancel", new { Reason = "x", RowVer = B64(d.RowVer) }, 409);
    }

    [Fact]
    public async Task IT_B9_140_List_Cannot_Spoof_Team()
    {
        var mine = await DefectAsync();
        var other = await DefectAsync(workerId: W3, teamId: TS2);
        var r = await Read("tl_s", $"{Df}?sewingTeamId={TS2}");
        IdSet(r, "defectRecordId").Should().NotContain(other.DefectRecordId);
        mine.SewingTeamId.Should().Be(TS);
    }

    [Fact]
    public async Task IT_B9_141_Manager_Filters()
    {
        var match = await DefectAsync("SCRAP", 1, W3, TS2);
        var rework = await DefectAsync("REWORK", 1, W3, TS2);
        var mine = await DefectAsync("SCRAP", 1);
        var r = await Read("mgr", $"{MDf}?sewingTeamId={TS2}&status=Recorded&defectType=Scrap&pageSize=100");
        IdSet(r, "defectRecordId").Should().Contain(match.DefectRecordId).And.NotContain([rework.DefectRecordId, mine.DefectRecordId]);
    }

    [Fact]
    public async Task IT_B9_142_Filter_QcLoss_And_Locked()
    {
        var loss = await DefectAsync("QC_LOSS", 1, status: "LOCKED");
        var rework = await DefectAsync();
        var before = await Snap();
        foreach (var query in new[] { "defectType=QcLoss", "status=Locked" })
        {
            var r = await Get("tl_s", $"{Df}?{query}");
            Expect(r, "200", "400");
            if (r.Code == 200) IdSet(r, "defectRecordId").Should().Contain(loss.DefectRecordId).And.NotContain(rework.DefectRecordId);
        }

        await Same(before);
    }

    [Theory]
    [InlineData("IT_B9_143", false)]
    [InlineData("IT_B9_144", true)]
    public async Task My_Defects(string caseId, bool spoof)
    {
        _ = caseId;
        var a = await DefectAsync();
        var b = await DefectAsync("SCRAP", 1);
        var other = await DefectAsync(workerId: W2);
        var r = await Read("w1", spoof ? $"{My}?sewingTeamId={TS2}" : My);
        IdSet(r, "defectRecordId").Should().BeEquivalentTo(new[] { a.DefectRecordId, b.DefectRecordId }).And.NotContain(other.DefectRecordId);
    }

    [Fact]
    public async Task IT_B9_145_My_Defects_As_Manager()
    {
        await DefectAsync();
        (await Read("mgr", My)).Items().Should().BeEmpty();
    }

    [Theory]
    [InlineData("IT_B9_171", "w1", "POST", Df, 403)]
    [InlineData("IT_B9_172", "anonymous", "GET", My, 401)]
    public Task Defect_Rbac(string caseId, string who, string method, string url, int code)
    {
        _ = caseId;
        return Rbac(who, new HttpMethod(method), url, method == "POST" ? Body() : null, code);
    }
}
