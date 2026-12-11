using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace Integration.Tests.Seed;

public sealed class B9Context
{
    public CustomerOrder O1 { get; set; } = null!;
    public CustomerOrder O2 { get; set; } = null!;
    public CustomerOrder O3 { get; set; } = null!;
    public OrderLine Ol1 { get; set; } = null!;
    public OrderLine Ol2 { get; set; } = null!;
    public OrderLine Ol3 { get; set; } = null!;
    public Operation Op1 { get; set; } = null!;
    public Operation Op2 { get; set; } = null!;
    public Operation Op3 { get; set; } = null!;
    public Operation Op4 { get; set; } = null!;
    public PieceRate Pr1 { get; set; } = null!;
    public PieceRate Pr2 { get; set; } = null!;
    public Account DepS { get; set; } = null!;
    public Account W2 { get; set; } = null!;
    public Account Qa { get; set; } = null!;
    public Account Qa2 { get; set; } = null!;
    public Account TlS2 { get; set; } = null!;
}

/// <summary>SEED-B9: tổ may TS (T_SEW01) → OrderLineTeam → phiếu cấp BTP đã nhận 100 bộ; công đoạn + đơn giá đã duyệt.</summary>
public sealed partial class TestDataSeeder
{
    public async Task<B9Context> SeedBatch9BaseAsync(B2Context b, S0Context s0, bool periods = true, CancellationToken ct = default)
    {
        var k = new B9Context { DepS = s0.Td1 };
        var hash = _hasher.Hash(S0Context.Password);
        k.W2 = await S0PersonAsync("w_s2", "S0-B9-W2", "Công Nhân May Hai", RoleCodes.Worker, PayTypes.PieceRate, s0.TSew01.TeamId, null, hash, ct);
        k.Qa = await S0PersonAsync("qa_s1", "S0-B9-QA1", "Kiểm Hàng Một", RoleCodes.QaQc, PayTypes.Monthly, s0.TSew01.TeamId, null, hash, ct);
        k.Qa2 = await S0PersonAsync("qa_s2", "S0-B9-QA2", "Kiểm Hàng Hai", RoleCodes.QaQc, PayTypes.Monthly, s0.TSew02.TeamId, null, hash, ct);
        k.TlS2 = await S0PersonAsync("tl_s2", "S0-B9-TLS2", "Tổ Trưởng May Hai", RoleCodes.TeamLeader, PayTypes.Monthly, s0.TSew02.TeamId, null, hash, ct);

        async Task<(CustomerOrder, OrderLine)> OrderAsync(string tag)
        {
            var o = new CustomerOrder
            {
                OrderCode = Rnd($"DH-{tag}-"), CustomerId = b.Cu1.CustomerId, ReceivedDate = _t.AddDays(-40), DueDate = _t.AddDays(30),
                Status = OrderStatuses.InProduction, MaterialStatus = OrderMaterialStatuses.Partial, DeliveryAddress = "KCN B9", CreatedAt = _now,
            };
            _db.CustomerOrders.Add(o);
            await _db.SaveChangesAsync(ct);
            var l = new OrderLine { OrderId = o.OrderId, ProductVariantId = b.Pr1VarM.ProductVariantId, ProductId = b.Pr1.ProductId, OrderedQty = 1000, CmtUnitPrice = 25_000m };
            _db.OrderLines.Add(l);
            await _db.SaveChangesAsync(ct);
            return (o, l);
        }

        (k.O1, k.Ol1) = await OrderAsync("B9-1");
        (k.O2, k.Ol2) = await OrderAsync("B9-2");
        (k.O3, k.Ol3) = await OrderAsync("B9-3");
        _db.OrderLineTeams.AddRange(
            new OrderLineTeam { OrderLineId = k.Ol1.OrderLineId, SewingTeamId = s0.TSew01.TeamId, AssignedAt = _now },
            new OrderLineTeam { OrderLineId = k.Ol1.OrderLineId, SewingTeamId = s0.TSew02.TeamId, AssignedAt = _now },
            new OrderLineTeam { OrderLineId = k.Ol2.OrderLineId, SewingTeamId = s0.TSew01.TeamId, AssignedAt = _now });

        k.Op1 = await InsertOpAsync(b.Pr1.ProductId, Rnd("CD-"), 1, false, OperationStatuses.Active, null, ct);
        k.Op4 = await InsertOpAsync(b.Pr1.ProductId, Rnd("CD-"), 2, false, OperationStatuses.Active, null, ct);
        k.Op2 = await InsertOpAsync(b.Pr1.ProductId, Rnd("CD-"), 3, true, OperationStatuses.Active, null, ct);
        k.Op3 = await InsertOpAsync(b.Pr2.ProductId, Rnd("CD-"), 1, true, OperationStatuses.Active, null, ct);

        PieceRate Rate(Operation o) => new() { OperationId = o.OperationId, Rate = 1_000m, EffectiveDate = _t.AddDays(-60), Status = PieceRateStatuses.Approved, SubmittedAt = _now.AddDays(-61), ApprovedAt = _now.AddDays(-60) };
        k.Pr1 = Rate(k.Op1);
        k.Pr2 = Rate(k.Op2);
        _db.PieceRates.AddRange(k.Pr1, k.Pr2);
        await _db.SaveChangesAsync(ct);

        foreach (var team in new[] { (s0.TSew01, s0.Tl1), (s0.TSew02, k.TlS2) })
        {
            var issue = new MaterialIssue
            {
                IssueCode = Rnd("PC-B9-"), WarehouseType = WarehouseTypes.SemiFinished, OrderId = k.O1.OrderId, ReceivingTeamId = team.Item1.TeamId, IssueDate = _t.AddDays(-2),
                IssuedBy = s0.Wh.EmployeeId, Status = IssueStatuses.Received, ReceivedBy = team.Item2.EmployeeId, ReceivedAt = _now.AddDays(-2), CreatedAt = _now.AddDays(-2),
            };
            _db.MaterialIssues.Add(issue);
            await _db.SaveChangesAsync(ct);
            _db.MaterialIssueLines.Add(new MaterialIssueLine { MaterialIssueId = issue.MaterialIssueId, OrderLineId = k.Ol1.OrderLineId, IssuedQty = 100m, ConfirmedQty = 100m });
        }

        foreach (var worker in new[] { s0.W1, k.W2 })
            _db.DailyTimesheets.Add(new DailyTimesheet
            {
                EmployeeId = worker.EmployeeId, WorkDate = _t, CheckIn = _t.ToDateTime(new TimeOnly(7, 30)), WorkedHours = 8, WorkdayValue = 1,
                Source = TimesheetSource.Fingerprint, UpdatedAt = _now,
            });
        await _db.SaveChangesAsync(ct);

        if (periods)
        {
            await UpsertPeriodAsync8("2026-10", "LOCKED", ct);
            await UpsertPeriodAsync8("2026-11", "OPEN", ct);
        }

        return k;
    }

    public async Task<AccountingPeriod> UpsertPeriodAsync8(string month, string status, CancellationToken ct = default)
    {
        var p = await _db.AccountingPeriods.FirstOrDefaultAsync(x => x.PeriodMonth == month, ct);
        if (p is null)
        {
            var start = DateOnly.ParseExact(month + "-01", "yyyy-MM-dd");
            p = new AccountingPeriod { PeriodMonth = month, StartDate = start, EndDate = start.AddMonths(1).AddDays(-1), Status = status };
            _db.AccountingPeriods.Add(p);
        }

        p.Status = status;
        p.LockedAt = status == "LOCKED" ? _now : null;
        await _db.SaveChangesAsync(ct);
        return p;
    }
}
