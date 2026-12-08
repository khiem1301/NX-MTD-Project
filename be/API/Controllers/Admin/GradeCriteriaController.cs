using Microsoft.AspNetCore.Mvc;
using NX_MTD.API.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;

namespace NX_MTD.API.Controllers.Admin;

/// <summary>DEV-ALL-229: Admin cấu hình mốc % xét bậc thợ.</summary>
public sealed class GradeCriteriaController : AdminBaseController
{
    private readonly IGradeCriteriaService _criteria;

    public GradeCriteriaController(IGradeCriteriaService criteria) => _criteria = criteria;

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) => this.ToResponse(await _criteria.GetAsync(ct));

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] List<GradeCriterionDto> items, CancellationToken ct) =>
        this.ToResponse(await _criteria.UpdateAsync(items, ct));
}
