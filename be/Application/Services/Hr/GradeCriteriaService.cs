using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

public sealed class GradeCriteriaService : IGradeCriteriaService
{
    private const decimal MaxEfficiency = 1000m;
    private const decimal MaxPercent = 100m;
    private const string Description = "Mốc % xét bậc: hiệu suất tối thiểu;tỉ lệ lỗi tối đa;tỉ lệ nghỉ tối đa";

    private readonly IUnitOfWork _uow;
    private readonly IAuditLogService _audit;
    private readonly IClock _clock;

    public GradeCriteriaService(IUnitOfWork uow, IAuditLogService audit, IClock clock)
    {
        _uow = uow; _audit = audit; _clock = clock;
    }

    public async Task<Result<List<GradeCriterionDto>>> GetAsync(CancellationToken ct)
    {
        var saved = await GradeCriteria.LoadAsync(_uow, ct);
        var codes = await ActiveCodesAsync(ct);
        return Result<List<GradeCriterionDto>>.Success(
            codes.Select(c => saved.GetValueOrDefault(c) ?? new GradeCriterionDto(c, null, null)).ToList());
    }

    public async Task<Result<List<GradeCriterionDto>>> UpdateAsync(IReadOnlyList<GradeCriterionDto> items, CancellationToken ct)
    {
        if (items.Any(i => i.MinEfficiencyPercent is < 0 or > MaxEfficiency || i.MaxDefectRatePercent is < 0 or > MaxPercent
                || i.MaxAbsenceRatePercent is < 0 or > MaxPercent))
            return Result<List<GradeCriterionDto>>.Failure(ErrorCodes.CommonValidation, Messages.GradeCriteriaInvalid, ResultKind.Validation);
        var codes = await ActiveCodesAsync(ct);
        if (items.Any(i => !codes.Contains(i.GradeCode)))
            return Result<List<GradeCriterionDto>>.Failure(ErrorCodes.GradeInvalid, Messages.GradeCodeInvalid, ResultKind.Validation);

        var before = await GradeCriteria.LoadAsync(_uow, ct);
        foreach (var item in items) await SaveAsync(item, ct);
        _audit.Add(new AuditEntry(nameof(SystemSetting), 0, AuditActions.Update, before.Values.ToList(), items, "Cấu hình mốc % xét bậc"));
        await _uow.SaveChangesAsync();
        var result = await GetAsync(ct);
        return Result<List<GradeCriterionDto>>.Success(result.Data!, Messages.Saved);
    }

    private Task<List<string>> ActiveCodesAsync(CancellationToken ct) =>
        _uow.Repository<GradeLevelCode>().Query().AsNoTracking().Where(c => c.Status == GradeCodes.Active)
            .Select(c => c.GradeCode).OrderBy(c => c).ToListAsync(ct);

    private async Task SaveAsync(GradeCriterionDto item, CancellationToken ct)
    {
        var key = SettingKeys.GradeCriteriaPrefix + item.GradeCode;
        var row = await _uow.Repository<SystemSetting>().Query().FirstOrDefaultAsync(s => s.SettingKey == key, ct);
        if (row is null)
        {
            await _uow.Repository<SystemSetting>().AddAsync(new SystemSetting
            {
                SettingKey = key, SettingValue = GradeCriteria.Format(item), Description = Description, UpdatedAt = _clock.Now,
            });
            return;
        }
        row.SettingValue = GradeCriteria.Format(item);
        row.UpdatedAt = _clock.Now;
    }
}
