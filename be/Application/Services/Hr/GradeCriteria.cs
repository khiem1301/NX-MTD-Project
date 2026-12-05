using System.Globalization;
using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>DEV-ALL-229: đọc / ghi chuỗi mốc % xét bậc lưu trong SystemSetting.</summary>
public static class GradeCriteria
{
    private const char Separator = ';';

    public static async Task<Dictionary<string, GradeCriterionDto>> LoadAsync(IUnitOfWork uow, CancellationToken ct)
    {
        var rows = await uow.Repository<SystemSetting>().Query().AsNoTracking()
            .Where(s => s.SettingKey.StartsWith(SettingKeys.GradeCriteriaPrefix)).ToListAsync(ct);
        return rows.Select(r => Parse(r.SettingKey[SettingKeys.GradeCriteriaPrefix.Length..], r.SettingValue))
            .ToDictionary(c => c.GradeCode);
    }

    public static string Format(GradeCriterionDto item) =>
        string.Join(Separator, Text(item.MinEfficiencyPercent), Text(item.MaxDefectRatePercent), Text(item.MaxAbsenceRatePercent));

    private static string Text(decimal? value) => value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;

    private static GradeCriterionDto Parse(string code, string value)
    {
        var parts = value.Split(Separator);
        decimal? Number(int i) => i < parts.Length
            && decimal.TryParse(parts[i], NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : null;
        return new GradeCriterionDto(code, Number(0), Number(1), Number(2));
    }
}
