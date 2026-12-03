using Microsoft.AspNetCore.Mvc;
using NX_MTD.API.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;

namespace NX_MTD.API.Controllers.Admin;

/// <summary>DEV-ALL-213: Admin cấu hình hệ số quy đổi TGQĐ theo bậc, dùng khi Kế toán nhập công đoạn từ Excel.</summary>
public sealed class SkillFactorsController : AdminBaseController
{
    private readonly ISkillFactorService _factors;

    public SkillFactorsController(ISkillFactorService factors) => _factors = factors;

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) => this.ToResponse(await _factors.GetAsync(ct));

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] SkillFactorsDto dto, CancellationToken ct) =>
        this.ToResponse(await _factors.UpdateAsync(dto, ct));
}
