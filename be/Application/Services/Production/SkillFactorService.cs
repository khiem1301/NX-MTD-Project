using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>DEV-ALL-213: Admin xem và đổi hệ số TGQĐ theo bậc. Đơn giá đã nhập trước đó giữ nguyên.</summary>
public sealed class SkillFactorService : ISkillFactorService
{
    private const string SettingDescription = "Hệ số quy đổi TGQĐ theo bậc thợ khi nhập công đoạn từ Excel";

    private readonly IUnitOfWork _uow;
    private readonly IAuditLogService _audit;
    private readonly IClock _clock;

    public SkillFactorService(IUnitOfWork uow, IAuditLogService audit, IClock clock)
    {
        _uow = uow; _audit = audit; _clock = clock;
    }

    public static IReadOnlyList<SkillFactorDto> ToDtos(IReadOnlyDictionary<byte, decimal> factors) =>
        factors.OrderBy(f => f.Key).Select(f => new SkillFactorDto(f.Key, f.Value)).ToList();

    public async Task<Result<SkillFactorsDto>> GetAsync(CancellationToken ct) =>
        Result<SkillFactorsDto>.Success(new SkillFactorsDto(ToDtos(await SkillFactorStore.LoadAsync(_uow, ct))));

    public async Task<Result<SkillFactorsDto>> UpdateAsync(SkillFactorsDto dto, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var before = (await GetAsync(ct)).Data!;
        var after = new SkillFactorsDto(dto.Factors.OrderBy(f => f.SkillLevel).ToList());
        await SaveAsync(SkillFactorStore.Format(after.Factors.Select(f => KeyValuePair.Create(f.SkillLevel, f.Factor))), ct);
        _audit.Add(new AuditEntry(nameof(SystemSetting), 0, AuditActions.Update, before, after, SettingDescription));
        await _uow.SaveChangesAsync();
        return Result<SkillFactorsDto>.Success(after, Messages.SkillFactorsSaved);
    }

    private async Task SaveAsync(string value, CancellationToken ct)
    {
        var row = await _uow.Repository<SystemSetting>().Query()
            .FirstOrDefaultAsync(s => s.SettingKey == SettingKeys.OperationSkillFactors, ct);
        if (row is null)
        {
            await _uow.Repository<SystemSetting>().AddAsync(new SystemSetting
            {
                SettingKey = SettingKeys.OperationSkillFactors, SettingValue = value, Description = SettingDescription,
                UpdatedAt = _clock.Now,
            });
            return;
        }
        row.SettingValue = value;
        row.UpdatedAt = _clock.Now;
    }
}
