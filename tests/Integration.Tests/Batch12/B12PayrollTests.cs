using ClosedXML.Excel;
using FluentAssertions;
using Integration.Tests.Batch1;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;
using static Integration.Tests.Batch12.B12Url;

namespace Integration.Tests.Batch12;

/// <summary>IT_B12_043–063, 065, 066 — kế toán: xem, xuất, nhập bảng lương.</summary>
public sealed class B12PayrollImportTests(ITestOutputHelper output) : B12TestBase(output)
{
    [Fact]
    public async Task IT_B12_043_No_Payroll_Yet()
    {
        var before = await Snap();
        var r = await Get("acc", $"{Pr}?periodMonth={M11}");
        Expect(r, "200", "404");
        if (r.Code == 200)
            r.Data.ValueKind.Should().BeOneOf([System.Text.Json.JsonValueKind.Null, System.Text.Json.JsonValueKind.Undefined, System.Text.Json.JsonValueKind.Array], r.ToString());
        await Same(before);
    }

    [Fact]
    public async Task IT_B12_044_Export()
    {
        await Seeder.Timesheet11Async(W1, T.AddDays(-3));
        await Seeder.Timesheet11Async(W2, T.AddDays(-3));
        await Seeder.UpsertPeriodAsync8(M11, "OPEN");
        var before = await Snap();
        var (res, _) = await SendAsAsync("acc", G, $"{Pr}/export?periodMonth={M11}", null);
        ((int)res.StatusCode).Should().Be(200);
        res.Content.Headers.ContentType!.MediaType.Should().Contain("spreadsheetml");
        var rows = await Q(db => db.VwPayrollExportData.AsNoTracking().Where(x => x.PeriodMonth == M11).ToListAsync());
        using var wb = new XLWorkbook(new MemoryStream(await res.Content.ReadAsByteArrayAsync()));
        var cells = wb.Worksheets.First().CellsUsed().Select(c => c.Value.ToString()).ToList();
        rows.Should().NotBeEmpty();
        cells.Count(c => rows.Any(r => r.EmployeeCode == c)).Should().Be(rows.Count, "mỗi dòng của view là một dòng trong file");
        await Same(before);
    }

    [Fact]
    public Task IT_B12_045_Export_Bad_Month() => Deny("acc", G, $"{Pr}/export?periodMonth=2026-13", null, 400);

    [Fact]
    public async Task IT_B12_046_Preview()
    {
        var before = await Snap();
        var r = Ok(await ImportPayroll(B12Files.PayrollOk(), null, path: "/import/preview"));
        r.Data.GetProperty("rows").EnumerateArray().Select(e => JStr(e, "rowStatus")).Should().Equal(["Valid", "Valid"], r.ToString());
        await Same(before);
    }

    private async Task BadFile(Api r, B11SnapHolder holder, params int[] codes)
    {
        ItSqlGraceful(r, codes);
        // File đúng đuôi nhưng hỏng nội dung đi tới bộ đọc bảng lương: mã riêng PAYROLL_EXCEL_INVALID.
        if (r.Code == 400) r.ErrorCode.Should().BeOneOf(["ImportFileInvalid", "IMPORT_FILE_INVALID", "PAYROLL_EXCEL_INVALID"], r.ToString());
        await Same(holder.Before);
    }

    private sealed record B11SnapHolder(Integration.Tests.Infrastructure.ItSnap Before);

    private static void ItSqlGraceful(Api r, int[] codes) => Integration.Tests.Infrastructure.ItSql.Graceful(r, codes);

    [Theory]
    [InlineData("IT_B12_047", null, "luong.xlsx")]
    [InlineData("IT_B12_048", "", "luong.xlsx")]
    [InlineData("IT_B12_049", "1001;5000000", "luong.csv")]
    [InlineData("IT_B12_052", "%PDF-1.7 không phải excel", "luong.xlsx")]
    public async Task Preview_Bad_File(string caseId, string? text, string name)
    {
        _ = caseId;
        var holder = new B11SnapHolder(await Snap());
        await BadFile(await ImportPayroll(text is null ? null : System.Text.Encoding.UTF8.GetBytes(text), null, name, "/import/preview"), holder, 400);
    }

    [Fact]
    public async Task IT_B12_050_Too_Large()
    {
        var holder = new B11SnapHolder(await Snap());
        await BadFile(await ImportPayroll(B12Files.Pad(B12Files.PayrollOk(), 10 * 1024 * 1024 + 1), null, path: "/import/preview"), holder, 400, 413);
    }

    [Fact]
    public async Task IT_B12_051_Exactly_10MB()
    {
        var before = await Snap();
        Ok(await ImportPayroll(B12Files.Pad(B12Files.PayrollOk(), 10 * 1024 * 1024), null, path: "/import/preview"));
        await Same(before);
    }

    [Fact]
    public async Task IT_B12_053_Import()
    {
        Ok(await ImportPayroll(B12Files.PayrollOk()));
        var period = await Period(M11);
        (period!.StartDate, period.EndDate, period.Status).Should().Be((new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), "OPEN"));
        var payroll = (await Payrolls(M11)).Should().ContainSingle().Subject;
        payroll.Status.Should().Be("DRAFT");
        var slips = await SlipsOf(payroll.PayrollId);
        slips.Select(s => (s.EmployeeId, s.NetPay)).Should().BeEquivalentTo(new[] { (W1, 5_000_000m), (W2, 4_000_000m) });
        slips.SelectMany(s => s.PayslipItems).Select(i => i.ItemGroup).Distinct().Should().BeSubsetOf(["ADDITION", "DEDUCTION", "INSURANCE", "INFO"]).And.NotBeEmpty();
        var file = (await Files("PAYROLL", payroll.PayrollId)).Should().ContainSingle().Subject;
        (file.Purpose, file.IsCurrent).Should().Be(("IMPORT_FILE", true));
        file.FileUrl.Should().NotBeNullOrEmpty();
    }

    private async Task Rollbacks(byte[] file, params string[] oneOf)
    {
        var before = await Snap();
        Expect(await ImportPayroll(file), oneOf);
        await Same(before);
    }

    /// <summary>Chỉ các dòng hợp lệ được nhập: 200 và đúng số phiếu lương.</summary>
    private async Task ImportsValidOnly(byte[] file, int payslips)
    {
        var r = Ok(await ImportPayroll(file));
        var id = r.Data.GetProperty("payrollId").GetInt32();
        (await Q(db => db.Payslips.CountAsync(x => x.PayrollId == id))).Should().Be(payslips);
    }

    [Fact]
    public Task IT_B12_054_Unknown_Employee() =>
        ImportsValidOnly(B12Files.Payroll("WES SHORT", (1001, "Công Nhân Một", 1, 5_000_000), (9999, "Người Lạ", 1, 1)), 1);

    [Fact]
    public Task IT_B12_055_Duplicate_Employee() =>
        ImportsValidOnly(B12Files.Payroll("WES SHORT", (1001, "Công Nhân Một", 1, 5_000_000), (1001, "Công Nhân Một", 1, 1)), 1);

    [Fact]
    public Task IT_B12_056_Text_In_Money_Cell() => ImportsValidOnly(B12Files.Payroll("WES SHORT",
        (1001, "Một", 1, 1), (1002, "Hai", 1, 1), (1005, "Ba", "abc", 1), (1004, "Bốn", 1, 1), (1101, "Năm", 1, 1)), 4);

    [Fact]
    public Task IT_B12_057_Money_Overflow() => Rollbacks(B12Files.Payroll("WES SHORT", (1001, "Một", 1e17, 5_000_000)), "400");

    [Fact]
    public Task IT_B12_058_ItemName_Too_Long() => Rollbacks(B12Files.Payroll(Str(101), (1001, "Một", 1, 5_000_000)), "400");

    [Fact]
    public async Task IT_B12_059_Reimport()
    {
        Ok(await ImportPayroll(B12Files.PayrollOk()));
        var id = (await Payrolls(M11)).Single().PayrollId;
        var oldSlips = (await SlipsOf(id)).Select(s => s.PayslipId).ToList();
        Ok(await ImportPayroll(B12Files.PayrollOk(6_000_000)));
        (await Payrolls(M11)).Should().ContainSingle().Which.PayrollId.Should().Be(id);
        var slips = await SlipsOf(id);
        slips.Should().HaveCount(2);
        slips.Select(s => s.PayslipId).Should().NotIntersectWith(oldSlips);
        slips.Single(s => s.EmployeeId == W1).NetPay.Should().Be(6_000_000m);
        // Đặc tả mới: nhập lại thì xóa file cũ, chỉ còn một file hiện hành.
        (await Files("PAYROLL", id)).Select(f => f.IsCurrent).Should().Equal(true);
    }

    [Fact]
    public async Task IT_B12_060_Reimport_Pending()
    {
        await Pr11Async("PENDING_APPROVAL");
        await Rollbacks(B12Files.PayrollOk(), "409");
    }

    [Fact]
    public async Task IT_B12_061_Locked_Month()
    {
        var before = await Snap();
        Expect(await ImportPayroll(B12Files.PayrollOk(), M10), "409");
        await Same(before);
    }

    [Theory]
    [InlineData("IT_B12_062", "2026/11")]
    [InlineData("IT_B12_063", null)]
    public async Task Import_Bad_Period(string caseId, string? month)
    {
        _ = caseId;
        var before = await Snap();
        Expect(await ImportPayroll(B12Files.PayrollOk(), month), "400");
        await Same(before);
    }

    [Fact]
    public async Task IT_B12_065_Download_File()
    {
        var content = B12Files.PayrollOk();
        Ok(await ImportPayroll(content));
        var id = (await Payrolls(M11)).Single().PayrollId;
        var before = await Snap();
        var (res, _) = await SendAsAsync("acc", G, $"{Pr}/{id}/file", null);
        ((int)res.StatusCode).Should().Be(200);
        (await res.Content.ReadAsByteArrayAsync()).Should().Equal(content);
        await Same(before);
    }

    [Fact]
    public async Task IT_B12_066_No_File()
    {
        var period = await Seeder.UpsertPeriodAsync8(M11, "OPEN");
        var p = await Seeder.Payroll12Async(period.PeriodId, "DRAFT", default, (W1, 1m));
        var r = await Deny("acc", G, $"{Pr}/{p.PayrollId}/file", null, 404);
        r.IsJson.Should().BeTrue(r.ToString());
    }
}

/// <summary>IT_B12_067–076, 079–102, 133, 134 — duyệt bảng lương, phiếu lương và lương tạm tính.</summary>
public sealed class B12PayrollApprovalTests(ITestOutputHelper output) : B12TestBase(output)
{
    private static string Act(int id, string action) => $"{AdPr}/{id}/{action}";

    [Fact]
    public async Task IT_B12_067_Submit()
    {
        var p = await Pr11Async();
        Ok(await Post("acc", $"{Pr}/{p.PayrollId}/submit"));
        var row = await PayrollRow(p.PayrollId);
        row.Status.Should().Be("PENDING_APPROVAL");
        row.SubmittedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task IT_B12_068_Submit_Twice()
    {
        var p = await Pr11Async("PENDING_APPROVAL");
        await Reject("acc", P, $"{Pr}/{p.PayrollId}/submit", null, "409");
    }

    [Fact]
    public async Task IT_B12_069_Withdraw()
    {
        var p = await Pr11Async("PENDING_APPROVAL");
        Ok(await Post("acc", $"{Pr}/{p.PayrollId}/withdraw"));
        (await PayrollRow(p.PayrollId)).Status.Should().Be("DRAFT");
    }

    [Fact]
    public Task IT_B12_070_Withdraw_Approved() => Reject("acc", P, $"{Pr}/{Pr10.PayrollId}/withdraw", null, "409");

    [Fact]
    public async Task IT_B12_071_Admin_List()
    {
        var p = await Pr11Async("PENDING_APPROVAL");
        var r = await Read("adm", $"{AdPr}?status=PendingApproval&page=1&pageSize=20");
        var row = r.Items().Single(e => JInt(e, "payrollId") == p.PayrollId);
        (JDec(row, "totalAmount"), B1Json.Bool(row, "hasImportedFile")).Should().Be(((decimal?)9_000_000m, (bool?)true));
    }

    [Fact]
    public async Task IT_B12_072_Admin_Detail()
    {
        var p = await Pr11Async("PENDING_APPROVAL");
        var r = await Read("adm", $"{AdPr}/{p.PayrollId}");
        var slips = r.Data.GetProperty("payslips").EnumerateArray().ToList();
        slips.Should().HaveCount(2);
        slips.Should().OnlyContain(s => s.GetProperty("items").GetArrayLength() == 1);
    }

    [Fact]
    public async Task IT_B12_073_PageSize_1000()
    {
        var before = await Snap();
        var r = await Get("adm", $"{AdPr}?pageSize=1000");
        Expect(r, "200", "400");
        if (r.Code == 200) r.Items().Count().Should().BeLessThanOrEqualTo(100);
        await Same(before);
    }

    [Fact]
    public async Task IT_B12_074_Approve()
    {
        var p = await Pr11Async("PENDING_APPROVAL");
        var audit = await LastAuditAsync();
        Ok(await Post("adm", Act(p.PayrollId, "approve")));
        var row = await PayrollRow(p.PayrollId);
        row.Status.Should().Be("APPROVED");
        row.ApprovedAt.Should().NotBeNull();
        var period = await Period(M11);
        period!.Status.Should().Be("LOCKED");
        period.LockedAt.Should().NotBeNull();
        (await AuditedAfter(audit)).Should().BeTrue();
    }

    [Fact]
    public async Task IT_B12_075_Adjust_In_Locked_Month()
    {
        var p = await Pr11Async("PENDING_APPROVAL");
        Ok(await Post("adm", Act(p.PayrollId, "approve")));
        await Reject("acc", P, "/api/v1/accountant/attendance/adjustments", new
        {
            employeeId = W1, workDate = new DateOnly(2026, 11, 20), adjustmentType = "FORGOT_PUNCH", reason = "Quên", checkIn = "07:58:00", checkOut = "17:00:00",
        }, "409:ATTENDANCE_PERIOD_LOCKED");
    }

    [Fact]
    public async Task IT_B12_076_Approve_Draft()
    {
        var p = await Pr11Async();
        await Reject("adm", P, Act(p.PayrollId, "approve"), null, "409");
        (await Period(M11))!.Status.Should().Be("OPEN");
    }

    [Fact]
    public async Task IT_B12_079_Reject()
    {
        var p = await Pr11Async("PENDING_APPROVAL");
        Ok(await Post("adm", Act(p.PayrollId, "reject"), new { reason = "Sai phụ cấp tổ 2" }));
        var row = await PayrollRow(p.PayrollId);
        (row.Status, row.RejectReason).Should().Be(("REJECTED", "Sai phụ cấp tổ 2"));
        (await Period(M11))!.Status.Should().Be("OPEN");
    }

    [Theory]
    [InlineData("IT_B12_080", 0, "409:COMMON_CONSTRAINT_VIOLATION")]
    [InlineData("IT_B12_082", 501, null)]
    public async Task Reject_Bad_Reason(string caseId, int length, string? alt)
    {
        _ = caseId;
        var p = await Pr11Async("PENDING_APPROVAL");
        await Reject("adm", P, Act(p.PayrollId, "reject"), new { reason = Str(length) }, alt is null ? ["400"] : ["400", alt]);
    }

    [Fact]
    public async Task IT_B12_081_Reject_Reason_500()
    {
        var p = await Pr11Async("PENDING_APPROVAL");
        Ok(await Post("adm", Act(p.PayrollId, "reject"), new { reason = Str(500) }));
        (await PayrollRow(p.PayrollId)).RejectReason.Should().HaveLength(500);
    }

    [Fact]
    public async Task IT_B12_083_Reimport_After_Reject()
    {
        var p = await Pr11Async("REJECTED");
        Ok(await ImportPayroll(B12Files.PayrollOk()));
        (await PayrollRow(p.PayrollId)).Status.Should().Be("DRAFT");
        Ok(await Post("acc", $"{Pr}/{p.PayrollId}/submit"));
        (await PayrollRow(p.PayrollId)).Status.Should().Be("PENDING_APPROVAL");
    }

    [Fact]
    public async Task IT_B12_084_Reopen()
    {
        var p = await Pr11Async("APPROVED");
        var audit = await LastAuditAsync();
        Ok(await Post("adm", Act(p.PayrollId, "reopen"), new { reason = "Bổ sung 2 công nhân" }));
        (await PayrollRow(p.PayrollId)).Status.Should().Be("DRAFT");
        (await Period(M11))!.Status.Should().Be("OPEN");
        var logs = await Q(db => db.AuditLogs.AsNoTracking().Where(x => x.AuditLogId > audit).ToListAsync());
        System.Text.Json.JsonSerializer.Serialize(logs, new System.Text.Json.JsonSerializerOptions { ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })
            .Should().Contain("UNLOCK").And.Contain("Bổ sung 2 công nhân");
        JStr(Ok(await Get("adm", $"{AdPr}/{p.PayrollId}")).Data, "reopenReason").Should().Be("Bổ sung 2 công nhân");
    }

    [Fact]
    public async Task IT_B12_085_Reopen_Without_Reason()
    {
        var p = await Pr11Async("APPROVED");
        await Reject("adm", P, Act(p.PayrollId, "reopen"), new { reason = "" }, "400");
    }

    [Fact]
    public async Task IT_B12_086_Reopen_Draft()
    {
        var p = await Pr11Async();
        await Reject("adm", P, Act(p.PayrollId, "reopen"), new { reason = "x" }, "409");
    }

    [Theory]
    [InlineData("IT_B12_087", "acc", "POST", "admin-approve")]
    [InlineData("IT_B12_088", "adm", "POST", "acc-submit")]
    [InlineData("IT_B12_089", "mgr", "GET", "admin-list")]
    public async Task Payroll_Rbac(string caseId, string who, string method, string target)
    {
        _ = caseId;
        var p = await Pr11Async("PENDING_APPROVAL");
        var url = target == "admin-approve" ? Act(p.PayrollId, "approve") : target == "acc-submit" ? $"{Pr}/{p.PayrollId}/submit" : AdPr;
        await Rbac(who, new HttpMethod(method), url, null, 403);
    }

    [Fact]
    public async Task IT_B12_090_My_Payslips()
    {
        await Pr11Async();
        var r = await Read("w1", Slips);
        var months = r.Items().Select(e => JStr(e, "periodMonth")).ToList();
        months.Should().Contain(M10).And.NotContain(M11);
    }

    [Fact]
    public async Task IT_B12_091_My_Payslip_Detail()
    {
        await Pr11Async();
        var r = await Read("w1", $"{Slips}/{M10}");
        JDec(r.Data, "netPay").Should().Be(3_000_000m);
        var items = r.Data.GetProperty("items").EnumerateArray().ToList();
        items.Should().ContainSingle();
        JDec(items[0], "amount").Should().Be(3_000_000m);
    }

    [Fact]
    public async Task IT_B12_092_Draft_Is_Hidden()
    {
        await Pr11Async();
        var r = await Deny("w1", G, $"{Slips}/{M11}", null, 404);
        r.Body.Should().NotContain("5000000");
    }

    [Theory]
    [InlineData("IT_B12_093", "2026-13")]
    [InlineData("IT_B12_094", "abc")]
    public Task Payslip_Bad_Month(string caseId, string month)
    {
        _ = caseId;
        return Deny("w1", G, $"{Slips}/{month}", null, 400, 404);
    }

    [Fact]
    public async Task IT_B12_095_No_Payslip_For_Me()
    {
        var r = await Deny("w2", G, $"{Slips}/{M10}", null, 404);
        r.Body.Should().NotContain("3000000");
    }

    [Fact]
    public async Task IT_B12_096_Admin_Has_None()
    {
        var r = await Read("adm", Slips);
        r.Items().Should().BeEmpty();
    }

    private async Task EstimatedSeedAsync()
    {
        var op = await Seeder.Operation12Async(B);
        // Trigger giao việc: tổ phải đã nhận đủ BTP của dòng đơn.
        var issue = new NX_MTD.Domain.Entities.MaterialIssue
        {
            IssueCode = $"PC-B12-{Guid.NewGuid():N}"[..20], WarehouseType = "SEMI_FINISHED", OrderId = O1.O.OrderId, ReceivingTeamId = TS, IssueDate = T.AddDays(-4),
            IssuedBy = S0.Wh.EmployeeId, Status = "RECEIVED", ReceivedBy = S0.Tl1.EmployeeId, ReceivedAt = Clock.Now.AddDays(-4), CreatedAt = Clock.Now.AddDays(-4),
        };
        Db.MaterialIssues.Add(issue);
        await Db.SaveChangesAsync();
        Db.MaterialIssueLines.Add(new NX_MTD.Domain.Entities.MaterialIssueLine { MaterialIssueId = issue.MaterialIssueId, OrderLineId = O1.Line.OrderLineId, IssuedQty = 100m, ConfirmedQty = 100m });
        await Db.SaveChangesAsync();
        foreach (var (worker, qty) in new[] { (W1, 20), (W2, 7) })
        {
            await Seeder.Timesheet11Async(worker, T.AddDays(-3));
            // Trigger sản lượng cần phiếu giao CONFIRMED đã có trước.
            Db.WorkAllocations.Add(new NX_MTD.Domain.Entities.WorkAllocation
            {
                WorkDate = T.AddDays(-3), MovementType = "HANDOVER", SewingTeamId = TS, WorkerId = worker, OrderLineId = O1.Line.OrderLineId, OperationId = op.OperationId,
                Quantity = 50, ConfirmedQty = 50, ConfirmMode = "LEADER", Status = "CONFIRMED", CreatedAt = Clock.Now.AddDays(-3), ConfirmedAt = Clock.Now.AddDays(-3),
            });
            await Db.SaveChangesAsync();
            Db.OutputRecords.Add(new NX_MTD.Domain.Entities.OutputRecord
            {
                WorkDate = T.AddDays(-3), ShiftCode = "MORNING", SewingTeamId = TS, WorkerId = worker, OperationId = op.OperationId, OrderLineId = O1.Line.OrderLineId,
                Quantity = qty, PieceRateId = op.PieceRateId, Status = "SAVED", EditDeadline = Clock.Now.AddDays(2), EnteredAt = Clock.Now,
            });
        }

        await Db.SaveChangesAsync();
    }

    private Task<decimal> ViewTotal(DateOnly from, DateOnly to) => Q(async db => await db.VwWorkerDailyEstimatedPays
        .Where(x => x.WorkerId == W1 && x.WorkDate >= from && x.WorkDate <= to).SumAsync(x => x.EstimatedPay) ?? 0m);

    [Theory]
    [InlineData("IT_B12_097", "")]
    [InlineData("IT_B12_101", "?employeeId={0}")]
    public async Task Estimated_Pay(string caseId, string query)
    {
        _ = caseId;
        await EstimatedSeedAsync();
        var first = new DateOnly(T.Year, T.Month, 1);
        var r = await Read("w1", Est + string.Format(query, W2));
        (JStr(r.Data, "from"), JStr(r.Data, "to")).Should().Be((Iso(first), Iso(T)));
        var expected = await ViewTotal(first, T);
        expected.Should().BeGreaterThan(0);
        JDec(r.Data, "totalEstimatedPay").Should().Be(expected);
        JInt(r.Data, "totalOutputQty").Should().Be(20);
    }

    [Fact]
    public async Task IT_B12_098_Inverted_Range()
    {
        await EstimatedSeedAsync();
        await Deny("w1", G, $"{Est}?from={Iso(T.AddDays(-3))}&to={Iso(T.AddDays(-7))}", null, 400);
    }

    [Fact]
    public async Task IT_B12_099_Day_Detail()
    {
        await EstimatedSeedAsync();
        var day = T.AddDays(-3);
        var r = await Read("w1", $"{Est}/days/{Iso(day)}");
        var outputs = r.Data.GetProperty("outputs").EnumerateArray().ToList();
        outputs.Sum(e => JInt(e, "quantity")).Should().Be(20);
        var view = await Q(db => db.VwWorkerDailyEstimatedPays.AsNoTracking().SingleAsync(x => x.WorkerId == W1 && x.WorkDate == day));
        outputs.Sum(e => JDec(e, "amount")).Should().Be(view.OutputAmount);
    }

    [Fact]
    public Task IT_B12_100_Invalid_Date() => Deny("w1", G, $"{Est}/days/2026-02-30", null, 400, 404);

    [Fact]
    public Task IT_B12_102_Anonymous() => Rbac("anonymous", G, Est, null, 401);

    [Fact]
    public async Task IT_B12_133_Unique_Period()
    {
        await Seeder.UpsertPeriodAsync8(M11, "OPEN");
        var before = await Snap();
        var act = () => Q(db => db.Database.ExecuteSqlRawAsync(
            "INSERT INTO dbo.AccountingPeriod (PeriodMonth, StartDate, EndDate, Status) VALUES ('2026-11', '2026-11-01', '2026-11-30', 'OPEN')"));
        (await act.Should().ThrowAsync<Microsoft.Data.SqlClient.SqlException>()).Which.Number.Should().BeOneOf(2601, 2627);
        await Same(before);
    }

    [Fact]
    public async Task IT_B12_134_Check_ApprovedAt()
    {
        var p = await Pr11Async();
        var before = await Snap();
        var act = () => Q(db => db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.Payroll SET Status = 'APPROVED', ApprovedAt = NULL WHERE PayrollId = {p.PayrollId}"));
        (await act.Should().ThrowAsync<Microsoft.Data.SqlClient.SqlException>()).Which.Message.Should().Contain("CHECK");
        await Same(before);
    }
}
