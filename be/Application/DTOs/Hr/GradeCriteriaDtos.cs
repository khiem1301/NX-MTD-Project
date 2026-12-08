namespace NX_MTD.Application.DTOs;

/// <summary>DEV-ALL-229: mốc % của một bậc; null = không đặt mốc.</summary>
public sealed record GradeCriterionDto(string GradeCode, decimal? MinEfficiencyPercent, decimal? MaxDefectRatePercent,
    decimal? MaxAbsenceRatePercent = null);
