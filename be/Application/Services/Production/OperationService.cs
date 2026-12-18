using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Application.Validators;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>KI-01 (UC25): công đoạn của mã hàng. Không xóa, chỉ ngừng dùng (sản lượng cũ vẫn trỏ tới).</summary>
public sealed class OperationService : IOperationService
{
    private readonly IUnitOfWork _uow;
    private readonly IAuditLogService _audit;
    private readonly IClock _clock;
    private readonly IExcelOperationParser _excel;
    private readonly INotificationService _notifier;

    public OperationService(IUnitOfWork uow, IAuditLogService audit, IClock clock, IExcelOperationParser excel,
        INotificationService notifier)
    {
        _uow = uow; _audit = audit; _clock = clock; _excel = excel; _notifier = notifier;
    }

    private IQueryable<Operation> Operations => _uow.Repository<Operation>().Query();

    public async Task<Result<IReadOnlyList<OperationDto>>> ListAsync(int productId, bool includeDiscontinued, CancellationToken ct)
    {
        if (productId <= 0)
            return Result<IReadOnlyList<OperationDto>>.Failure(ErrorCodes.OperationInvalid, Messages.OperationProductRequired, ResultKind.Validation);

        var productExists = await _uow.Repository<Product>().Query().AsNoTracking()
            .AnyAsync(p => p.ProductId == productId, ct);
        if (!productExists)
            return Fail.As<IReadOnlyList<OperationDto>>(Fail.NotFound());

        var items = await Operations.AsNoTracking()
            .Where(o => o.ProductId == productId && (includeDiscontinued || o.Status == OperationStatuses.Active))
            .OrderBy(o => o.StationSequence).ThenBy(o => o.OperationCode)
            .Select(o => new OperationDto(o.OperationId, o.ProductId, o.Product.ProductCode, o.OperationCode,
                o.OperationName, o.StationSequence, o.SkillLevel, o.StandardTimeSec, o.TeamType, o.IsFinalStep,
                o.Status, null, null, o.OperationGroupId,
                o.OperationGroup == null ? null : o.OperationGroup.GroupName,
                o.OperationComponents.Select(c => c.ProductComponentId).ToList(), null))
            .ToListAsync(ct);

        // Một truy vấn lấy mọi đơn giá của mã hàng, rồi chọn đơn giá hiện hành / đơn giá sắp tới trong bộ nhớ.
        var today = _clock.Today;
        var rates = (await _uow.Repository<PieceRate>().Query().AsNoTracking()
                .Where(r => r.Operation.ProductId == productId)
                .Select(r => new RateRow(r.PieceRateId, r.OperationId, r.Rate, r.EffectiveDate, r.Status, r.DecisionNote))
                .ToListAsync(ct))
            .GroupBy(r => r.OperationId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var result = new List<OperationDto>(items.Count);
        foreach (var item in items)
        {
            rates.TryGetValue(item.OperationId, out var own);
            own ??= [];

            var (current, next) = CurrentAndNextRate(own, today);
            var upcoming = own.Where(r => r.Status == PieceRateStatuses.Approved && r.EffectiveDate > today)
                .OrderBy(r => r.EffectiveDate).FirstOrDefault();

            result.Add(item with
            {
                TeamType = CodeText.ToPascal(item.TeamType), Status = CodeText.ToPascal(item.Status),
                CurrentRate = current, NextRate = next,
                UpcomingRate = upcoming is null
                    ? null
                    : new OperationRateDto(upcoming.PieceRateId, upcoming.Rate, upcoming.EffectiveDate, CodeText.ToPascal(upcoming.Status), null),
            });
        }
        return Result<IReadOnlyList<OperationDto>>.Success(result);
    }

    private sealed record RateRow(
        int PieceRateId, int OperationId, decimal Rate, DateOnly EffectiveDate, string Status, string? DecisionNote);

    /// <summary>
    /// Đơn giá hiện hành (giống FindEffectiveAsync: đã duyệt, ngày hiệu lực lớn nhất không quá hôm nay) và đơn giá
    /// sắp tới / mới nhất khác hiện hành (kèm lý do nếu bị từ chối).
    /// </summary>
    private static (decimal? Current, OperationRateDto? Next) CurrentAndNextRate(List<RateRow> own, DateOnly today)
    {
        var current = own.Where(r => r.Status == PieceRateStatuses.Approved && r.EffectiveDate <= today)
            .OrderByDescending(r => r.EffectiveDate).FirstOrDefault();
        // Bản đang chờ duyệt phải hiện trước, kể cả khi có bản khác ngày muộn hơn, để không cho đặt chồng lên khi Admin chưa quyết định.
        var latest = own.Where(r => r.Status == PieceRateStatuses.PendingApproval).OrderByDescending(r => r.EffectiveDate).FirstOrDefault()
            ?? own.OrderByDescending(r => r.EffectiveDate).ThenByDescending(r => r.PieceRateId).FirstOrDefault();
        var next = latest is not null && latest.PieceRateId != current?.PieceRateId
            ? new OperationRateDto(latest.PieceRateId, latest.Rate, latest.EffectiveDate,
                CodeText.ToPascal(latest.Status), latest.Status == PieceRateStatuses.Rejected ? latest.DecisionNote : null)
            : null;
        return (current?.Rate, next);
    }

    public async Task<Result<int>> CreateAsync(SaveOperationDto dto, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var product = await CheckProductAsync(dto.ProductId, ct);
        if (product is not null) return Fail.As<int>(product);

        var fields = ValidateSaveFields(dto);
        if (fields is not null) return Fail.As<int>(fields);
        var code = dto.OperationCode.Trim().ToUpperInvariant();
        var check = await CheckAsync(dto, code, ct);
        if (check is not null) return Fail.As<int>(check);

        var operation = new Operation { ProductId = dto.ProductId, Status = OperationStatuses.Active };
        Apply(operation, dto, code);
        var related = await ApplyGroupAndComponentsAsync(operation, dto, ct);
        if (related is not null) return Fail.As<int>(related);

        return await _uow.InTransactionAsync(async () =>   // log cần OperationId nên lưu trước
        {
            List<Operation>? clearedFinals = null;
            try
            {
                if (dto.IsFinalStep) clearedFinals = await MoveFinalStepAsync(dto.ProductId, null, ct);
                await _uow.Repository<Operation>().AddAsync(operation);
                await _uow.SaveChangesAsync();
                _audit.Add(new AuditEntry(nameof(Operation), operation.OperationId, AuditActions.Insert, null, Snapshot(operation)));
                await _uow.SaveChangesAsync();
                return Result<int>.Success(operation.OperationId, Messages.Saved);
            }
            catch
            {
                // Rollback DB đã xử lý bởi InTransactionAsync; khôi phục cờ IsFinalStep trên entity đang theo dõi.
                if (clearedFinals is not null)
                    foreach (var other in clearedFinals) other.IsFinalStep = true;
                throw;
            }
        });
    }

    public async Task<Result> UpdateAsync(int operationId, SaveOperationDto dto, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var operation = await _uow.Repository<Operation>().GetByIdAsync(operationId);
        if (operation is null) return Fail.NotFound();

        var fields = ValidateSaveFields(dto);
        if (fields is not null) return fields;

        if (ChangesImportedFields(operation, dto))
            return Result.Failure(ErrorCodes.OperationImportOnlyFields, Messages.OperationImportOnlyFields);

        return await _uow.InTransactionAsync(async () =>
        {
            if (dto.IsFinalStep && operation.Status == OperationStatuses.Active)
                await MoveFinalStepAsync(operation.ProductId, operationId, ct);
            var before = Snapshot(operation);
            var wasFinal = operation.IsFinalStep;
            ApplyEditable(operation, dto);
            var related = await ApplyGroupAndComponentsAsync(operation, dto, ct);
            if (related is not null) return related;
            _audit.Add(new AuditEntry(nameof(Operation), operationId, AuditActions.Update, before, Snapshot(operation)));
            if (operation.IsFinalStep != wasFinal)
                await NotifyOperationEditedAsync(operation.ProductId,
                    [OperationEditText(operation.OperationCode, operation.OperationName,
                        [operation.IsFinalStep ? Messages.OperationEditFinalSet : Messages.OperationEditFinalUnset])], ct);
            await _uow.SaveChangesAsync();
            return Result.Success(Messages.Saved);
        });
    }

    public async Task<Result> DiscontinueAsync(int operationId, CancellationToken ct)
    {
        var operation = await _uow.Repository<Operation>().GetByIdAsync(operationId);
        if (operation is null) return Fail.NotFound();
        if (operation.Status == OperationStatuses.Discontinued) return Result.Success(Messages.Saved);
        // Màn giao việc chỉ hiện công đoạn đang dùng và sản lượng chặn công đoạn đã ngừng: việc đang giao sẽ không thu hồi, không báo xong được.
        if (await HasOpenWorkAsync(operationId, ct))
            return Result.Failure(ErrorCodes.OperationHasOpenWork, Messages.OperationHasOpenWork);
        // Mã hàng phải luôn còn đúng một công đoạn may cuối đang dùng.
        if (operation.IsFinalStep
            && !await FinalStepExistsAsync(operation.ProductId, operationId, ct))
            return Result.Failure(ErrorCodes.OperationFinalStepRequired, Messages.OperationFinalStepRequired);

        operation.Status = OperationStatuses.Discontinued;
        _audit.Add(new AuditEntry(nameof(Operation), operationId, AuditActions.Update,
            new { Status = OperationStatuses.Active }, new { operation.Status }));
        await _uow.SaveChangesAsync();
        return Result.Success(Messages.Saved);
    }

    /// <summary>
    /// Chế độ thay thế: xóa công đoạn chưa từng được dùng cùng đơn giá và liên kết chi tiết của nó (công đoạn đã dùng đã bị loại khỏi
    /// danh sách xóa lúc lập kế hoạch nên không bao giờ bị sửa).
    /// </summary>
    private async Task RemoveUnusedOperationsAsync(IReadOnlyList<Operation> removals, CancellationToken ct)
    {
        if (removals.Count == 0) return;
        // Đơn giá đã duyệt là đơn giá khóa của sản lượng (trigger không cho xóa), đơn giá bị từ chối là lịch sử quyết định: công đoạn có đơn giá đã quyết định thì ngừng dùng, giữ nguyên đơn giá.
        var allIds = removals.Select(o => o.OperationId).ToList();
        var withApproved = (await _uow.Repository<PieceRate>().Query()
            .Where(r => allIds.Contains(r.OperationId) && (r.Status == PieceRateStatuses.Approved || r.Status == PieceRateStatuses.Rejected))
            .Select(r => r.OperationId).Distinct().ToListAsync(ct)).ToHashSet();
        foreach (var operation in removals.Where(o => withApproved.Contains(o.OperationId)))
        {
            operation.Status = OperationStatuses.Discontinued;
            _audit.Add(new AuditEntry(nameof(Operation), operation.OperationId, AuditActions.Update,
                new { Status = OperationStatuses.Active }, new { Status = OperationStatuses.Discontinued }, Messages.OperationImportRemoveReason));
        }
        removals = removals.Where(o => !withApproved.Contains(o.OperationId)).ToList();
        var ids = removals.Select(o => o.OperationId).ToList();
        _uow.Repository<PieceRate>().RemoveRange(await _uow.Repository<PieceRate>().Query().Where(r => ids.Contains(r.OperationId)).ToListAsync(ct));
        _uow.Repository<OperationComponent>().RemoveRange(
            await _uow.Repository<OperationComponent>().Query().Where(l => ids.Contains(l.OperationId)).ToListAsync(ct));
        foreach (var operation in removals)
        {
            _audit.Add(new AuditEntry(nameof(Operation), operation.OperationId, AuditActions.Delete, Snapshot(operation), null,
                Messages.OperationImportRemoveReason));
            _uow.Repository<Operation>().Remove(operation);
        }
    }

    /// <summary>Công đoạn đã có phiếu giao việc, phân công, sản lượng hoặc phiếu hàng hỏng (kể cả đã xong): không xóa, không sửa khi thay thế.</summary>
    private async Task<bool> IsUsedAsync(int operationId, CancellationToken ct) =>
        await _uow.Repository<WorkAllocation>().Query().AnyAsync(x => x.OperationId == operationId, ct)
        || await _uow.Repository<OperationAssignment>().Query().AnyAsync(x => x.OperationId == operationId, ct)
        || await _uow.Repository<OutputRecord>().Query().AnyAsync(x => x.OperationId == operationId, ct)
        || await _uow.Repository<DefectRecord>().Query().AnyAsync(x => x.OperationId == operationId, ct);

    private Task<bool> HasOpenWorkAsync(int operationId, CancellationToken ct)
    {
        var openLines = _uow.Repository<OrderLine>().Query().Where(l => !OrderStatuses.Closed.Contains(l.Order.Status)).Select(l => l.OrderLineId);
        var pending = _uow.Repository<WorkAllocation>().Query().Where(w => w.OperationId == operationId
            && w.Status == HandoverStatuses.Pending && openLines.Contains(w.OrderLineId)).Select(w => w.OperationId);
        var held = _uow.Repository<VwWorkerOutputCap>().Query().Where(c => c.OperationId == operationId
            && c.RemainingQty > 0 && openLines.Contains(c.OrderLineId)).Select(c => c.OperationId);
        return pending.Concat(held).AnyAsync(ct);
    }

    /// <summary>Mã hàng phải còn và đang sản xuất mới thêm công đoạn được.</summary>
    private async Task<Result?> CheckProductAsync(int productId, CancellationToken ct)
    {
        var product = await _uow.Repository<Product>().Query().AsNoTracking()
            .Where(p => p.ProductId == productId).Select(p => new { p.ProductCode, p.Status }).FirstOrDefaultAsync(ct);
        if (product is null) return Fail.NotFound();
        return product.Status == RecordStatus.Active
            ? null
            : Result.Failure(ErrorCodes.ProductNotActive, string.Format(Messages.ProductNotActive, product.ProductCode));
    }

    public async Task<Result> ReactivateAsync(int operationId, CancellationToken ct)
    {
        var operation = await _uow.Repository<Operation>().GetByIdAsync(operationId);
        if (operation is null) return Fail.NotFound();
        if (operation.Status == OperationStatuses.Active) return Result.Success(Messages.Saved);

        // Dùng lại công đoạn cuối đã ngừng thì không được có công đoạn cuối khác đang dùng.
        if (operation.IsFinalStep && await FinalStepExistsAsync(operation.ProductId, operationId, ct))
            return Result.Failure(ErrorCodes.OperationFinalStepExists, Messages.OperationFinalStepExists);

        operation.Status = OperationStatuses.Active;
        _audit.Add(new AuditEntry(nameof(Operation), operationId, AuditActions.Update,
            new { Status = OperationStatuses.Discontinued }, new { operation.Status }));
        await _uow.SaveChangesAsync();
        return Result.Success(Messages.Saved);
    }

    // ---------- Nhập công đoạn từ file Excel quy trình công nghệ; đơn giá chia từ giá tổng (DEV-ALL-213) ----------

    private sealed record PlanRequest(DateOnly EffectiveDate, decimal? TotalPrice, bool Replace, bool MoveFinal = false);

    /// <summary>
    /// DEV-ALL-215: đơn giá của mã hàng sau lần nhập. <c>Outside</c> = công đoạn đang dùng không có trong file (cũng chia giá tổng);
    /// <c>Problem</c> = lý do chưa đặt được bảng giá mới.
    /// </summary>
    private sealed record RatePlan(
        IReadOnlyList<RateTarget> Outside, IReadOnlyList<PieceRate> Existing, bool IsChanged, decimal ConvertedTotal,
        (string Code, string Message)? Problem);

    /// <param name="ComponentIds">DEV-ALL-116: chi tiết PANEL công đoạn làm trên (null = file không có cột CHI TIẾT, giữ nguyên).</param>
    private sealed record PlannedRow(
        OperationImportRowDto Preview, OperationExcelRowDto Raw, Operation? Existing, IReadOnlyList<int>? ComponentIds = null);

    /// <param name="Removals">Chế độ thay thế: công đoạn may không có trong file và chưa từng dùng nên xóa được.</param>
    /// <param name="Blocked">Công đoạn không có trong file nhưng đã được dùng nên giữ nguyên.</param>
    private sealed record ImportPlan(
        OperationExcelSheetDto Sheet, IReadOnlyList<string> SheetNames, Operation? CurrentFinal, IReadOnlyList<PlannedRow> Rows,
        ImportRefs? Refs, IReadOnlyDictionary<byte, decimal> Factors, IReadOnlyList<Operation> Removals,
        IReadOnlyList<string> Blocked, RatePlan Rates);

    /// <summary>
    /// DEV-ALL-116: dữ liệu để nhập cột NHÓM CÔNG ĐOẠN / CHI TIẾT. Chỉ nạp khi file có một trong hai cột, nên file quy trình
    /// công nghệ cũ nhập y như trước.
    /// </summary>
    private sealed record ImportRefs(
        Dictionary<string, ProductComponent> Components, Dictionary<string, OperationGroup> Groups,
        Dictionary<int, string> GroupNameById, List<OperationComponent> Links);

    private const string ActionNew = "New";
    private const string ActionUpdate = "Update";
    private const string ActionUnchanged = "Unchanged";
    private const string ActionError = "Error";
    private const string RateNone = "None";
    private const string RateSkipped = "Skipped";

    /// <summary>
    /// DEV-ALL-179: kiểm từng ô của dòng như bộ đọc file (dòng sửa trên màn hình không đi qua bộ đọc): tên, bậc, TGCT, nhóm.
    /// DEV-ALL-213: bậc và TGCT bắt buộc vì đơn giá tính từ hai ô này.
    /// </summary>
    private static string? EditedRowProblem(
        OperationExcelRowDto raw, OperationExcelSheetDto sheet, IReadOnlyDictionary<byte, decimal> factors)
    {
        if (string.IsNullOrWhiteSpace(raw.Name)) return Messages.Required("tên công đoạn");
        if (raw.Name.Trim().Length > 200) return "Tên công đoạn dài quá 200 ký tự.";
        if (raw.SkillLevel is not { } skill) return Messages.OperationImportSkillMissing;
        if (skill < OperationLimits.MinSkillLevel || skill > OperationLimits.MaxSkillLevel)
            return Messages.OperationImportSkillRange;
        if (!factors.ContainsKey(skill)) return string.Format(Messages.OperationImportSkillNoFactor, skill);
        var timeProblem = TimeProblem(raw.StandardTimeSec);
        if (timeProblem is not null) return timeProblem;
        return sheet.HasGroupColumn && raw.GroupName is { Length: > OperationLimits.MaxGroupNameLength }
            ? $"Nhóm công đoạn dài quá {OperationLimits.MaxGroupNameLength} ký tự."
            : null;
    }

    private static string? TimeProblem(decimal? standardTime)
    {
        if (standardTime is not { } time || time == 0) return Messages.OperationImportTimeMissing;
        if (time < 0) return "TGCT không được âm.";
        if (decimal.Round(time, 2) != time) return "TGCT tối đa 2 số lẻ.";
        return time > OperationLimits.MaxStandardTimeSec ? $"TGCT không được vượt quá {OperationLimits.MaxStandardTimeSec}." : null;
    }

    /// <summary>Mã công đoạn sinh từ số thứ tự trong file: STT 7 → "OP07". Nhập lại cùng file thì khớp đúng công đoạn cũ.</summary>
    private static string CodeFor(int stt) => $"OP{stt:00}";

    public async Task<Result<OperationImportPreviewDto>> PreviewImportAsync(
        int productId, Stream stream, string? sheetName, DateOnly? effectiveDate, CancellationToken ct, bool replace = false,
        decimal? totalPrice = null) =>
        ToPreview(await BuildImportPlanAsync(
            productId, stream, sheetName, new PlanRequest(effectiveDate ?? _clock.Today, totalPrice, replace), ct));

    /// <summary>DEV-ALL-179: xem trước từ bảng đã đọc và sửa trên màn hình (không đọc lại file), không ghi gì.</summary>
    public async Task<Result<OperationImportPreviewDto>> PreviewImportAsync(
        int productId, OperationExcelSheetDto sheet, DateOnly? effectiveDate, CancellationToken ct, bool replace = false,
        decimal? totalPrice = null) =>
        ToPreview(await BuildImportPlanAsync(
            productId, sheet, new PlanRequest(effectiveDate ?? _clock.Today, totalPrice, replace), ct));

    private static Result<OperationImportPreviewDto> ToPreview(Result<ImportPlan> plan)
    {
        if (!plan.IsSuccess) return Fail.As<OperationImportPreviewDto>(plan);

        var p = plan.Data!;
        int Count(string action) => p.Rows.Count(r => r.Preview.Action == action);
        int RateCount(string action) => p.Rows.Count(r => r.Preview.RateAction == action);
        var finalInFile = p.Rows.Where(r => r.Raw.IsFinal && r.Preview.Action != ActionError).Select(r => (int?)r.Preview.Stt)
            .FirstOrDefault();
        var rows = p.Rows.Select(r => r.Preview).ToList();
        var finalRow = rows.FirstOrDefault(r => r.Action != ActionError
            && string.Equals(r.OperationCode, p.CurrentFinal?.OperationCode, StringComparison.OrdinalIgnoreCase));
        decimal? rateSum = rows.Any(r => r.Rate is not null)
            ? rows.Sum(r => r.Rate ?? 0m) + p.Rates.Outside.Sum(t => t.Rate)
            : null;
        return Result<OperationImportPreviewDto>.Success(new OperationImportPreviewDto(
            p.Sheet.SheetName, p.SheetNames, p.Sheet.ProductText, Count(ActionNew), Count(ActionUpdate),
            Count(ActionUnchanged), Count(ActionError), p.CurrentFinal is not null,
            RateCount(ActionNew), RateCount(ActionUpdate), RateCount(ActionUnchanged), RateCount(RateSkipped),
            rows, SkillFactorService.ToDtos(p.Factors), p.Rates.ConvertedTotal, rateSum,
            p.Sheet.HasGroupColumn, p.Sheet.HasComponentColumn, finalInFile,
            p.Removals.Count, p.Removals.Select(o => $"{o.OperationCode} {o.OperationName}").ToList(), p.Blocked,
            p.Rows.Count(r => r.Preview.Warning is not null),
            p.Rates.Outside.Select(t => $"{t.Operation.OperationCode} {t.Operation.OperationName}").ToList(),
            p.Rates.Problem?.Message,
            p.CurrentFinal is { } final ? $"{final.OperationCode} {final.OperationName}" : null, finalRow?.Stt));
    }

    public Task<Result<OperationImportResultDto>> ImportAsync(
        int productId, Stream stream, string? sheetName, int? finalStt, DateOnly? effectiveDate, bool submitRates,
        CancellationToken ct, bool replace = false, decimal? totalPrice = null, bool moveFinal = false)
    {
        // DEV-ALL-190: đơn giá luôn đi kèm nên luôn có ngày hiệu lực (mặc định hôm nay).
        var request = new PlanRequest(effectiveDate ?? _clock.Today, totalPrice, replace, moveFinal);
        return ImportCoreAsync(productId, finalStt, request, submitRates,
            () => BuildImportPlanAsync(productId, stream, sheetName, request, ct), ct);
    }

    /// <summary>DEV-ALL-179: nhập từ bảng đã đọc và sửa trên màn hình.</summary>
    public Task<Result<OperationImportResultDto>> ImportAsync(
        int productId, OperationExcelSheetDto sheet, int? finalStt, DateOnly? effectiveDate, bool submitRates,
        CancellationToken ct, bool replace = false, decimal? totalPrice = null, bool moveFinal = false)
    {
        var request = new PlanRequest(effectiveDate ?? _clock.Today, totalPrice, replace, moveFinal);
        return ImportCoreAsync(productId, finalStt, request, submitRates,
            () => BuildImportPlanAsync(productId, sheet, request, ct), ct);
    }

    private async Task<Result<OperationImportResultDto>> ImportCoreAsync(
        int productId, int? finalStt, PlanRequest request, bool submitRates, Func<Task<Result<ImportPlan>>> buildPlan,
        CancellationToken ct)
    {
        if (request.TotalPrice is null)
            return Result<OperationImportResultDto>.Failure(ErrorCodes.OperationInvalid, Messages.OperationImportTotalRequired,
                ResultKind.Validation);
        var plan = await buildPlan();
        if (!plan.IsSuccess) return Fail.As<OperationImportResultDto>(plan);

        if (plan.Data!.Rows.Count(r => r.Raw.IsFinal) > 1)
            return Result<OperationImportResultDto>.Failure(ErrorCodes.OperationFinalStepExists,
                Messages.OperationFinalStepExists);

        var valid = plan.Data!.Rows.Where(r => r.Preview.Action != ActionError).ToList();
        if (valid.Count == 0)
            return Result<OperationImportResultDto>.Failure(ErrorCodes.OperationExcelEmpty, Messages.OperationExcelEmpty,
                ResultKind.Validation);
        // DEV-ALL-213: bỏ qua dòng lỗi sẽ dồn giá tổng sang công đoạn còn lại nên chặn cả lần nhập.
        var errors = plan.Data.Rows.Count - valid.Count;
        if (errors > 0)
            return Result<OperationImportResultDto>.Failure(ErrorCodes.OperationImportHasErrors,
                string.Format(Messages.OperationImportHasErrors, errors), ResultKind.Validation);

        // DEV-ALL-237: mã hàng chưa có công đoạn cuối và không chọn dòng nào thì lấy dòng đánh x ở cột CUỐI.
        if (plan.Data.CurrentFinal is null) finalStt ??= valid.FirstOrDefault(r => r.Raw.IsFinal)?.Preview.Stt;
        var finalError = await CheckFinalStepAsync(productId, valid, finalStt, request.MoveFinal, ct,
            plan.Data.Removals.Select(o => o.OperationId).ToList());
        if (finalError is not null) return finalError;
        if (plan.Data.Rates.Problem is { } rateProblem)
            return Result<OperationImportResultDto>.Failure(rateProblem.Code, rateProblem.Message);

        return await _uow.InTransactionAsync(
            () => ApplyImportAsync(productId, plan.Data!, valid, finalStt, request, submitRates, ct));
    }

    private sealed record RowChanges(
        List<Operation> Created, List<(Operation Operation, object Before)> Updated,
        Dictionary<int, Operation> OperationByStt, int Unchanged, List<string> Edits);

    /// <summary>Áp các dòng hợp lệ lên công đoạn: dòng mới tạo thực thể, dòng đã có cập nhật nếu thay đổi (hoặc được chọn làm bước cuối).</summary>
    private RowChanges ApplyRows(int productId, IReadOnlyList<PlannedRow> valid, int? finalStt, ImportPlan plan)
    {
        var changes = ApplyBaseRows(productId, valid, finalStt);
        if (plan.Refs is null) return changes;
        foreach (var row in valid)
        {
            var operation = changes.OperationByStt[row.Preview.Stt];
            var touched = changes.Created.Contains(operation) || changes.Updated.Any(u => u.Operation == operation);
            if (touched) ApplyGroupAndComponents(operation, row, plan.Sheet, plan.Refs, productId);
        }
        return changes;
    }

    /// <summary>
    /// DEV-ALL-116: nhóm công đoạn theo tên (chưa có thì tạo, dùng chung trong một lần nhập) và bộ chi tiết của công đoạn
    /// (thay bằng bộ trong file). Cột không có trong file thì giữ nguyên.
    /// </summary>
    private void ApplyGroupAndComponents(Operation operation, PlannedRow row, OperationExcelSheetDto sheet, ImportRefs refs, int productId)
    {
        if (sheet.HasGroupColumn)
        {
            var name = row.Raw.GroupName;
            if (name is null)
            {
                operation.OperationGroup = null;
                operation.OperationGroupId = null;
            }
            else
            {
                if (!refs.Groups.TryGetValue(name, out var group))
                {
                    group = new OperationGroup { ProductId = productId, GroupName = name };
                    refs.Groups[name] = group;
                }
                operation.OperationGroup = group;
            }
        }

        if (row.ComponentIds is null) return;
        var current = refs.Links.Where(l => operation.OperationId != 0 && l.OperationId == operation.OperationId).ToList();
        _uow.Repository<OperationComponent>().RemoveRange(current.Where(l => !row.ComponentIds.Contains(l.ProductComponentId)).ToList());
        foreach (var id in row.ComponentIds.Where(id => current.All(l => l.ProductComponentId != id)))
            operation.OperationComponents.Add(new OperationComponent { ProductComponentId = id, ProductId = productId });
    }

    private RowChanges ApplyBaseRows(int productId, IReadOnlyList<PlannedRow> valid, int? finalStt)
    {
        var created = new List<Operation>();
        var updated = new List<(Operation Operation, object Before)>();
        var operationByStt = new Dictionary<int, Operation>();
        var edits = new List<string>();
        var unchanged = 0;

        foreach (var row in valid)
        {
            var p = row.Preview;
            var markFinal = finalStt == p.Stt;
            if (row.Existing is null)
            {
                var operation = new Operation
                {
                    ProductId = productId, Status = OperationStatuses.Active, TeamType = TeamTypes.Sewing,
                };
                ApplyImported(operation, p);
                operation.IsFinalStep = markFinal;
                created.Add(operation);
                operationByStt[p.Stt] = operation;
                continue;
            }

            var existing = row.Existing;
            operationByStt[p.Stt] = existing;
            if (p.Action == ActionUnchanged && !(markFinal && !existing.IsFinalStep))
            {
                unchanged++;
                continue;
            }

            var before = Snapshot(existing);
            var changes = ChangedPricingFields(existing, p, markFinal && !existing.IsFinalStep);
            ApplyImported(existing, p);
            if (markFinal) existing.IsFinalStep = true;
            updated.Add((existing, before));
            if (changes.Count > 0) edits.Add(OperationEditText(existing.OperationCode, p.OperationName ?? existing.OperationName, changes));
        }
        return new RowChanges(created, updated, operationByStt, unchanged, edits);
    }

    private async Task<Result<OperationImportResultDto>> ApplyImportAsync(int productId, ImportPlan plan,
        IReadOnlyList<PlannedRow> valid, int? finalStt, PlanRequest request, bool submitRates, CancellationToken ct)
    {
        // Xóa và lưu trước: công đoạn cuối cũ còn trong DB thì UX_Operation_FinalStep chặn công đoạn cuối mới (DEV-ALL-237).
        if (plan.Removals.Count > 0)
        {
            await RemoveUnusedOperationsAsync(plan.Removals, ct);
            await _uow.SaveChangesAsync();
        }

        // DEV-ALL-238: đổi công đoạn cuối thì bỏ cờ cũ (và lưu) trước khi gắn cờ mới.
        if (request.MoveFinal && finalStt is not null)
            await MoveFinalStepAsync(productId, valid.First(r => r.Preview.Stt == finalStt).Existing?.OperationId, ct);

        var (created, updated, operationByStt, unchanged, edits) = ApplyRows(productId, valid, finalStt, plan);
        var newGroups = plan.Refs?.Groups.Values.Where(g => g.OperationGroupId == 0).ToList() ?? [];
        if (newGroups.Count > 0) await _uow.Repository<OperationGroup>().AddRangeAsync(newGroups);
        if (created.Count > 0) await _uow.Repository<Operation>().AddRangeAsync(created);
        await _uow.SaveChangesAsync();   // lấy OperationId của dòng mới để ghi nhật ký và gắn đơn giá

        foreach (var operation in created)
            _audit.Add(new AuditEntry(nameof(Operation), operation.OperationId, AuditActions.Insert, null, Snapshot(operation)));
        foreach (var (operation, before) in updated)
            _audit.Add(new AuditEntry(nameof(Operation), operation.OperationId, AuditActions.Update, before, Snapshot(operation)));

        var rateStats = await ApplyImportedRatesAsync(valid, operationByStt, plan.Rates, request.EffectiveDate, submitRates);
        await NotifyOperationEditedAsync(productId, edits, ct);
        await _uow.SaveChangesAsync();

        if (rateStats.Submitted > 0)
            await _notifier.NotifyRoleAsync(RoleCodes.Admin, new NotificationMessage(NotificationSources.Production,
                Messages.NotifyPieceRateSubmittedTitle,
                string.Format(Messages.NotifyPieceRatesImportedBody, plan.Sheet.SheetName, rateStats.Submitted),
                null, null, null), ct);

        var result = new OperationImportResultDto(created.Count, updated.Count, unchanged,
            rateStats.Created, rateStats.Updated, rateStats.Unchanged, rateStats.Skipped, plan.Removals.Count);
        return Result<OperationImportResultDto>.Success(result, string.Format(Messages.OperationImportDone,
            created.Count, updated.Count, unchanged, rateStats.Created, rateStats.Updated,
            rateStats.Unchanged, rateStats.Skipped)
            + (plan.Removals.Count > 0 ? string.Format(Messages.OperationImportRemoved, plan.Removals.Count) : string.Empty));
    }

    /// <summary>
    /// DEV-ALL-237: nhập xong mã hàng phải có công đoạn cuối (đang có sẵn hoặc chọn một dòng). Dòng được chọn phải hợp lệ và mã hàng
    /// chưa có công đoạn cuối khác, trừ khi người dùng chọn đổi (DEV-ALL-238). Trả về lỗi hoặc null.
    /// </summary>
    private async Task<Result<OperationImportResultDto>?> CheckFinalStepAsync(int productId, IReadOnlyList<PlannedRow> valid,
        int? finalStt, bool moveFinal, CancellationToken ct, IReadOnlyCollection<int> removedIds)
    {
        if (finalStt is null)
            return await FinalStepExistsAsync(productId, null, ct, removedIds)
                ? null
                : Result<OperationImportResultDto>.Failure(ErrorCodes.OperationFinalStepRequired,
                    Messages.OperationImportFinalRequired, ResultKind.Validation);
        var target = valid.FirstOrDefault(r => r.Preview.Stt == finalStt);
        if (target is null)
            return Result<OperationImportResultDto>.Failure(ErrorCodes.OperationImportFinalNotFound,
                Messages.OperationImportFinalNotFound, ResultKind.Validation);
        if (target.Existing is { Status: not OperationStatuses.Active })
            return Result<OperationImportResultDto>.Failure(ErrorCodes.OperationNotActive, Messages.OperationNotActive);
        if (!moveFinal && await FinalStepExistsAsync(productId, target.Existing?.OperationId, ct, removedIds))
            return Result<OperationImportResultDto>.Failure(ErrorCodes.OperationFinalStepExists,
                Messages.OperationFinalStepExists);
        return null;
    }

    private sealed record RateStats(int Created, int Updated, int Unchanged, int Skipped, int Submitted);

    /// <summary>DEV-ALL-215: ghi bảng giá của cả mã hàng (dòng trong file và công đoạn ngoài file); Nháp hoặc Chờ duyệt.</summary>
    private async Task<RateStats> ApplyImportedRatesAsync(IReadOnlyList<PlannedRow> rows,
        IReadOnlyDictionary<int, Operation> operationByStt, RatePlan plan, DateOnly effectiveDate, bool submit)
    {
        var unchanged = rows.Count(r => r.Preview.RateAction == ActionUnchanged);
        var skipped = rows.Count(r => r.Preview.RateAction == RateSkipped);
        var targets = rows.Where(r => r.Preview.Rate is not null)
            .Select(r => new RateTarget(operationByStt[r.Preview.Stt], r.Preview.Rate!.Value))
            .Concat(plan.Outside).ToList();
        if (!plan.IsChanged && !(submit && ProductRateRules.HasDraft(targets, plan.Existing, effectiveDate)))
            return new RateStats(0, 0, unchanged, skipped, 0);

        var written = await ProductRateRules.WriteAsync(_uow, _audit, targets, plan.Existing, effectiveDate, plan.IsChanged,
            submit ? _clock.Now : null);
        return new RateStats(written.Created, written.Updated, unchanged, skipped,
            submit ? written.Created + written.Updated : 0);
    }

    private async Task<Result<ImportPlan>> BuildImportPlanAsync(
        int productId, Stream stream, string? sheetName, PlanRequest request, CancellationToken ct)
    {
        var problem = await CheckImportRequestAsync(productId, request, ct);
        if (problem is not null) return Fail.As<ImportPlan>(problem);

        var parsed = ParseSheets(stream);
        if (!parsed.IsSuccess) return Fail.As<ImportPlan>(parsed);
        var sheets = parsed.Data!;

        if (sheets.Count == 0)
            return Result<ImportPlan>.Failure(ErrorCodes.OperationExcelInvalid, Messages.OperationExcelInvalid,
                ResultKind.Validation);

        var sheet = string.IsNullOrWhiteSpace(sheetName)
            ? sheets[0]
            : sheets.FirstOrDefault(s => string.Equals(s.SheetName, sheetName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (sheet is null)
            return Result<ImportPlan>.Failure(ErrorCodes.OperationImportSheetNotFound, Messages.OperationImportSheetNotFound,
                ResultKind.Validation);

        return Result<ImportPlan>.Success(
            await PlanSheetAsync(productId, sheet, sheets.Select(s => s.SheetName).ToList(), request, ct));
    }

    /// <summary>DEV-ALL-179: lập kế hoạch từ một sheet đã đọc và sửa trên màn hình (không đọc file).</summary>
    private async Task<Result<ImportPlan>> BuildImportPlanAsync(
        int productId, OperationExcelSheetDto sheet, PlanRequest request, CancellationToken ct)
    {
        var problem = await CheckImportRequestAsync(productId, request, ct);
        return problem is not null
            ? Fail.As<ImportPlan>(problem)
            : Result<ImportPlan>.Success(await PlanSheetAsync(productId, sheet, [sheet.SheetName], request, ct));
    }

    /// <summary>Mã hàng đang sản xuất; giá tổng nếu đã nhập thì dương, tối đa 2 số lẻ, không vượt trần đơn giá.</summary>
    private async Task<Result?> CheckImportRequestAsync(int productId, PlanRequest request, CancellationToken ct)
    {
        var product = await CheckProductAsync(productId, ct);
        if (product is not null) return product;
        if (request.TotalPrice is { } price && await ProductPriceCeiling.CheckAsync(_uow, productId, price, ct) is { } tooHigh)
            return tooHigh;
        return request.TotalPrice is { } total
               && (total <= 0 || total > PieceRateLimits.MaxRate || decimal.Round(total, 2) != total)
            ? Result.Failure(ErrorCodes.OperationInvalid,
                string.Format(Messages.OperationImportTotalInvalid, PieceRateLimits.MaxRate), ResultKind.Validation)
            : null;
    }

    private async Task<ImportPlan> PlanSheetAsync(
        int productId, OperationExcelSheetDto sheet, IReadOnlyList<string> sheetNames, PlanRequest request, CancellationToken ct)
    {
        var existingOps = await Operations.Where(o => o.ProductId == productId).ToListAsync(ct);
        var byCode = existingOps.ToDictionary(o => o.OperationCode, StringComparer.OrdinalIgnoreCase);
        var refs = sheet.HasGroupColumn || sheet.HasComponentColumn ? await LoadImportRefsAsync(productId, ct) : null;
        var factors = await SkillFactorStore.LoadAsync(_uow, ct);
        var checkedRows = PlanRows(sheet, CheckRows(sheet, factors), byCode, refs);
        var (removals, blocked) = await PlanRemovalsAsync(existingOps, checkedRows, request.Replace, ct);
        var existingRates = await ProductRateRules.LoadAsync(_uow, productId, ct);
        var (rows, rates) = PlanPrices(checkedRows, existingOps.Except(removals).ToList(), existingRates, factors, request);
        // Công đoạn cuối sắp bị xóa (chế độ thay thế) không tính, để màn hình bắt chọn lại.
        var currentFinal = existingOps.Except(removals).FirstOrDefault(o => o.IsFinalStep && o.Status == OperationStatuses.Active);
        return new ImportPlan(sheet, sheetNames, currentFinal, rows, refs, factors, removals, blocked, rates);
    }

    /// <summary>
    /// Thay thế: công đoạn may mà mã (OP + STT) không có trong file thì xóa nếu chưa từng dùng, đã dùng thì giữ nguyên (báo lại);
    /// file không có dòng đọc được thì không đụng gì.
    /// </summary>
    private async Task<(List<Operation> Removals, List<string> Blocked)> PlanRemovalsAsync(
        IReadOnlyList<Operation> existingOps, IReadOnlyList<PlannedRow> rows, bool replace, CancellationToken ct)
    {
        var removals = new List<Operation>();
        var blocked = new List<string>();
        if (!replace || rows.All(r => r.Preview.Action == ActionError)) return (removals, blocked);

        var fileCodes = rows.Select(r => r.Preview.OperationCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var o in existingOps.Where(o => o.Status == OperationStatuses.Active && o.TeamType == TeamTypes.Sewing
                     && !fileCodes.Contains(o.OperationCode)))
        {
            if (await IsUsedAsync(o.OperationId, ct)) blocked.Add($"{o.OperationCode} {o.OperationName}");
            else removals.Add(o);
        }
        return (removals, blocked);
    }

    /// <summary>Thành phần, nhóm công đoạn và liên kết công đoạn ↔ chi tiết của mã hàng (DEV-ALL-116), có theo dõi để sửa được.</summary>
    private async Task<ImportRefs> LoadImportRefsAsync(int productId, CancellationToken ct)
    {
        var components = await _uow.Repository<ProductComponent>().Query()
            .Where(c => c.ProductId == productId && c.Status == RecordStatus.Active).ToListAsync(ct);
        var groups = await _uow.Repository<OperationGroup>().Query().Where(g => g.ProductId == productId).ToListAsync(ct);
        var links = await _uow.Repository<OperationComponent>().Query().Where(l => l.ProductId == productId).ToListAsync(ct);
        return new ImportRefs(
            components.GroupBy(c => c.ComponentName.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase),
            groups.GroupBy(g => g.GroupName.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase),
            groups.ToDictionary(g => g.OperationGroupId, g => g.GroupName),
            links);
    }

    /// <summary>Đọc các sheet từ file Excel; file hỏng thì trả lỗi validation.</summary>
    private Result<IReadOnlyList<OperationExcelSheetDto>> ParseSheets(Stream stream)
    {
        try
        {
            return Result<IReadOnlyList<OperationExcelSheetDto>>.Success(_excel.Parse(stream));
        }
        catch (InvalidDataException ex)
        {
            return Result<IReadOnlyList<OperationExcelSheetDto>>.Failure(ErrorCodes.OperationExcelInvalid, ex.Message, ResultKind.Validation);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException
                                       or InvalidOperationException or NotImplementedException)
        {
            return Result<IReadOnlyList<OperationExcelSheetDto>>.Failure(ErrorCodes.OperationExcelInvalid, Messages.OperationExcelInvalid,
                ResultKind.Validation);
        }
    }

    private sealed record CheckedRow(OperationExcelRowDto Raw, string? Error, decimal? ConvertedTime);

    /// <summary>Kiểm từng dòng và tính TGQĐ (DEV-ALL-213).</summary>
    private static List<CheckedRow> CheckRows(OperationExcelSheetDto sheet, IReadOnlyDictionary<byte, decimal> factors)
    {
        var duplicates = sheet.Rows.GroupBy(r => r.Stt).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        var manyFinals = sheet.Rows.Count(r => r.IsFinal) > 1;
        return sheet.Rows.Select(raw =>
        {
            var error = raw.ParseError ?? SttProblem(raw.Stt, duplicates)
                ?? (manyFinals && raw.IsFinal ? Messages.OperationImportManyFinals : null)
                ?? EditedRowProblem(raw, sheet, factors);
            decimal? converted = error is null
                ? OperationPricing.ConvertedTime(raw.StandardTimeSec!.Value, factors[raw.SkillLevel!.Value])
                : null;
            return new CheckedRow(raw, error, converted);
        }).ToList();
    }

    private static string? SttProblem(int stt, IReadOnlySet<int> duplicates) =>
        stt < 1 || stt > short.MaxValue ? Messages.OperationImportSttOutOfRange
        : duplicates.Contains(stt) ? $"Trùng STT {stt} trong file."
        : null;

    /// <summary>Lập kế hoạch cho từng dòng của sheet: lỗi / thêm mới / cập nhật / không đổi (chưa gồm đơn giá).</summary>
    private static List<PlannedRow> PlanRows(OperationExcelSheetDto sheet, IReadOnlyList<CheckedRow> checkedRows,
        IReadOnlyDictionary<string, Operation> byCode, ImportRefs? refs)
    {
        var rows = new List<PlannedRow>(checkedRows.Count);
        foreach (var (raw, error, converted) in checkedRows)
        {
            var code = CodeFor(raw.Stt);
            var (componentIds, componentNames, componentWarning) = ResolveComponents(raw, sheet, refs);
            var preview = new OperationImportRowDto(raw.RowNumber, raw.Stt, code, raw.Name, raw.SkillLevel,
                raw.StandardTimeSec, raw.Equipment, converted, null, ActionError, error,
                GroupName: sheet.HasGroupColumn ? raw.GroupName : null, ComponentNames: componentNames, Warning: componentWarning);
            if (error is not null)
            {
                rows.Add(new PlannedRow(preview, raw, null));
                continue;
            }

            byCode.TryGetValue(code, out var existing);
            var note = existing is null || refs is null ? null : ChangeNote(existing, raw, sheet, refs, componentIds);
            var action = existing is null ? ActionNew : IsSame(existing, raw) && note is null ? ActionUnchanged : ActionUpdate;
            rows.Add(new PlannedRow(preview with { Action = action, ChangeNote = note }, raw, existing, componentIds));
        }
        return rows;
    }

    private static bool IsPriced(PlannedRow row) => row.Existing is null || row.Existing.Status == OperationStatuses.Active;

    /// <summary>
    /// DEV-ALL-215: chia giá tổng cho mọi công đoạn may đang dùng của mã hàng sau lần nhập (dòng trong file và công đoạn đang có
    /// không bị xóa). Còn dòng lỗi hoặc công đoạn ngoài file thiếu bậc / TGCT thì chưa chia, vì thiếu dòng sẽ cho đơn giá sai.
    /// </summary>
    private static (IReadOnlyList<PlannedRow> Rows, RatePlan Plan) PlanPrices(IReadOnlyList<PlannedRow> rows,
        IReadOnlyList<Operation> keptOperations, IReadOnlyList<PieceRate> rates, IReadOnlyDictionary<byte, decimal> factors,
        PlanRequest request)
    {
        var fileCodes = rows.Select(r => r.Preview.OperationCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var outside = keptOperations.Where(o => o.Status == OperationStatuses.Active && o.TeamType == TeamTypes.Sewing
            && !fileCodes.Contains(o.OperationCode)).OrderBy(o => o.StationSequence).ToList();
        var incomplete = outside.Where(o => OperationPricing.ConvertedTimeOf(o, factors) is null).Select(o => o.OperationCode).ToList();
        var total = rows.Where(IsPriced).Sum(r => r.Preview.ConvertedTime ?? 0m)
            + outside.Sum(o => OperationPricing.ConvertedTimeOf(o, factors) ?? 0m);
        var unpriced = new RatePlan([], rates, false, total, incomplete.Count == 0 ? null
            : (ErrorCodes.ProductRateNotPriceable, string.Format(Messages.ProductRateOperationsIncomplete, string.Join(", ", incomplete))));
        if (request.TotalPrice is not { } price || incomplete.Count > 0 || rows.Count == 0
            || rows.Any(r => r.Preview.Action == ActionError))
            return (rows, unpriced);

        var priced = rows.Select(r => IsPriced(r) ? WithRate(r, OperationPricing.Rate(price, total, r.Preview.ConvertedTime!.Value))
            : r with { Preview = r.Preview with { RateAction = RateSkipped, RateNote = Messages.OperationNotActive } }).ToList();
        var outsideTargets = outside.Select(o => new RateTarget(o,
            OperationPricing.Rate(price, total, OperationPricing.ConvertedTimeOf(o, factors)!.Value))).ToList();
        return ApplyRateActions(priced, new RatePlan(outsideTargets, rates, false, total, null), request.EffectiveDate);
    }

    private static PlannedRow WithRate(PlannedRow row, decimal rate) => row with
    {
        Preview = rate > 0
            ? row.Preview with { Rate = rate }
            : row.Preview with { Action = ActionError, Error = Messages.OperationImportRateZero },
    };

    /// <summary>Giá không đổi thì không lập bảng mới; đổi thì kiểm vướng bảng chờ duyệt / đã duyệt và ghi hành động từng dòng.</summary>
    private static (IReadOnlyList<PlannedRow> Rows, RatePlan Plan) ApplyRateActions(
        IReadOnlyList<PlannedRow> rows, RatePlan plan, DateOnly date)
    {
        var targets = rows.Where(r => r.Preview.Rate is not null)
            .Select(r => new RateTarget(r.Existing ?? new Operation(), r.Preview.Rate!.Value)).Concat(plan.Outside).ToList();
        var changed = !ProductRateRules.IsUnchanged(targets, plan.Existing, date);
        var problem = changed ? ProductRateRules.Conflict(plan.Existing, date) : null;

        string ActionOf(PlannedRow r) =>
            r.Preview.Rate is null ? r.Preview.RateAction
            : !changed ? ActionUnchanged
            : problem is not null ? RateSkipped
            : plan.Existing.Any(x => x.OperationId == r.Existing?.OperationId && x.EffectiveDate == date) ? ActionUpdate
            : ActionNew;

        var result = rows.Select(r => r with { Preview = r.Preview with { RateAction = ActionOf(r) } }).ToList();
        return (result, plan with { IsChanged = changed, Problem = problem });
    }

    /// <summary>
    /// DEV-ALL-116: tên trong cột CHI TIẾT → chi tiết PANEL của mã hàng. Tên không có ở mã hàng hoặc là phụ liệu không chặn dòng: bỏ qua
    /// tên đó và trả cảnh báo (xem trước hiện chi tiết). Không có tên nào gắn được thì giữ nguyên bộ chi tiết đang có (ids = null).
    /// Trả (null, null, null) khi file không có cột.
    /// </summary>
    private static (IReadOnlyList<int>? Ids, IReadOnlyList<string>? Names, string? Warning) ResolveComponents(
        OperationExcelRowDto raw, OperationExcelSheetDto sheet, ImportRefs? refs)
    {
        if (!sheet.HasComponentColumn || refs is null || raw.ComponentNames is null) return (null, null, null);
        var ids = new List<int>();
        var names = new List<string>();
        var skipped = new List<string>();
        foreach (var name in raw.ComponentNames)
        {
            if (!refs.Components.TryGetValue(name, out var component))
                skipped.Add(string.Format(Messages.OperationImportComponentUnknown, name));
            else if (component.ComponentType != ComponentTypes.Panel)
                skipped.Add(string.Format(Messages.OperationImportComponentNotPanel, name));
            else if (!ids.Contains(component.ProductComponentId))
            {
                ids.Add(component.ProductComponentId);
                names.Add(component.ComponentName);
            }
        }
        var warning = skipped.Count == 0 ? null : string.Format(Messages.OperationImportComponentsSkipped, string.Join("; ", skipped));
        return ids.Count == 0 && skipped.Count > 0 ? (null, names, warning) : (ids, names, warning);
    }

    /// <summary>Mô tả thay đổi nhóm / chi tiết của công đoạn đã có, null khi không đổi (DEV-ALL-116).</summary>
    private static string? ChangeNote(Operation existing, OperationExcelRowDto raw, OperationExcelSheetDto sheet, ImportRefs refs,
        IReadOnlyList<int>? componentIds)
    {
        var parts = new List<string>();
        if (sheet.HasGroupColumn)
        {
            var current = existing.OperationGroupId is { } gid ? refs.GroupNameById.GetValueOrDefault(gid) : null;
            if (!string.Equals(current?.Trim(), raw.GroupName, StringComparison.OrdinalIgnoreCase))
                parts.Add(string.Format(Messages.OperationImportGroupChange, current ?? Messages.OperationImportNone,
                    raw.GroupName ?? Messages.OperationImportNone));
        }
        if (componentIds is not null)
        {
            var current = refs.Links.Where(l => l.OperationId == existing.OperationId).Select(l => l.ProductComponentId).ToHashSet();
            if (!current.SetEquals(componentIds))
            {
                string Names(IEnumerable<int> ids) => string.Join(", ", refs.Components.Values.Where(c => ids.Contains(c.ProductComponentId))
                    .Select(c => c.ComponentName)) is { Length: > 0 } s ? s : Messages.OperationImportNone;
                parts.Add(string.Format(Messages.OperationImportComponentChange, Names(current), Names(componentIds)));
            }
        }
        return parts.Count == 0 ? null : string.Join("; ", parts);
    }

    private static bool IsSame(Operation existing, OperationExcelRowDto raw) =>
        existing.OperationName == raw.Name && existing.StationSequence == raw.Stt
        && existing.SkillLevel == raw.SkillLevel && existing.StandardTimeSec == raw.StandardTimeSec;

    private static void ApplyImported(Operation operation, OperationImportRowDto row)
    {
        operation.OperationCode = row.OperationCode;
        operation.OperationName = row.OperationName!;
        operation.StationSequence = (short)row.Stt;
        operation.SkillLevel = row.SkillLevel;
        operation.StandardTimeSec = row.StandardTimeSec;
    }

    private static object RateSnapshot(PieceRate r) => new { r.OperationId, r.Rate, r.EffectiveDate, r.Status };

    /// <summary>Kiểm tra mã / thời gian chuẩn trước khi Trim (tránh NRE khi OperationCode null).</summary>
    private static Result? ValidateSaveFields(SaveOperationDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.OperationCode))
            return Result.Failure(ErrorCodes.OperationInvalid, Messages.Required("mã công đoạn"), ResultKind.Validation);
        if (dto.OperationCode.Trim().Length > OperationLimits.MaxOperationCodeLength)
            return Result.Failure(ErrorCodes.OperationInvalid, Messages.OperationCodeTooLong, ResultKind.Validation);
        if (dto.StandardTimeSec is <= 0)
            return Result.Failure(ErrorCodes.OperationInvalid, Messages.OperationStandardTimeInvalid, ResultKind.Validation);
        return null;
    }

    /// <summary>Mã / STT trùng trong mã hàng — báo rõ trước khi DB chặn.</summary>
    private async Task<Result?> CheckAsync(SaveOperationDto dto, string code, CancellationToken ct)
    {
        var duplicate = await Operations.AsNoTracking()
            .AnyAsync(o => o.ProductId == dto.ProductId && o.OperationCode == code, ct);
        if (duplicate) return Result.Failure(ErrorCodes.OperationCodeDuplicate, Messages.OperationCodeDuplicate);

        var duplicateSeq = await Operations.AsNoTracking()
            .AnyAsync(o => o.ProductId == dto.ProductId && o.StationSequence == dto.StationSequence, ct);
        return duplicateSeq
            ? Result.Failure(ErrorCodes.OperationSequenceDuplicate, Messages.OperationSequenceDuplicate)
            : null;
    }

    /// <summary>
    /// Tick công đoạn cuối ở công đoạn này thì công đoạn cuối đang dùng trước đó tự bỏ tick. Lưu ngay, vì chỉ mục UX_Operation_FinalStep
    /// không cho hai dòng cùng là công đoạn cuối trong một lô lệnh, mà EF ghi theo thứ tự khóa chứ không theo thứ tự gán.
    /// </summary>
    private async Task<List<Operation>> MoveFinalStepAsync(int productId, int? exceptId, CancellationToken ct)
    {
        var others = await Operations.Where(o => o.ProductId == productId && o.IsFinalStep
            && o.Status == OperationStatuses.Active && (exceptId == null || o.OperationId != exceptId)).ToListAsync(ct);
        foreach (var other in others)
        {
            other.IsFinalStep = false;
            _audit.Add(new AuditEntry(nameof(Operation), other.OperationId, AuditActions.Update,
                new { IsFinalStep = true }, new { IsFinalStep = false }));
        }
        if (others.Count > 0) await _uow.SaveChangesAsync();
        return others;
    }

    /// <summary>Phần đổi ảnh hưởng tới đơn giá của công đoạn đã có (bậc, TGCT) hoặc công đoạn cuối; rỗng nếu không đổi gì.</summary>
    private static List<string> ChangedPricingFields(Operation existing, OperationImportRowDto row, bool becomesFinal)
    {
        var changes = new List<string>();
        if (existing.SkillLevel != row.SkillLevel)
            changes.Add(string.Format(Messages.OperationEditSkill,
                existing.SkillLevel?.ToString() ?? Messages.OperationEditNone, row.SkillLevel?.ToString() ?? Messages.OperationEditNone));
        if (existing.StandardTimeSec != row.StandardTimeSec)
            changes.Add(string.Format(Messages.OperationEditTime,
                existing.StandardTimeSec?.ToString("0.##") ?? Messages.OperationEditNone,
                row.StandardTimeSec?.ToString("0.##") ?? Messages.OperationEditNone));
        if (becomesFinal) changes.Add(Messages.OperationEditFinalSet);
        return changes;
    }

    private static string OperationEditText(string code, string name, IEnumerable<string> changes) =>
        $"{code} {name}: {string.Join(", ", changes)}";

    /// <summary>Báo Admin kế toán vừa sửa công đoạn (bậc, TGCT, công đoạn cuối) để theo dõi bảng giá phải chia lại. Chỉ thêm thông báo, lưu cùng giao dịch.</summary>
    private async Task NotifyOperationEditedAsync(int productId, IReadOnlyList<string> edits, CancellationToken ct)
    {
        if (edits.Count == 0) return;
        var productCode = await _uow.Repository<Product>().Query().AsNoTracking()
            .Where(p => p.ProductId == productId).Select(p => p.ProductCode).FirstOrDefaultAsync(ct) ?? string.Empty;
        await _notifier.NotifyRoleAsync(RoleCodes.Admin, new NotificationMessage(NotificationSources.Production,
            Messages.NotifyOperationEditedTitle,
            string.Format(Messages.NotifyOperationEditedBody, productCode, string.Join("; ", edits)), null, null, null), ct);
    }

    /// <param name="alsoIgnore">Công đoạn sắp bị ngừng dùng trong cùng lần nhập (chế độ thay thế): không tính là công đoạn cuối đang có.</param>
    private Task<bool> FinalStepExistsAsync(int productId, int? exceptId, CancellationToken ct, IReadOnlyCollection<int>? alsoIgnore = null) =>
        Operations.AsNoTracking().AnyAsync(o => o.ProductId == productId && o.IsFinalStep
            && o.Status == OperationStatuses.Active && (exceptId == null || o.OperationId != exceptId)
            && (alsoIgnore == null || !alsoIgnore.Contains(o.OperationId)), ct);

    private static void Apply(Operation operation, SaveOperationDto dto, string code)
    {
        operation.OperationCode = code;
        operation.StationSequence = dto.StationSequence;
        operation.SkillLevel = dto.SkillLevel;
        operation.StandardTimeSec = dto.StandardTimeSec;
        ApplyEditable(operation, dto);
    }

    /// <summary>Các trường sửa tay được ở cả thêm và sửa công đoạn.</summary>
    private static void ApplyEditable(Operation operation, SaveOperationDto dto)
    {
        operation.OperationName = dto.OperationName.Trim();
        operation.TeamType = string.IsNullOrWhiteSpace(dto.TeamType) ? TeamTypes.Sewing : CodeText.ToCode(dto.TeamType);
        // Công đoạn đã ngừng: không đổi / không nhận tick công đoạn cuối (MoveFinalStep cũng bỏ qua).
        if (operation.Status == OperationStatuses.Active)
            operation.IsFinalStep = dto.IsFinalStep;
    }

    /// <summary>
    /// DEV-ALL-216: mã, thứ tự, bậc, thời gian chuẩn của công đoạn đã có chỉ đổi qua nhập Excel (đơn giá chia theo bậc và TGCT).
    /// </summary>
    private static bool ChangesImportedFields(Operation operation, SaveOperationDto dto) =>
        !string.Equals(operation.OperationCode, dto.OperationCode.Trim(), StringComparison.OrdinalIgnoreCase)
        || operation.StationSequence != dto.StationSequence
        || operation.SkillLevel != dto.SkillLevel
        || operation.StandardTimeSec != dto.StandardTimeSec;

    /// <summary>
    /// Nhóm công đoạn (gõ tên, chưa có thì tạo cho mã hàng) và các chi tiết vải công đoạn làm trên đó (nhiều–nhiều). Chi tiết phải
    /// là PANEL của cùng mã hàng (DEV-ALL-86: vải của chi tiết tra qua định mức, mỗi chi tiết một vải ở một màu – size); danh sách trống = không gắn chi tiết nào. <c>ComponentIds</c> null = giữ nguyên (cập nhật từ import Excel).
    /// </summary>
    private async Task<Result?> ApplyGroupAndComponentsAsync(Operation operation, SaveOperationDto dto, CancellationToken ct)
    {
        var groupName = dto.GroupName?.Trim();
        if (string.IsNullOrEmpty(groupName))
        {
            operation.OperationGroup = null;
            operation.OperationGroupId = null;
        }
        else
        {
            var group = await _uow.Repository<OperationGroup>().Query()
                .FirstOrDefaultAsync(g => g.ProductId == operation.ProductId && g.GroupName == groupName, ct);
            if (group is null)
            {
                group = new OperationGroup { ProductId = operation.ProductId, GroupName = groupName };
                await _uow.Repository<OperationGroup>().AddAsync(group);
            }
            operation.OperationGroup = group;
        }

        if (dto.ComponentIds is null) return null;
        var wanted = dto.ComponentIds.Distinct().ToList();
        var valid = await _uow.Repository<ProductComponent>().Query().AsNoTracking()
            .CountAsync(c => wanted.Contains(c.ProductComponentId) && c.ProductId == operation.ProductId
                             && c.ComponentType == ComponentTypes.Panel, ct);
        if (valid != wanted.Count)
            return Result.Failure(ErrorCodes.OperationInvalid, Messages.OperationComponentInvalid, ResultKind.Validation);

        var current = operation.OperationId == 0
            ? new List<OperationComponent>()
            : await _uow.Repository<OperationComponent>().Query().Where(c => c.OperationId == operation.OperationId).ToListAsync(ct);
        _uow.Repository<OperationComponent>().RemoveRange(current.Where(c => !wanted.Contains(c.ProductComponentId)).ToList());
        foreach (var id in wanted.Where(id => current.All(c => c.ProductComponentId != id)))
            operation.OperationComponents.Add(new OperationComponent { ProductComponentId = id, ProductId = operation.ProductId });
        return null;
    }

    private static object Snapshot(Operation o) => new
    {
        o.ProductId, o.OperationCode, o.OperationName, o.StationSequence, o.SkillLevel, o.StandardTimeSec,
        o.TeamType, o.IsFinalStep, o.Status,
    };
}
