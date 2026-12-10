using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace Integration.Tests.Seed;

public sealed class B11Context
{
    public Account W2 { get; set; } = null!;     // tổ TS, mã 1002
    public Account W3 { get; set; } = null!;     // tổ TS2, mã 1003 (S0.W2)
    public Account TlS2 { get; set; } = null!;
    public Account Ele { get; set; } = null!;
    public Account Qa { get; set; } = null!;
}

/// <summary>SEED-B11. Ngày 2026-12-08 ("hôm nay" trong đặc tả) = T của FixedClock.</summary>
public sealed partial class TestDataSeeder
{
    /// <param name="isolate">Chỉ true trong ambient transaction: dọn dữ liệu trùng khóa và đặt lại cấu hình (được Rollback).</param>
    public async Task<B11Context> SeedBatch11BaseAsync(S0Context s0, bool isolate, CancellationToken ct = default)
    {
        var hash = _hasher.Hash(S0Context.Password);
        if (isolate)
        {
            await _db.Database.ExecuteSqlRawAsync("""
                IF EXISTS (SELECT 1 FROM dbo.AttendanceLog WHERE WorkDate >= '2026-11-01' AND (AttendanceCode IN (1001,1002,1003,9999,-5) OR SourceRecordId BETWEEN 5000 AND 5999))
                    DELETE FROM dbo.AttendanceLog WHERE WorkDate >= '2026-11-01' AND (AttendanceCode IN (1001,1002,1003,9999,-5) OR SourceRecordId BETWEEN 5000 AND 5999);
                IF EXISTS (SELECT 1 FROM dbo.RjEmployeeSnapshot) DELETE FROM dbo.RjEmployeeSnapshot;
                UPDATE dbo.AttendanceSyncSession SET LastSourceRecordId = NULL WHERE LastSourceRecordId IS NOT NULL;
                """, ct);
        }

        var w3 = await _db.Employees.SingleAsync(x => x.EmployeeId == s0.W2.EmployeeId, ct);
        w3.AttendanceCode = 1003;
        await _db.SaveChangesAsync(ct);

        var k = new B11Context
        {
            W3 = s0.W2,
            W2 = await S0PersonAsync("w_s2", "S0-B11-W2", "Công Nhân May Hai", RoleCodes.Worker, PayTypes.PieceRate, s0.TSew01.TeamId, 1002, hash, ct),
            TlS2 = await S0PersonAsync("tl_s2", "S0-B11-TLS2", "Tổ Trưởng May Hai", RoleCodes.TeamLeader, PayTypes.Monthly, s0.TSew02.TeamId, null, hash, ct),
            Ele = await S0PersonAsync("ele_s1", "S0-B11-ELE", "Thợ Điện Một", RoleCodes.Electrician, PayTypes.Monthly, null, null, hash, ct),
            Qa = await S0PersonAsync("qa_s1", "S0-B11-QA", "Kiểm Hàng Một", RoleCodes.QaQc, PayTypes.Monthly, null, null, hash, ct),
        };

        if (!isolate) return k;

        foreach (var e in _db.ChangeTracker.Entries<RjEmployeeSnapshot>().ToList()) e.State = EntityState.Detached;
        foreach (var (code, name) in new[] { (1001, "Công Nhân Một"), (1002, "Công Nhân May Hai"), (1003, "Công Nhân Hai"), (9001, "Chưa Gán Mã") })
            _db.RjEmployeeSnapshots.Add(new RjEmployeeSnapshot { AttendanceCode = code, FullName = name, SyncedAt = _now.AddDays(-5) });
        await _db.SaveChangesAsync(ct);
        await SetSetting11Async("MEAL_CUTOFF_TIME", "08:30", ct);
        await SetSetting11Async("MEAL_REMINDER_TIME", "08:15", ct);
        await UpsertPeriodAsync8("2026-10", "LOCKED", ct);
        await UpsertPeriodAsync8("2026-11", "OPEN", ct);
        return k;
    }

    /// <summary>Tổ trưởng chưa được gán tổ (tiền đề của IT_B11_065/096).</summary>
    public Task<Account> TeamlessLeader11Async(CancellationToken ct = default) =>
        S0PersonAsync("tl_nt", "S0-B11-TLNT", "Tổ Trưởng Không Tổ", RoleCodes.TeamLeader, PayTypes.Monthly, null, null, _hasher.Hash(S0Context.Password), ct);

    public async Task SetSetting11Async(string key, string value, CancellationToken ct = default)
    {
        var row = await _db.SystemSettings.FirstOrDefaultAsync(x => x.SettingKey == key, ct);
        if (row is null) _db.SystemSettings.Add(row = new SystemSetting { SettingKey = key, SettingValue = value });
        row.SettingValue = value;
        row.UpdatedAt = _now.AddDays(-30);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<Request> Request11Async(string type, string status, int createdBy, int? teamId = null, string? handlerRole = null, int? handlerTeamId = null,
        int? defectRecordId = null, CancellationToken ct = default)
    {
        var decided = status is "APPROVED" or "REJECTED" or "COMPLETED" or "NOT_COMPLETED";
        var r = new Request
        {
            RequestCode = Rnd("DX-B11-"), RequestTypeCode = type, Status = status, CreatedBy = createdBy, CreatedByTeamId = teamId, Title = "Đơn B11", Content = "Nội dung B11",
            HandlerRoleCode = handlerRole, HandlerTeamId = handlerTeamId, DefectRecordId = defectRecordId, CreatedAt = _now,
            DecidedAt = decided ? _now : null, DecisionNote = status == "REJECTED" ? "Từ chối" : null,
            CompletedAt = status is "COMPLETED" or "NOT_COMPLETED" ? _now : null, ResultNote = status == "NOT_COMPLETED" ? "Chưa xong" : null,
        };
        _db.Requests.Add(r);
        await _db.SaveChangesAsync(ct);
        return r;
    }

    public async Task<DailyTimesheet> Timesheet11Async(int employeeId, DateOnly date, bool missing = false, CancellationToken ct = default)
    {
        var t = new DailyTimesheet
        {
            EmployeeId = employeeId, WorkDate = date, CheckIn = date.ToDateTime(new TimeOnly(7, 30)), CheckOut = missing ? null : date.ToDateTime(new TimeOnly(16, 30)),
            WorkedHours = missing ? 0 : 8, WorkdayValue = missing ? 0 : 1, IsMissingPunch = missing, UpdatedAt = _now,
        };
        _db.DailyTimesheets.Add(t);
        await _db.SaveChangesAsync(ct);
        return t;
    }
}
