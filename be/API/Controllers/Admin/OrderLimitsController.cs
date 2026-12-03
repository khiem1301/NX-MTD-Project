using Microsoft.AspNetCore.Mvc;
using NX_MTD.API.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;

namespace NX_MTD.API.Controllers.Admin;

/// <summary>DEV-ALL-228: Admin cấu hình trần nhập liệu đơn hàng.</summary>
public sealed class OrderLimitsController : AdminBaseController
{
    private readonly IOrderLimitService _limits;

    public OrderLimitsController(IOrderLimitService limits) => _limits = limits;

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) => this.ToResponse(await _limits.GetAsync(ct));

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] OrderLimitsDto dto, CancellationToken ct) =>
        this.ToResponse(await _limits.UpdateAsync(dto, ct));
}
