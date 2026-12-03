using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>Đơn giá cần có của một công đoạn trong bảng giá mã hàng (công đoạn mới chưa có OperationId lúc lập kế hoạch).</summary>
public sealed record RateTarget(Operation Operation, decimal Rate);

public sealed record RateWriteResult(int Created, int Updated);

/// <summary>
/// DEV-ALL-215: bảng giá của mã hàng = mọi PieceRate của mã hàng cùng một ngày hiệu lực. Đặt giá, gửi duyệt, duyệt đều theo cả
/// bảng. Dùng chung cho màn đặt giá mã hàng và nhập công đoạn từ Excel.
/// </summary>
public static class ProductRateRules
{
    /// <summary>Đơn giá của các công đoạn đang dùng của mã hàng (bản của công đoạn đã ngừng không chặn bảng giá mới).</summary>
    public static Task<List<PieceRate>> LoadAsync(IUnitOfWork uow, int productId, CancellationToken ct) =>
        uow.Repository<PieceRate>().Query()
            .Where(r => r.Operation.ProductId == productId && r.Operation.Status == OperationStatuses.Active)
            .ToListAsync(ct);

    /// <summary>True khi mọi công đoạn đã có đúng giá này: ở bản chưa bị từ chối cùng ngày, hoặc ở đơn giá đang áp dụng.</summary>
    public static bool IsUnchanged(IReadOnlyCollection<RateTarget> targets, IReadOnlyCollection<PieceRate> rates, DateOnly date)
    {
        var byOperation = rates.ToLookup(r => r.OperationId);
        return targets.All(t =>
        {
            var own = byOperation[t.Operation.OperationId];
            var sameDate = own.FirstOrDefault(r => r.EffectiveDate == date);
            if (sameDate is not null) return sameDate.Status != PieceRateStatuses.Rejected && sameDate.Rate == t.Rate;
            var current = own.Where(r => r.Status == PieceRateStatuses.Approved && r.EffectiveDate <= date)
                .OrderByDescending(r => r.EffectiveDate).FirstOrDefault();
            return current?.Rate == t.Rate;
        });
    }

    /// <summary>Lý do không đặt được giá mới: còn bảng chờ duyệt, hoặc ngày đã có giá được duyệt (không sửa được). Null = đặt được.</summary>
    public static (string Code, string Message)? Conflict(IReadOnlyCollection<PieceRate> rates, DateOnly date)
    {
        var pending = rates.FirstOrDefault(r => r.Status == PieceRateStatuses.PendingApproval);
        if (pending is not null)
            return (ErrorCodes.ProductRatePending, string.Format(Messages.ProductRatePending, pending.EffectiveDate));
        return rates.Any(r => r.EffectiveDate == date && r.Status == PieceRateStatuses.Approved)
            ? (ErrorCodes.ProductRateDateApproved, string.Format(Messages.ProductRateDateApproved, date))
            : null;
    }

    public static bool HasDraft(IReadOnlyCollection<RateTarget> targets, IReadOnlyCollection<PieceRate> rates, DateOnly date) =>
        targets.Any(t => rates.Any(r => r.OperationId == t.Operation.OperationId && r.EffectiveDate == date
            && r.Status == PieceRateStatuses.Draft));

    /// <summary>
    /// Ghi bảng giá: bản Nháp / bị từ chối cùng ngày được cập nhật; <paramref name="createMissing"/> thì thêm bản mới cho công đoạn
    /// chưa có bản ngày đó, để bảng giá đủ mọi công đoạn. Gọi trong giao dịch, sau khi công đoạn mới đã có OperationId.
    /// </summary>
    public static async Task<RateWriteResult> WriteAsync(IUnitOfWork uow, IAuditLogService audit,
        IReadOnlyCollection<RateTarget> targets, IReadOnlyCollection<PieceRate> rates, DateOnly date, bool createMissing,
        DateTime? submittedAt)
    {
        var status = submittedAt is null ? PieceRateStatuses.Draft : PieceRateStatuses.PendingApproval;
        var created = new List<PieceRate>();
        var updated = new List<(PieceRate Rate, object Before)>();
        foreach (var (operation, amount) in targets)
        {
            var sameDate = rates.FirstOrDefault(r => r.OperationId == operation.OperationId && r.EffectiveDate == date);
            if (sameDate is null)
            {
                if (createMissing)
                    created.Add(new PieceRate { OperationId = operation.OperationId, Rate = amount, EffectiveDate = date,
                        Status = status, SubmittedAt = submittedAt });
            }
            else if (PieceRateStatuses.Editable.Contains(sameDate.Status))
            {
                updated.Add((sameDate, Snapshot(sameDate)));
                (sameDate.Rate, sameDate.Status, sameDate.DecisionNote, sameDate.SubmittedAt) = (amount, status, null, submittedAt);
            }
        }
        if (created.Count > 0) await uow.Repository<PieceRate>().AddRangeAsync(created);
        await uow.SaveChangesAsync();   // lấy PieceRateId để ghi nhật ký
        foreach (var rate in created)
            audit.Add(new AuditEntry(nameof(PieceRate), rate.PieceRateId, AuditActions.Insert, null, Snapshot(rate)));
        foreach (var (rate, before) in updated)
            audit.Add(new AuditEntry(nameof(PieceRate), rate.PieceRateId, AuditActions.Update, before, Snapshot(rate)));
        return new RateWriteResult(created.Count, updated.Count);
    }

    private static object Snapshot(PieceRate r) => new { r.OperationId, r.Rate, r.EffectiveDate, r.Status };
}
