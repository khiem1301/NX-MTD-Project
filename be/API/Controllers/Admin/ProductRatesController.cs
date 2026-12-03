using Microsoft.AspNetCore.Mvc;
using NX_MTD.API.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;

namespace NX_MTD.API.Controllers.Admin;

/// <summary>DEV-ALL-215 (UC26) — Admin duyệt hoặc từ chối cả bảng giá của mã hàng. Không thấy bảng Nháp.</summary>
public sealed class ProductRatesController : AdminBaseController
{
    private readonly IProductRateService _rates;

    public ProductRatesController(IProductRateService rates) => _rates = rates;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] ProductRateQuery query, CancellationToken ct) =>
        this.ToResponse(await _rates.ListAsync(query, ct, includeDraft: false));

    [HttpGet("items")]
    public async Task<IActionResult> ListItems([FromQuery] ProductRateItemsQuery query, CancellationToken ct) =>
        this.ToResponse(await _rates.ListItemsAsync(query, ct));

    [HttpPost("approve")]
    public async Task<IActionResult> Approve([FromBody] ApproveProductRateDto dto, CancellationToken ct) =>
        this.ToResponse(await _rates.ApproveAsync(dto, ct));

    [HttpPost("reject")]
    public async Task<IActionResult> Reject([FromBody] RejectProductRateDto dto, CancellationToken ct) =>
        this.ToResponse(await _rates.RejectAsync(dto, ct));
}
