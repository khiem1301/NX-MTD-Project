using Microsoft.AspNetCore.Mvc;
using NX_MTD.API.Common;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;

namespace NX_MTD.API.Controllers.Manager;

/// <summary>UC39: Quản đốc xác nhận (tăng tồn NVL) hoặc trả lại phiếu nhập.</summary>
public sealed class MaterialReceiptsController : ManagerBaseController
{
    private readonly IMaterialReceiptService _receipts;
    private readonly ICurrentUser _user;

    public MaterialReceiptsController(IMaterialReceiptService receipts, ICurrentUser user)
    {
        _receipts = receipts; _user = user;
    }

    [HttpGet]
    public async Task<IActionResult> GetPaged([FromQuery] MaterialReceiptQuery query, CancellationToken ct) =>
        this.ToResponse(await _receipts.GetPagedAsync(query, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct) =>
        this.ToResponse(await _receipts.GetByIdAsync(id, ct));

    /// <summary>Xuất Excel phiếu nhập để in (TH-16).</summary>
    [HttpGet("{id:int}/excel")]
    public async Task<IActionResult> ExportExcel(int id,
        [FromServices] IWarehouseDocumentExportService exports, CancellationToken ct) =>
        this.ToExcelFile(await exports.ExportReceiptAsync(id, ct));

    [HttpPost("{id:int}/confirm")]
    public async Task<IActionResult> Confirm(int id, CancellationToken ct)
    {
        var result = await _receipts.ConfirmAsync(id, _user.EmployeeId, ct);
        if (!result.IsSuccess) return this.ToResponse(result);
        // Phiếu có hàng thiếu: trả kèm mã yêu cầu xử lý thiếu NVL vừa sinh ra để màn hình mở thẳng.
        var detail = await _receipts.GetByIdAsync(id, ct);
        return this.ToResponse(Result<object>.Success(new { shortDeliveryRequestId = detail.Data?.ShortDeliveryRequestId }, result.Message));
    }

    [HttpPost("{id:int}/return")]
    public async Task<IActionResult> Return(int id, [FromBody] ReasonDto dto, CancellationToken ct) =>
        this.ToResponse(await _receipts.ReturnAsync(id, dto, ct));
}
