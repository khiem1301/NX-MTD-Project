using Microsoft.EntityFrameworkCore;
using NX_MTD.Application.Common;
using NX_MTD.Application.Interfaces;
using NX_MTD.Domain.Constants;
using NX_MTD.Domain.Entities;

namespace NX_MTD.Application.Services;

/// <summary>
/// Đơn Chấm công bù (DEV-ALL-249): tổ trưởng chọn nhân viên của tổ, mã nhân viên và giờ vào / ra chung nằm trong nội dung đơn
/// (<see cref="AttendanceCorrectionContent"/>). Đơn không có dòng chi tiết. Nội dung viết tay kiểu cũ (không có dòng "Nhân viên:")
/// vẫn được nhận để không chặn đơn đã có và các luồng tạo đơn khác; Kế toán chọn nhân viên tay cho những đơn đó.
/// </summary>
public sealed class AttendanceCorrectionRequestHandler : IRequestTypeHandler
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUser _user;
    private readonly IClock _clock;

    public AttendanceCorrectionRequestHandler(IUnitOfWork uow, ICurrentUser user, IClock clock)
    {
        _uow = uow;
        _user = user;
        _clock = clock;
    }

    public string RequestType => RequestTypes.AttendanceCorrection;

    public bool AllowManualComplete => true;

    public async Task<Result> ValidateAsync(RequestDraft draft, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(draft);
        if (draft.Lines.Count > 0) return Invalid(Messages.AttendanceCorrectionNoLines, ErrorCodes.RequestLinesInvalid);

        var content = AttendanceCorrectionContent.TryParse(draft.Content);
        if (content is null) return Result.Success();

        if (draft.TargetDate is not { } workDate || workDate > _clock.Today) return Invalid(Messages.AttendanceCorrectionDateInvalid);
        if (content.EmployeeCodes.Count == 0) return Invalid(Messages.AttendanceCorrectionNoEmployee);
        if (content.EmployeeCodes.Count > AttendanceCorrectionContent.MaxEmployees)
            return Invalid(string.Format(Messages.AttendanceCorrectionTooMany, AttendanceCorrectionContent.MaxEmployees));
        if (content.CheckIn is null && content.CheckOut is null) return Invalid(Messages.AttendanceAdjustmentNoTime);
        if (content.CheckIn is { } checkIn && content.CheckOut is { } checkOut && checkOut <= checkIn)
            return Invalid(Messages.AttendanceCorrectionTimeOrder);

        var found = await _uow.Repository<Employee>().Query()
            .Where(e => content.EmployeeCodes.Contains(e.EmployeeCode))
            .Select(e => new { e.EmployeeCode, e.TeamId, e.Status })
            .ToListAsync(ct);
        var valid = found.Where(e => e.Status == RecordStatus.Active && e.TeamId is not null && e.TeamId == _user.TeamId)
            .Select(e => e.EmployeeCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var invalid = content.EmployeeCodes.Where(code => !valid.Contains(code)).ToList();
        return invalid.Count == 0
            ? Result.Success()
            : Invalid(string.Format(Messages.AttendanceCorrectionEmployeeInvalid, string.Join(", ", invalid)));
    }

    public Task<Result> OnStatusChangedAsync(Request request, string oldStatus, CancellationToken ct) =>
        Task.FromResult(Result.Success());

    private static Result Invalid(string message, string code = ErrorCodes.CommonValidation) =>
        Result.Failure(code, message, ResultKind.Validation);
}
