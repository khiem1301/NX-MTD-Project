using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;
using static Integration.Tests.Batch11.B11Url;

namespace Integration.Tests.Batch11;

/// <summary>IT_B11_134–154, 157–166, 169, 170 — đơn của tôi, hộp xử lý, ràng buộc DB.</summary>
public sealed class B11RequestHandleTests(ITestOutputHelper output) : B11TestBase(output)
{
    private static readonly HttpMethod Pu = HttpMethod.Put;

    private Task<Request> R1(string status = "PENDING_APPROVAL") => Seeder.Request11Async("SPARE_PARTS", status, K.Ele.EmployeeId);
    private Task<Request> R5(string status = "PENDING_PROCESSING") => Seeder.Request11Async("MACHINE_REPAIR", status, S0.Tl1.EmployeeId, TS);
    private Task<Request> R8() => Seeder.Request11Async("OTHER", "PENDING_APPROVAL", W1, TS, "TEAM_LEADER", TS);

    private async Task<Request> Touched(Request r)
    {
        var old = new Request { RequestId = r.RequestId, RowVer = r.RowVer };
        r.Content = "đã đổi";
        await Db.SaveChangesAsync();
        return old;
    }

    private static object Edit(byte[] ver, string? type = null) => new
    {
        title = "Thay kim + suốt", content = "...", lines = new[] { new { itemDescription = "Suốt", quantity = 10 } }, rowVer = B64(ver), requestType = type,
    };

    [Fact]
    public async Task IT_B11_134_My_List_Filters()
    {
        var mine = await R1();
        var done = await R1("COMPLETED");
        var other = await Seeder.Request11Async("OTHER", "PENDING_APPROVAL", W1, TS, "ACCOUNTANT");
        var r = await Read("ele", $"{ReqUrl}?requestType=SpareParts&status=PendingApproval");
        Ids(r, "requestId").Should().Contain(mine.RequestId).And.NotContain([done.RequestId, other.RequestId]);
    }

    [Fact]
    public async Task IT_B11_135_Upper_Status_Filter()
    {
        var mine = await R1();
        var done = await R1("COMPLETED");
        var before = await Snap();
        var r = await Get("ele", $"{ReqUrl}?status=PENDING_APPROVAL");
        Expect(r, "200", "400");
        if (r.Code == 200) Ids(r, "requestId").Should().Contain(mine.RequestId).And.NotContain(done.RequestId);
        await Same(before);
    }

    [Fact]
    public async Task IT_B11_136_Read_Other_Persons_Request()
    {
        var r1 = await R1();
        var r = await Deny("w1", G, $"{ReqUrl}/{r1.RequestId}", null, 403, 404);
        r.Body.Should().NotContain(r1.RequestCode);
    }

    [Fact]
    public async Task IT_B11_137_Update()
    {
        var r1 = await R1();
        var ver = r1.RowVer.ToArray();
        var audit = await LastAuditAsync();
        Ok(await Put("ele", $"{ReqUrl}/{r1.RequestId}", Edit(ver)));
        var row = await ReqRow(r1.RequestId);
        row.Title.Should().Be("Thay kim + suốt");
        row.UpdatedAt.Should().NotBeNull();
        row.RowVer.Should().NotEqual(ver);
        (await Q(db => db.RequestLines.Where(x => x.RequestId == r1.RequestId).Select(x => x.ItemDescription).ToListAsync())).Should().Equal("Suốt");
        (await AuditedAfter(audit)).Should().BeTrue();
    }

    [Fact]
    public async Task IT_B11_138_Update_Stale()
    {
        var r1 = await R1();
        var old = await Touched(r1);
        await Reject("ele", Pu, $"{ReqUrl}/{r1.RequestId}", Edit(old.RowVer), "409:COMMON_CONCURRENCY_CONFLICT");
    }

    [Fact]
    public async Task IT_B11_139_Update_Approved()
    {
        var r1 = await R1("APPROVED");
        await Reject("ele", Pu, $"{ReqUrl}/{r1.RequestId}", Edit(r1.RowVer), "409");
    }

    [Fact]
    public async Task IT_B11_140_Update_Other_Persons_Request()
    {
        var r1 = await R1();
        await Deny("w1", Pu, $"{ReqUrl}/{r1.RequestId}", Edit(r1.RowVer), 403, 404);
    }

    [Fact]
    public async Task IT_B11_141_Update_Cannot_Change_Type()
    {
        var r1 = await R1();
        Expect(await Put("ele", $"{ReqUrl}/{r1.RequestId}", Edit(r1.RowVer, "NewMachine")), "200", "400");
        (await ReqRow(r1.RequestId)).RequestTypeCode.Should().Be("SPARE_PARTS");
    }

    [Fact]
    public async Task IT_B11_142_Cancel()
    {
        var r1 = await R1();
        var audit = await LastAuditAsync();
        Ok(await Post("ele", $"{ReqUrl}/{r1.RequestId}/cancel", new { reason = "Không cần nữa", rowVer = B64(r1.RowVer) }));
        (await ReqRow(r1.RequestId)).Status.Should().Be("CANCELLED");
        (await AuditedAfter(audit)).Should().BeTrue();
    }

    [Fact]
    public async Task IT_B11_143_Cancel_Completed()
    {
        var r1 = await R1("COMPLETED");
        await Reject("ele", P, $"{ReqUrl}/{r1.RequestId}/cancel", new { reason = "x", rowVer = B64(r1.RowVer) }, "409");
    }

    [Fact]
    public async Task IT_B11_144_Cancel_Other_Persons_Request()
    {
        var r1 = await R1();
        await Deny("w1", P, $"{ReqUrl}/{r1.RequestId}/cancel", new { reason = "x", rowVer = B64(r1.RowVer) }, 403, 404);
    }

    [Theory]
    [InlineData("IT_B11_145", "adm", true)]
    [InlineData("IT_B11_146", "mgr", false)]
    public async Task Inbox_Scope(string caseId, string who, bool sees)
    {
        _ = caseId;
        var r1 = await R1();
        var r = await Read(who, $"{Inbox}?pageSize=100");
        if (sees) Ids(r, "requestId").Should().Contain(r1.RequestId);
        else Ids(r, "requestId").Should().NotContain(r1.RequestId);
    }

    [Fact]
    public async Task IT_B11_147_Approve()
    {
        var r1 = await R1();
        var audit = await LastAuditAsync();
        Ok(await Post("adm", $"{Inbox}/{r1.RequestId}/approve", new { note = "Đồng ý", rowVer = B64(r1.RowVer) }));
        var row = await ReqRow(r1.RequestId);
        row.Status.Should().BeOneOf("APPROVED", "PENDING_PROCESSING");
        row.DecidedAt.Should().NotBeNull();
        (await AuditedAfter(audit)).Should().BeTrue();
    }

    [Fact]
    public async Task IT_B11_148_Approve_By_Wrong_Handler()
    {
        var r1 = await R1();
        await Deny("mgr", P, $"{Inbox}/{r1.RequestId}/approve", new { rowVer = B64(r1.RowVer) }, 403, 404);
    }

    [Fact]
    public async Task IT_B11_149_Approve_Note_Too_Long()
    {
        var r1 = await R1();
        await Reject("adm", P, $"{Inbox}/{r1.RequestId}/approve", new { note = Str(1001), rowVer = B64(r1.RowVer) }, "400");
    }

    [Fact]
    public async Task IT_B11_150_Reject_Without_Reason()
    {
        var r1 = await R1();
        await Reject("adm", P, $"{Inbox}/{r1.RequestId}/reject", new { rowVer = B64(r1.RowVer) }, "400", "409:COMMON_CONSTRAINT_VIOLATION");
    }

    [Fact]
    public async Task IT_B11_151_Reject()
    {
        var r1 = await R1();
        Ok(await Post("adm", $"{Inbox}/{r1.RequestId}/reject", new { reason = "Không có ngân sách", rowVer = B64(r1.RowVer) }));
        var row = await ReqRow(r1.RequestId);
        (row.Status, row.DecisionNote).Should().Be(("REJECTED", "Không có ngân sách"));
        row.DecidedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task IT_B11_152_Reject_Reason_Too_Long()
    {
        var r1 = await R1();
        await Reject("adm", P, $"{Inbox}/{r1.RequestId}/reject", new { reason = Str(1001), rowVer = B64(r1.RowVer) }, "400");
    }

    [Fact]
    public async Task IT_B11_153_Approve_Rejected()
    {
        var r1 = await R1("REJECTED");
        await Reject("adm", P, $"{Inbox}/{r1.RequestId}/approve", new { rowVer = B64(r1.RowVer) }, "409");
    }

    [Fact]
    public async Task IT_B11_154_Approve_Stale()
    {
        var r1 = await R1();
        var old = await Touched(r1);
        await Reject("adm", P, $"{Inbox}/{r1.RequestId}/approve", new { rowVer = B64(old.RowVer) }, "409:COMMON_CONCURRENCY_CONFLICT");
    }

    [Fact]
    public async Task IT_B11_157_Complete()
    {
        var r5 = await R5();
        Ok(await Post("ele", $"{Inbox}/{r5.RequestId}/complete", new { resultNote = "Đã thay dây curoa", rowVer = B64(r5.RowVer) }));
        var row = await ReqRow(r5.RequestId);
        (row.Status, row.ResultNote).Should().Be(("COMPLETED", "Đã thay dây curoa"));
        row.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task IT_B11_158_Not_Complete_Without_Reason()
    {
        var r5 = await R5();
        await Reject("ele", P, $"{Inbox}/{r5.RequestId}/not-complete", new { rowVer = B64(r5.RowVer) }, "400", "409:COMMON_CONSTRAINT_VIOLATION");
    }

    [Fact]
    public async Task IT_B11_159_Not_Complete()
    {
        var r5 = await R5();
        Ok(await Post("ele", $"{Inbox}/{r5.RequestId}/not-complete", new { reason = "Thiếu linh kiện", rowVer = B64(r5.RowVer) }));
        var row = await ReqRow(r5.RequestId);
        (row.Status, row.ResultNote).Should().Be(("NOT_COMPLETED", "Thiếu linh kiện"));
    }

    [Fact]
    public async Task IT_B11_160_Complete_Twice()
    {
        var r5 = await R5("COMPLETED");
        await Reject("ele", P, $"{Inbox}/{r5.RequestId}/complete", new { resultNote = "x", rowVer = B64(r5.RowVer) }, "409");
    }

    [Fact]
    public async Task IT_B11_161_Complete_Before_Approval()
    {
        var r1 = await R1();
        await Reject("adm", P, $"{Inbox}/{r1.RequestId}/complete", new { resultNote = "x", rowVer = B64(r1.RowVer) }, "409");
    }

    [Fact]
    public async Task IT_B11_162_Team_Handler_Scope()
    {
        var r8 = await R8();
        Ids(await Read("tl_s", $"{Inbox}?pageSize=100"), "requestId").Should().Contain(r8.RequestId);
        Ids(await Read("tl_s2", $"{Inbox}?pageSize=100"), "requestId").Should().NotContain(r8.RequestId);
    }

    [Fact]
    public async Task IT_B11_163_Approve_By_Other_Team_Leader()
    {
        var r8 = await R8();
        await Deny("tl_s2", P, $"{Inbox}/{r8.RequestId}/approve", new { rowVer = B64(r8.RowVer) }, 403, 404);
    }

    [Fact]
    public async Task IT_B11_164_Admin_Handles_Manager_Request()
    {
        var r9 = await Seeder.Request11Async("MATERIAL_SUPPLEMENT", "PENDING_APPROVAL", S0.Tl1.EmployeeId, TS);
        var r = await Post("adm", $"{Inbox}/{r9.RequestId}/approve", new { rowVer = B64(r9.RowVer) });
        Expect(r, "200", "403", "404");
        var status = (await ReqRow(r9.RequestId)).Status;
        if (r.Code == 200) status.Should().NotBe("PENDING_APPROVAL");
        else status.Should().Be("PENDING_APPROVAL");
    }

    [Theory]
    [InlineData("IT_B11_165", "w1")]
    [InlineData("IT_B11_166", "qa")]
    public Task Inbox_Rbac(string caseId, string who)
    {
        _ = caseId;
        return Rbac(who, G, Inbox, null, 403);
    }

    [Fact]
    public async Task IT_B11_169_Check_WorkdayValue()
    {
        var before = await Snap();
        var act = () => Q(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO dbo.DailyTimesheet (EmployeeId, WorkDate, WorkdayValue) VALUES ({W1}, {T.AddDays(-6)}, 1.6)"));
        (await act.Should().ThrowAsync<Microsoft.Data.SqlClient.SqlException>()).Which.Message.Should().Contain("CHECK");
        await Same(before);
    }

    [Fact]
    public async Task IT_B11_170_Check_Rejected_Needs_Note()
    {
        var r1 = await R1();
        var before = await Snap();
        var act = () => Q(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE dbo.Request SET Status = 'REJECTED', DecisionNote = NULL WHERE RequestId = {r1.RequestId}"));
        (await act.Should().ThrowAsync<Microsoft.Data.SqlClient.SqlException>()).Which.Message.Should().Contain("CHECK");
        await Same(before);
    }
}
