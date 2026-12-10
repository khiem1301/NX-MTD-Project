using Microsoft.EntityFrameworkCore;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace Integration.Tests.Seed;

public sealed record B12Order(CustomerOrder O, OrderLine Line);

/// <summary>SEED-B12: đơn đã giao, bảng lương. Ngày 2026-12-08 trong đặc tả = T; "tháng hiện tại" = tháng của T.</summary>
public sealed partial class TestDataSeeder
{
    public async Task<B12Order> Order12Async(B2Context b, string status = "DELIVERED", CancellationToken ct = default)
    {
        var o = new CustomerOrder
        {
            OrderCode = Rnd("DH-B12-"), CustomerId = b.Cu1.CustomerId, ReceivedDate = _t.AddDays(-60), DueDate = _t.AddDays(-5), Status = status,
            MaterialStatus = OrderMaterialStatuses.Partial, DeliveryAddress = "KCN B12", CreatedAt = _now,
        };
        _db.CustomerOrders.Add(o);
        await _db.SaveChangesAsync(ct);
        var line = new OrderLine { OrderId = o.OrderId, ProductId = b.Pr1.ProductId, ProductVariantId = b.Pr1VarM.ProductVariantId, OrderedQty = 400, CmtUnitPrice = 25_000m };
        _db.OrderLines.Add(line);
        await _db.SaveChangesAsync(ct);
        return new B12Order(o, line);
    }

    public async Task<Payroll> Payroll12Async(int periodId, string status, CancellationToken ct, params (int EmployeeId, decimal NetPay)[] slips)
    {
        var p = new Payroll
        {
            PeriodId = periodId, Status = status, SubmittedAt = status is "PENDING_APPROVAL" or "APPROVED" or "REJECTED" ? _now : null,
            ApprovedAt = status == "APPROVED" ? _now : null, RejectReason = status == "REJECTED" ? "Sai số" : null,
        };
        _db.Payrolls.Add(p);
        await _db.SaveChangesAsync(ct);
        foreach (var (employee, net) in slips)
        {
            var s = new Payslip { PayrollId = p.PayrollId, EmployeeId = employee, WorkDays = 22, TotalAdditions = net, NetPay = net };
            _db.Payslips.Add(s);
            await _db.SaveChangesAsync(ct);
            _db.PayslipItems.Add(new PayslipItem { PayslipId = s.PayslipId, ItemGroup = "ADDITION", ItemName = "Thưởng PL", Amount = net, SortOrder = 1 });
        }

        await _db.SaveChangesAsync(ct);
        return p;
    }

    /// <summary>Công đoạn của PR1 + đơn giá đã duyệt (cho lương tạm tính).</summary>
    public async Task<(int OperationId, int PieceRateId)> Operation12Async(B2Context b, CancellationToken ct = default)
    {
        var op = await InsertOpAsync(b.Pr1.ProductId, Rnd("CD-"), 1, true, OperationStatuses.Active, null, ct);
        var rate = new PieceRate
        {
            OperationId = op.OperationId, Rate = 1_000m, EffectiveDate = _t.AddDays(-60), Status = PieceRateStatuses.Approved,
            SubmittedAt = _now.AddDays(-61), ApprovedAt = _now.AddDays(-60),
        };
        _db.PieceRates.Add(rate);
        await _db.SaveChangesAsync(ct);
        return (op.OperationId, rate.PieceRateId);
    }
}
