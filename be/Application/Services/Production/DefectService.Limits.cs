using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// Trần số lượng của phiếu lỗi đang nhập (cùng công thức với kiểm khi lưu) để form báo lỗi ngay lúc nhập:
/// Rework / Scrap = hàng đang trên chuyền của tổ (khi sửa thì cộng phần chính phiếu đang giữ), Nhập sai sản lượng = sản lượng công
/// nhân đã nhập trong ngày trừ các lần nhập sai khác, QA/QC làm mất = SP hoàn thiện tổ đang giữ sau khi QA/QC kiểm (DEV-ALL-212).
/// </summary>
public sealed partial class DefectService
{
    public async Task<Result<DefectLimitDto>> GetLimitAsync(DefectLimitQuery query, CancellationToken ct)
    {
        var existing = query.ExceptDefectId is { } id
            ? await Defects.AsNoTracking().FirstOrDefaultAsync(d => d.DefectRecordId == id, ct)
            : null;
        if (query.ExceptDefectId is not null && (existing is null || !CanSeeTeam(existing.SewingTeamId))) return Fail.NotFound<DefectLimitDto>();

        var teamId = existing?.SewingTeamId;
        if (teamId is null)
        {
            var team = _guard.ResolveSewingTeam(null);
            if (!team.IsSuccess) return Fail.As<DefectLimitDto>(team);
            teamId = team.Data;
        }

        var type = CodeText.ToCode(query.DefectType ?? string.Empty);
        if (query.OrderLineId <= 0 || !DefectTypes.All.Contains(type))
            return Result<DefectLimitDto>.Success(new DefectLimitDto(null, string.Empty));

        return Result<DefectLimitDto>.Success(type switch
        {
            DefectTypes.QcLoss => new DefectLimitDto(
                await _guard.ComputeTeamFinishedHoldingAsync(teamId.Value, query.OrderLineId, existing?.DefectRecordId, ct),
                Messages.DefectLimitHolding),
            DefectTypes.OutputError => await OutputErrorLimitAsync(query, ct),
            _ => await OnLineLimitAsync(teamId.Value, query.OrderLineId, type, existing, ct),
        });
    }

    /// <summary>Rework / Scrap: hàng đang trên chuyền; sửa phiếu cùng loại (Scrap) hoặc Rework thì cộng lại số của chính phiếu.</summary>
    private async Task<DefectLimitDto> OnLineLimitAsync(int teamId, int orderLineId, string type, DefectRecord? existing, CancellationToken ct)
    {
        var onLine = (await _guard.ComputeOnLineAsync(teamId, orderLineId, null, ct)).OnLine;
        var own = existing is null || existing.Status == DefectStatuses.Cancelled ? 0 : type switch
        {
            DefectTypes.Scrap => existing.DefectType == DefectTypes.Scrap ? existing.Quantity : 0,
            _ => existing.DefectType == DefectTypes.OutputError ? 0 : existing.Quantity,
        };
        return new DefectLimitDto(onLine + own, Messages.DefectLimitOnLine);
    }

    /// <summary>Nhập sai sản lượng: cần ngày, công đoạn và công nhân; chưa đủ thì chưa có trần.</summary>
    private async Task<DefectLimitDto> OutputErrorLimitAsync(DefectLimitQuery query, CancellationToken ct)
    {
        if (query.WorkDate is not { } date || query.OperationId is not { } operationId || query.ResponsibleWorkerId is not { } workerId)
            return new DefectLimitDto(null, Messages.DefectLimitOutput);
        var (output, deducted) = await OutputErrorTotalsAsync(date, workerId, query.OrderLineId, operationId, query.ExceptDefectId, ct);
        return new DefectLimitDto(Math.Max(0, output - deducted), Messages.DefectLimitOutput);
    }
}
