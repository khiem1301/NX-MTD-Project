using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;

namespace NX_MTD.Application.Interfaces;

/// <summary>DEV-ALL-229: Admin cấu hình mốc % xét bậc thợ.</summary>
public interface IGradeCriteriaService
{
    Task<Result<List<GradeCriterionDto>>> GetAsync(CancellationToken ct);
    Task<Result<List<GradeCriterionDto>>> UpdateAsync(IReadOnlyList<GradeCriterionDto> items, CancellationToken ct);
}
