using Microsoft.AspNetCore.Mvc;
using NX_MTD.API.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;

namespace NX_MTD.API.Controllers.Accountant;

/// <summary>DEV-ALL-215 (UC25) — Kế toán đặt giá tổng cho mã hàng (chia theo công đoạn) và gửi Admin duyệt cả bảng giá.</summary>
public sealed class ProductRatesController : AccountantBaseController
{
    private readonly IProductRateService _rates;

    private readonly IProductRateBudgetService _budget;

    public ProductRatesController(IProductRateService rates, IProductRateBudgetService budget)
    {
        _rates = rates;
        _budget = budget;
    }

    /// <summary>DEV-ALL-224: giá tổng này có vượt mức trả công của mã hàng không.</summary>
    [HttpGet("budget-check")]
    public async Task<IActionResult> CheckBudget([FromQuery] int productId, [FromQuery] decimal totalPrice, CancellationToken ct) =>
        this.ToResponse(await _budget.CheckAsync(productId, totalPrice, ct));

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] ProductRateQuery query, CancellationToken ct) =>
        this.ToResponse(await _rates.ListAsync(query, ct));

    [HttpGet("items")]
    public async Task<IActionResult> ListItems([FromQuery] ProductRateItemsQuery query, CancellationToken ct) =>
        this.ToResponse(await _rates.ListItemsAsync(query, ct));

    [HttpPut]
    public async Task<IActionResult> Set([FromBody] SetProductRateDto dto, CancellationToken ct) =>
        this.ToResponse(await _rates.SetAsync(dto, ct));

    [HttpPost("submit")]
    public async Task<IActionResult> Submit([FromBody] ProductRateKeyDto dto, CancellationToken ct) =>
        this.ToResponse(await _rates.SubmitAsync(dto, ct));
}
