using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;
using Xunit.Abstractions;

namespace Integration.Tests.Batch1;

/// <summary>IT_B1_213–220 — Delta DEV-ALL-222: <c>gradeCode</c> khi tạo công nhân từ RJ snapshot.</summary>
public sealed class B1DeltaTests(ITestOutputHelper output) : B1TestBase(output)
{
    private const int Att = 9001;

    /// <summary>SEED-RJ: snapshot 9001 chưa nhập, B3 đang dùng, B5 ngừng dùng.</summary>
    private async Task SeedRjAsync()
    {
        Db.RjEmployeeSnapshots.Add(new RjEmployeeSnapshot
        {
            AttendanceCode = Att, FullName = "Lê Văn Delta", RjEmployeeCode = "RJ9001", SyncedAt = S0.Rj2001.SyncedAt,
        });
        var b5 = await Db.GradeLevelCodes.SingleOrDefaultAsync(g => g.GradeCode == "B5");
        if (b5 is null) Db.GradeLevelCodes.Add(new GradeLevelCode { GradeCode = "B5", Status = GradeCodes.Inactive, CreatedAt = Clock.Now });
        else b5.Status = GradeCodes.Inactive;
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
    }

    private object Body(string? gradeCode) => new
        { AttendanceCode = Att, TeamId = S0.TSew02.TeamId, PayType = "PieceRate", StartDate = Clock.Today, GradeCode = gradeCode };

    private async Task<Api> ImportAsync(string? gradeCode, bool manager = false) =>
        await PostAsync((manager ? M : A) + "Employees/from-rj", await TokenAsync(manager ? S0.Mgr : S0.Adm), Body(gradeCode));

    private async Task<Employee?> ImportedAsync()
    {
        await using var db = NewDb();
        return await db.Employees.AsNoTracking().Include(e => e.Role).SingleOrDefaultAsync(e => e.AttendanceCode == Att);
    }

    private async Task AssertImportedAsync(Api r, string? expectedGrade)
    {
        r.Code.Should().BeOneOf(new[] { 200, 201 }, r.ToString());
        B1Json.Int(r.Data, "employeeId").Should().NotBeNull();
        B1Json.Str(r.Data, "username").Should().NotBeNullOrWhiteSpace();
        B1Json.Str(r.Data, "temporaryPassword").Should().NotBeNullOrWhiteSpace();
        var e = await ImportedAsync();
        e.Should().NotBeNull();
        e!.CurrentGradeCode.Should().Be(expectedGrade);
        e.Role.RoleCode.Should().Be(RoleCodes.Worker);
        await using var db = NewDb();
        (await db.Accounts.AsNoTracking().CountAsync(a => a.EmployeeId == e.EmployeeId)).Should().Be(1);
    }

    private async Task AssertRejectedAsync(string gradeCode)
    {
        await SeedRjAsync();
        var token = await TokenAsync(S0.Adm);
        var before = await SnapshotAsync();

        var r = await PostAsync(A + "Employees/from-rj", token, Body(gradeCode));

        r.ShouldNotBeServerError();
        r.Code.Should().BeOneOf(new[] { 400, 404, 409 }, r.ToString());
        r.ErrorCode.Should().NotBeNullOrWhiteSpace();
        (await ImportedAsync()).Should().BeNull();
        await AssertDbUnchangedAsync(before);
    }

    [Fact]
    public async Task IT_B1_213_Admin_Imports_With_GradeCode()
    {
        await SeedRjAsync();
        await AssertImportedAsync(await ImportAsync("B3"), "B3");
    }

    [Fact]
    public async Task IT_B1_214_Admin_Imports_With_Null_GradeCode()
    {
        await SeedRjAsync();
        await AssertImportedAsync(await ImportAsync(null), null);
    }

    [Fact]
    public async Task IT_B1_215_Manager_Imports_With_GradeCode()
    {
        await SeedRjAsync();
        await AssertImportedAsync(await ImportAsync("B3", manager: true), "B3");
    }

    [Fact]
    public Task IT_B1_216_Unknown_GradeCode_Is_Rejected() => AssertRejectedAsync("ZZ9");

    [Fact]
    public Task IT_B1_217_Discontinued_GradeCode_Is_Rejected() => AssertRejectedAsync("B5");

    [Fact]
    public async Task IT_B1_218_Empty_GradeCode_Is_Null_Or_Rejected()
    {
        await SeedRjAsync();

        var r = await ImportAsync("");

        r.ShouldNotBeServerError();
        r.Code.Should().BeOneOf(new[] { 200, 201, 400 }, r.ToString());
        Note($"gradeCode rỗng -> {r.Code}");
        if (r.Code == 400) (await ImportedAsync()).Should().BeNull();
        else (await ImportedAsync())!.CurrentGradeCode.Should().BeNull("không được lưu chuỗi rỗng");
    }

    [Fact]
    public Task IT_B1_219_GradeCode_Longer_Than_Column_Is_Rejected() => AssertRejectedAsync("ABCDEF");

    [Fact]
    public async Task IT_B1_220_Lowercase_GradeCode_Is_Handled_Gracefully()
    {
        await SeedRjAsync();

        var r = await ImportAsync("b3");

        r.ShouldNotBeServerError();
        r.Code.Should().BeOneOf(new[] { 200, 201, 400 }, r.ToString());
        Note($"gradeCode chữ thường -> {r.Code}, lưu '{(await ImportedAsync())?.CurrentGradeCode}'");
        if (r.Code == 400) (await ImportedAsync()).Should().BeNull();
        else (await ImportedAsync())!.CurrentGradeCode.Should().BeEquivalentTo("B3");
    }
}
