using Microsoft.AspNetCore.Mvc;
using NX_MTD.API.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;

namespace NX_MTD.API.Controllers.Admin;

/// <summary>UC26 (KI-01) — Admin xem lịch sử đơn giá của công đoạn (không thấy Nháp). Duyệt theo mã hàng ở ProductRatesController.</summary>
public sealed class PieceRatesController : AdminBaseController
{
    private readonly IPieceRateService _rates;

    public PieceRatesController(IPieceRateService rates) => _rates = rates;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] PieceRateQuery query, CancellationToken ct) =>
        this.ToResponse(await _rates.ListAsync(query, ct, includeDraft: false));
}
