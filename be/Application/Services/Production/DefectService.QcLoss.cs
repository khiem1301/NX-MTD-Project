using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.DTOs;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// DEV-ALL-212: phiếu "QA/QC làm mất" — tổ trưởng ghi lỗi cho nhân viên QA/QC làm mất sản phẩm hoàn thiện của tổ. Phiếu không có công
/// đoạn và không trừ tiền; trừ sản phẩm hoàn thiện của tổ bằng một dòng <see cref="QcBatch"/> âm gắn với phiếu, nên mọi chỗ cộng số
/// QC (KPI, còn bàn giao được, tiến độ đơn) tự trừ đúng. Không vượt số hoàn thiện tổ đang giữ sau khi QA/QC kiểm. Chỉ báo cho QA/QC.
/// </summary>
public sealed partial class DefectService
{
    private IQueryable<QcBatch> QcBatches => _uow.Repository<QcBatch>().Query();

    private async Task<Result<int>> CreateQcLossAsync(CreateDefectDto dto, int teamId, DefectInput input, CancellationToken ct)
    {
        var refs = await ValidateReferencesAsync(dto.OrderLineId, 0, dto.ResponsibleWorkerId, dto.WorkDate, teamId, ct, qcLoss: true);
        if (refs.Failure is not null) return refs.Failure;
        var inspector = refs.Worker!;

        var holding = await _guard.ComputeTeamFinishedHoldingAsync(teamId, dto.OrderLineId, null, ct);
        if (dto.Quantity > holding) return Invalid(string.Format(Messages.DefectQcLossExceeds, dto.Quantity, holding));

        var defect = await BuildDefectAsync(dto, teamId, input, null, ct);
        defect.OperationId = null;
        return await _uow.InTransactionAsync(async () =>   // dòng QC âm cần DefectRecordId nên lưu phiếu trước
        {
            await _uow.Repository<DefectRecord>().AddAsync(defect);
            await _uow.SaveChangesAsync();
            await _uow.Repository<QcBatch>().AddAsync(await NewLossBatchAsync(defect, inspector.EmployeeId, ct));
            _audit.Add(new AuditEntry(nameof(DefectRecord), defect.DefectRecordId, AuditActions.Insert, null, Snapshot(defect)));
            NotifyInspector([inspector.EmployeeId], defect);
            await _uow.SaveChangesAsync();
            return Result<int>.Success(defect.DefectRecordId, Messages.DefectSaved);
        });
    }

    private async Task<Result> UpdateQcLossAsync(DefectRecord defect, UpdateDefectDto dto, DefectInput input, string? reason,
        CancellationToken ct)
    {
        if (defect.DefectType != DefectTypes.QcLoss || input.Type != DefectTypes.QcLoss)
            return Result.Failure(ErrorCodes.DefectInvalid, Messages.DefectQcLossTypeLocked, ResultKind.Validation);
        var refs = await ValidateReferencesAsync(defect.OrderLineId, 0, dto.ResponsibleWorkerId, defect.WorkDate, defect.SewingTeamId, ct,
            qcLoss: true);
        if (refs.Failure is not null) return refs.Failure;

        if (defect.ShiftCode == input.Shift && defect.ResponsibleWorkerId == dto.ResponsibleWorkerId
            && defect.Quantity == dto.Quantity && defect.ReasonNote == input.Note)
            return Result.Failure(ErrorCodes.DefectInvalid, Messages.DefectNothingChanged, ResultKind.Validation);

        // Trần tính không kể dòng âm của chính phiếu này, để sửa giảm / tăng nhẹ vẫn hợp lệ.
        var holding = await _guard.ComputeTeamFinishedHoldingAsync(defect.SewingTeamId, defect.OrderLineId, defect.DefectRecordId, ct);
        if (dto.Quantity > holding)
            return Result.Failure(ErrorCodes.DefectInvalid, string.Format(Messages.DefectQcLossExceeds, dto.Quantity, holding),
                ResultKind.Validation);

        var batch = await QcBatches.FirstOrDefaultAsync(b => b.DefectRecordId == defect.DefectRecordId, ct);
        var before = Snapshot(defect);
        var previousInspector = defect.ResponsibleWorkerId;
        _uow.Repository<DefectRecord>().SetOriginalRowVersion(defect, dto.RowVer);
        defect.ShiftCode = input.Shift; defect.ResponsibleWorkerId = dto.ResponsibleWorkerId; defect.Quantity = dto.Quantity;
        defect.DefectReasonCode = input.ReasonCode; defect.ReasonNote = input.Note; defect.UpdatedAt = _clock.Now;
        if (batch is null)
            await _uow.Repository<QcBatch>().AddAsync(await NewLossBatchAsync(defect, dto.ResponsibleWorkerId, ct));
        else
        {
            batch.FinishedQty = -dto.Quantity;
            batch.InspectorId = dto.ResponsibleWorkerId;
            batch.UpdatedAt = defect.UpdatedAt;
        }
        _audit.Add(new AuditEntry(nameof(DefectRecord), defect.DefectRecordId, AuditActions.Update, before, Snapshot(defect), reason));
        NotifyInspector(new[] { previousInspector, dto.ResponsibleWorkerId }.Distinct().ToList(), defect);
        await _uow.SaveChangesAsync();
        return Result.Success(Messages.DefectUpdated);
    }

    /// <summary>Hủy phiếu: bỏ dòng QC âm để trả lại sản phẩm hoàn thiện đã trừ.</summary>
    private async Task RemoveQcLossBatchAsync(int defectRecordId, CancellationToken ct)
    {
        var batch = await QcBatches.FirstOrDefaultAsync(b => b.DefectRecordId == defectRecordId, ct);
        if (batch is not null) _uow.Repository<QcBatch>().Remove(batch);
    }

    /// <summary>
    /// Dòng QC âm của phiếu: cùng ngày / tổ / dòng đơn, người kiểm là QA/QC làm mất, giờ là lúc lập phiếu (tăng dần từng giây nếu trùng
    /// khóa duy nhất ngày – ca – giờ – tổ – dòng đơn).
    /// </summary>
    private async Task<QcBatch> NewLossBatchAsync(DefectRecord defect, int inspectorId, CancellationToken ct)
    {
        var shift = defect.ShiftCode ?? ShiftCodes.Morning;
        var now = _clock.Now;
        var time = TimeOnly.FromDateTime(new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond));
        var taken = await QcBatches.AsNoTracking()
            .Where(b => b.WorkDate == defect.WorkDate && b.ShiftCode == shift && b.SewingTeamId == defect.SewingTeamId
                        && b.OrderLineId == defect.OrderLineId)
            .Select(b => b.BatchTime).ToListAsync(ct);
        while (taken.Contains(time)) time = time.Add(TimeSpan.FromSeconds(1));
        return new QcBatch
        {
            WorkDate = defect.WorkDate, ShiftCode = shift, BatchTime = time, SewingTeamId = defect.SewingTeamId,
            OrderLineId = defect.OrderLineId, FinishedQty = -defect.Quantity, InspectorId = inspectorId,
            EditDeadline = defect.EditDeadline, DefectRecordId = defect.DefectRecordId,
        };
    }

    /// <summary>Chỉ báo cho QA/QC bị ghi lỗi; thông báo không chặn lưu phiếu.</summary>
    private void NotifyInspector(IReadOnlyCollection<int> inspectorIds, DefectRecord defect)
    {
        try
        {
            _notifier.NotifyEmployees(inspectorIds, new NotificationMessage(NotificationSources.Production, Messages.NotifyQcLossTitle,
                string.Format(Messages.NotifyQcLossBody, defect.Quantity, defect.WorkDate.ToString("dd/MM/yyyy"), defect.DefectCode,
                    defect.ReasonNote),
                null, nameof(DefectRecord), defect.DefectRecordId));
        }
        catch
        {
            // Thông báo không chặn lưu phiếu (FCM / DB notify lệch).
        }
    }
}
