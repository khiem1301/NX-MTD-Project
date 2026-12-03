using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// DEV-ALL-215 (UC25, UC26): đơn giá đặt cho cả mã hàng. Kế toán nhập giá tổng, hệ thống chia cho mọi công đoạn may đang dùng
/// theo TGQĐ (Nháp) rồi gửi duyệt; Admin duyệt hoặc từ chối cả bảng giá. Đơn giá đã duyệt không sửa (GBR-11).
/// </summary>
public sealed class ProductRateService : IProductRateService
{
    private readonly IUnitOfWork _uow;
    private readonly IAuditLogService _audit;
    private readonly INotificationService _notifier;
    private readonly IClock _clock;

    public ProductRateService(IUnitOfWork uow, IAuditLogService audit, INotificationService notifier, IClock clock)
    {
        _uow = uow; _audit = audit; _notifier = notifier; _clock = clock;
    }

    private IQueryable<PieceRate> Rates => _uow.Repository<PieceRate>().Query();

    private sealed record BatchRow(
        int ProductId, string ProductCode, DateOnly EffectiveDate, string Status, int OperationCount, decimal TotalRate,
        DateTime? SubmittedAt, DateTime? ApprovedAt, string? DecisionNote);

    public async Task<Result<PagedResult<ProductRateDto>>> ListAsync(ProductRateQuery query, CancellationToken ct,
        bool includeDraft = true)
    {
        var status = string.IsNullOrWhiteSpace(query.Status) ? null : CodeText.ToCode(query.Status);
        var keyword = query.Keyword?.Trim();
        var batches = Rates.AsNoTracking()
            .Where(r => query.ProductId == null || r.Operation.ProductId == query.ProductId)
            .Where(r => status == null || r.Status == status)
            .Where(r => includeDraft || r.Status != PieceRateStatuses.Draft)
            // DEV-ALL-223: danh sách mọi mã hàng không hiện bảng bị từ chối; chọn một mã hàng thì vẫn thấy để xem lý do.
            .Where(r => query.ProductId != null || r.Status != PieceRateStatuses.Rejected)
            .Where(r => string.IsNullOrEmpty(keyword) || r.Operation.Product.ProductCode.Contains(keyword))
            .GroupBy(r => new { r.Operation.ProductId, r.Operation.Product.ProductCode, r.EffectiveDate, r.Status });

        var total = await batches.CountAsync(ct);
        var rows = await batches
            .OrderByDescending(g => g.Key.EffectiveDate).ThenByDescending(g => g.Max(r => r.PieceRateId))
            .Skip(query.Skip).Take(query.SafePageSize)
            .Select(g => new BatchRow(g.Key.ProductId, g.Key.ProductCode, g.Key.EffectiveDate, g.Key.Status, g.Count(),
                g.Sum(r => r.Rate), g.Max(r => r.SubmittedAt), g.Max(r => r.ApprovedAt), g.Max(r => r.DecisionNote)))
            .ToListAsync(ct);

        return Result<PagedResult<ProductRateDto>>.Success(new PagedResult<ProductRateDto>(
            rows.Select(ToDto).ToList(), query.SafePage, query.SafePageSize, total));
    }

    private static ProductRateDto ToDto(BatchRow r) => new(
        r.ProductId, r.ProductCode, r.EffectiveDate, CodeText.ToPascal(r.Status), r.OperationCount, r.TotalRate,
        r.SubmittedAt, r.ApprovedAt,
        r.Status == PieceRateStatuses.Approved ? r.DecisionNote : null,
        r.Status == PieceRateStatuses.Rejected ? r.DecisionNote : null);

    public async Task<Result<IReadOnlyList<PieceRateDto>>> ListItemsAsync(ProductRateItemsQuery query, CancellationToken ct)
    {
        var status = CodeText.ToCode(query.Status);
        var items = await Rates.AsNoTracking()
            .Where(r => r.Operation.ProductId == query.ProductId && r.EffectiveDate == query.EffectiveDate && r.Status == status)
            .OrderBy(r => r.Operation.StationSequence)
            .Select(r => new PieceRateDto(r.PieceRateId, r.OperationId, r.Operation.OperationCode,
                r.Operation.OperationName, r.Operation.ProductId, r.Operation.Product.ProductCode, r.Rate,
                r.EffectiveDate, r.Status, r.SubmittedAt, r.ApprovedAt, null, null))
            .ToListAsync(ct);
        return Result<IReadOnlyList<PieceRateDto>>.Success(
            items.Select(i => i with { Status = CodeText.ToPascal(i.Status) }).ToList());
    }

    public async Task<Result> SetAsync(SetProductRateDto dto, CancellationToken ct)
    {
        var product = await _uow.Repository<Product>().Query().AsNoTracking()
            .Where(p => p.ProductId == dto.ProductId).Select(p => new { p.ProductCode, p.Status }).FirstOrDefaultAsync(ct);
        if (product is null) return Fail.NotFound();
        if (product.Status != RecordStatus.Active)
            return Result.Failure(ErrorCodes.ProductNotActive, string.Format(Messages.ProductNotActive, product.ProductCode));

        if (await ProductPriceCeiling.CheckAsync(_uow, dto.ProductId, dto.TotalPrice, ct) is { } tooHigh) return tooHigh;

        var priced = await PriceOperationsAsync(dto.ProductId, dto.TotalPrice, ct);
        if (!priced.IsSuccess) return Fail.As<bool>(priced);
        var targets = priced.Data!;
        var rates = await ProductRateRules.LoadAsync(_uow, dto.ProductId, ct);
        var changed = !ProductRateRules.IsUnchanged(targets, rates, dto.EffectiveDate);
        if (!changed && !(dto.Submit && ProductRateRules.HasDraft(targets, rates, dto.EffectiveDate)))
            return Result.Failure(ErrorCodes.ProductRateUnchanged, Messages.ProductRateUnchanged);
        if (ProductRateRules.Conflict(rates, dto.EffectiveDate) is { } conflict)
            return Result.Failure(conflict.Code, conflict.Message);

        return await _uow.InTransactionAsync(async () =>
        {
            var written = await ProductRateRules.WriteAsync(_uow, _audit, targets, rates, dto.EffectiveDate, changed,
                dto.Submit ? _clock.Now : null);
            if (dto.Submit)
                await NotifySubmittedAsync(product.ProductCode, written.Created + written.Updated, dto.EffectiveDate, ct);
            await _uow.SaveChangesAsync();
            return Result.Success(dto.Submit ? Messages.ProductRateSubmitted : Messages.Saved);
        });
    }

    /// <summary>Chia giá tổng cho mọi công đoạn may đang dùng; công đoạn thiếu bậc / TGCT / hệ số thì không chia được.</summary>
    private async Task<Result<IReadOnlyList<RateTarget>>> PriceOperationsAsync(int productId, decimal totalPrice,
        CancellationToken ct)
    {
        var operations = await _uow.Repository<Operation>().Query()
            .Where(o => o.ProductId == productId && o.Status == OperationStatuses.Active && o.TeamType == TeamTypes.Sewing)
            .OrderBy(o => o.StationSequence).ToListAsync(ct);
        if (operations.Count == 0)
            return Result<IReadOnlyList<RateTarget>>.Failure(ErrorCodes.ProductRateNotPriceable, Messages.ProductRateNoOperation);

        var factors = await SkillFactorStore.LoadAsync(_uow, ct);
        var invalid = operations.Where(o => OperationPricing.ConvertedTimeOf(o, factors) is null).Select(o => o.OperationCode).ToList();
        if (invalid.Count > 0)
            return Result<IReadOnlyList<RateTarget>>.Failure(ErrorCodes.ProductRateNotPriceable,
                string.Format(Messages.ProductRateOperationsIncomplete, string.Join(", ", invalid)));

        var totalConverted = operations.Sum(o => OperationPricing.ConvertedTimeOf(o, factors)!.Value);
        var targets = operations.Select(o => new RateTarget(o,
            OperationPricing.Rate(totalPrice, totalConverted, OperationPricing.ConvertedTimeOf(o, factors)!.Value))).ToList();
        return targets.Any(t => t.Rate <= 0)
            ? Result<IReadOnlyList<RateTarget>>.Failure(ErrorCodes.ProductRateNotPriceable, Messages.OperationImportRateZero)
            : Result<IReadOnlyList<RateTarget>>.Success(targets);
    }

    public async Task<Result> SubmitAsync(ProductRateKeyDto dto, CancellationToken ct)
    {
        var batch = await LoadBatchAsync(dto.ProductId, dto.EffectiveDate, PieceRateStatuses.Draft, ct);
        if (batch.Count == 0) return Result.Failure(ErrorCodes.PieceRateInvalidStatus, Messages.PieceRateInvalidStatus);
        var rates = await ProductRateRules.LoadAsync(_uow, dto.ProductId, ct);
        if (ProductRateRules.Conflict(rates, dto.EffectiveDate) is { } conflict)
            return Result.Failure(conflict.Code, conflict.Message);

        return await _uow.InTransactionAsync(async () =>
        {
            foreach (var rate in batch)
            {
                (rate.Status, rate.SubmittedAt) = (PieceRateStatuses.PendingApproval, _clock.Now);
                _audit.Add(new AuditEntry(nameof(PieceRate), rate.PieceRateId, AuditActions.Update,
                    new { Status = PieceRateStatuses.Draft }, new { rate.Status }));
            }
            await NotifySubmittedAsync(await ProductCodeAsync(dto.ProductId, ct), batch.Count, dto.EffectiveDate, ct);
            await _uow.SaveChangesAsync();
            return Result.Success(Messages.ProductRateSubmitted);
        });
    }

    public Task<Result> ApproveAsync(ApproveProductRateDto dto, CancellationToken ct) =>
        DecideAsync(dto.ProductId, dto.EffectiveDate, PieceRateStatuses.Approved,
            string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim(), ct);

    public Task<Result> RejectAsync(RejectProductRateDto dto, CancellationToken ct) =>
        DecideAsync(dto.ProductId, dto.EffectiveDate, PieceRateStatuses.Rejected, dto.Reason.Trim(), ct);

    /// <summary>GBR-05: chỉ bảng đang chờ duyệt mới quyết định được; quyết định áp cho mọi công đoạn trong bảng.</summary>
    private async Task<Result> DecideAsync(int productId, DateOnly date, string status, string? note, CancellationToken ct)
    {
        var batch = await LoadBatchAsync(productId, date, PieceRateStatuses.PendingApproval, ct);
        if (batch.Count == 0) return Result.Failure(ErrorCodes.PieceRateInvalidStatus, Messages.PieceRateInvalidStatus);

        var approved = status == PieceRateStatuses.Approved;
        return await _uow.InTransactionAsync(async () =>
        {
            foreach (var rate in batch)
            {
                (rate.Status, rate.DecisionNote) = (status, note);   // CK_PieceRate_Reject: từ chối phải có lý do
                if (approved) rate.ApprovedAt = _clock.Now;
                _audit.Add(new AuditEntry(nameof(PieceRate), rate.PieceRateId,
                    approved ? AuditActions.Approve : AuditActions.Reject,
                    new { Status = PieceRateStatuses.PendingApproval }, new { rate.Status, rate.DecisionNote },
                    approved ? null : note));
            }
            var body = string.Format(approved ? Messages.NotifyProductRateApprovedBody : Messages.NotifyProductRateRejectedBody,
                await ProductCodeAsync(productId, ct), date, note);
            await _notifier.NotifyRoleAsync(RoleCodes.Accountant, new NotificationMessage(NotificationSources.Production,
                Messages.NotifyPieceRateDecidedTitle, body, null, null, null), ct);
            await _uow.SaveChangesAsync();
            return Result.Success(approved ? Messages.ProductRateApproved : Messages.ProductRateRejected);
        });
    }

    /// <summary>
    /// Các dòng giá của bảng giá (theo dõi để cập nhật). Không Include công đoạn / mã hàng: nạp kèm sẽ làm EF fix-up quan hệ
    /// Operation – PieceRate báo lỗi "association has been severed"; mã hàng lấy riêng bằng <see cref="ProductCodeAsync"/>.
    /// </summary>
    private Task<List<PieceRate>> LoadBatchAsync(int productId, DateOnly date, string status, CancellationToken ct) =>
        Rates
            .Where(r => r.Operation.ProductId == productId && r.EffectiveDate == date && r.Status == status
                        && r.Operation.Status == OperationStatuses.Active)
            .ToListAsync(ct);

    private async Task<string> ProductCodeAsync(int productId, CancellationToken ct) =>
        await _uow.Repository<Product>().Query().AsNoTracking()
            .Where(p => p.ProductId == productId).Select(p => p.ProductCode).FirstOrDefaultAsync(ct) ?? string.Empty;

    private Task NotifySubmittedAsync(string productCode, int count, DateOnly date, CancellationToken ct) =>
        _notifier.NotifyRoleAsync(RoleCodes.Admin, new NotificationMessage(NotificationSources.Production,
            Messages.NotifyPieceRateSubmittedTitle,
            string.Format(Messages.NotifyProductRateSubmittedBody, productCode, count, date), null, null, null), ct);
}
