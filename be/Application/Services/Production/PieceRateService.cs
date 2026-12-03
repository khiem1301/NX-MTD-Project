using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// KI-01 (UC25, UC26): đọc đơn giá công đoạn (lịch sử, đơn giá hiệu lực khóa vào sản lượng, GBR-11). DEV-ALL-215: đặt giá,
/// gửi duyệt và duyệt làm theo cả mã hàng ở <see cref="ProductRateService"/>.
/// </summary>
public sealed class PieceRateService : IPieceRateService
{
    private readonly IUnitOfWork _uow;

    public PieceRateService(IUnitOfWork uow) => _uow = uow;

    private IQueryable<PieceRate> Rates => _uow.Repository<PieceRate>().Query();

    public async Task<Result<PagedResult<PieceRateDto>>> ListAsync(PieceRateQuery query, CancellationToken ct, bool includeDraft = true)
    {
        var status = string.IsNullOrWhiteSpace(query.Status) ? null : CodeText.ToCode(query.Status);
        var keyword = query.Keyword?.Trim();

        var page = await Rates.AsNoTracking()
            .Where(r => query.OperationId == null || r.OperationId == query.OperationId)
            .Where(r => query.ProductId == null || r.Operation.ProductId == query.ProductId)
            .Where(r => status == null || r.Status == status)
            .Where(r => includeDraft || r.Status != PieceRateStatuses.Draft)
            .Where(r => string.IsNullOrEmpty(keyword) || r.Operation.OperationCode.Contains(keyword)
                || r.Operation.OperationName.Contains(keyword) || r.Operation.Product.ProductCode.Contains(keyword))
            .OrderByDescending(r => r.PieceRateId)
            .ToPagedAsync(r => new PieceRateDto(r.PieceRateId, r.OperationId, r.Operation.OperationCode,
                r.Operation.OperationName, r.Operation.ProductId, r.Operation.Product.ProductCode, r.Rate,
                r.EffectiveDate, r.Status, r.SubmittedAt, r.ApprovedAt,
                r.Status == PieceRateStatuses.Approved ? r.DecisionNote : null,
                r.Status == PieceRateStatuses.Rejected ? r.DecisionNote : null), query, ct);

        return Result<PagedResult<PieceRateDto>>.Success(
            page with { Items = page.Items.Select(i => i with { Status = CodeText.ToPascal(i.Status) }).ToList() });
    }

    public async Task<EffectivePieceRate?> FindEffectiveAsync(int operationId, DateOnly date, CancellationToken ct)
    {
        var rate = await Rates.AsNoTracking()
            .Where(r => r.OperationId == operationId && r.Status == PieceRateStatuses.Approved && r.EffectiveDate <= date)
            .OrderByDescending(r => r.EffectiveDate)
            .Select(r => new EffectivePieceRate(r.PieceRateId, r.Rate))
            .FirstOrDefaultAsync(ct);
        return rate;
    }

    public async Task<IReadOnlyDictionary<int, EffectivePieceRate>> FindEffectiveManyAsync(IReadOnlyCollection<int> operationIds,
        DateOnly date, CancellationToken ct)
    {
        var ids = operationIds.Distinct().ToArray();
        if (ids.Length == 0) return new Dictionary<int, EffectivePieceRate>();
        var rates = await Rates.AsNoTracking()
            .Where(r => ids.Contains(r.OperationId) && r.Status == PieceRateStatuses.Approved && r.EffectiveDate <= date)
            .Select(r => new { r.OperationId, r.EffectiveDate, r.PieceRateId, r.Rate })
            .ToListAsync(ct);
        return rates.GroupBy(r => r.OperationId).ToDictionary(g => g.Key, g =>
        {
            var top = g.OrderByDescending(r => r.EffectiveDate).ThenByDescending(r => r.PieceRateId).First();
            return new EffectivePieceRate(top.PieceRateId, top.Rate);
        });
    }
}
