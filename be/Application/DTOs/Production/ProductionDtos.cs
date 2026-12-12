using NX_MTD.Application.Common;

namespace NX_MTD.Application.DTOs;

// ================= KI-01: công đoạn + đơn giá (UC25, UC26) =================

/// <summary>
/// CurrentRate = đơn giá đã duyệt đang hiệu lực hôm nay. NextRate = đơn giá mới nhất (theo ngày hiệu lực) nếu nó chưa
/// thành đơn giá hiện hành: Nháp, Chờ duyệt, Bị từ chối, hoặc đã duyệt nhưng chưa tới ngày hiệu lực; null nếu không có.
/// UpcomingRate = đơn giá đã duyệt, chưa tới ngày hiệu lực, có ngày hiệu lực gần nhất (cột Đơn giá chỉ hiện bản này).
/// </summary>
public sealed record OperationDto(
    int OperationId, int ProductId, string ProductCode, string OperationCode, string OperationName,
    short StationSequence, byte? SkillLevel, decimal? StandardTimeSec, string TeamType, bool IsFinalStep,
    string Status, decimal? CurrentRate, OperationRateDto? NextRate = null,
    int? OperationGroupId = null, string? GroupName = null, IReadOnlyList<int>? ComponentIds = null,
    OperationRateDto? UpcomingRate = null);

/// <summary>Nhóm công đoạn của mã hàng; <c>OperationCount</c> tính cả công đoạn đã ngừng dùng.</summary>
public sealed record OperationGroupDto(int OperationGroupId, string GroupName, int OperationCount);

public sealed record CreateOperationGroupDto(int ProductId, string GroupName);

public sealed record RenameOperationGroupDto(string GroupName);

/// <summary>Xếp nhiều công đoạn vào một nhóm; <c>OperationGroupId</c> null là bỏ nhóm.</summary>
public sealed record SetOperationsGroupDto(int ProductId, IReadOnlyList<int> OperationIds, int? OperationGroupId);

public sealed record OperationRateDto(int PieceRateId, decimal Rate, DateOnly EffectiveDate, string Status, string? RejectReason);

/// <summary>TeamType nhận PascalCase "Sewing" | "Cutting" (mặc định Sewing).</summary>
public sealed record SaveOperationDto(
    int ProductId, string OperationCode, string OperationName, short StationSequence, byte? SkillLevel,
    decimal? StandardTimeSec, string? TeamType, bool IsFinalStep, string? GroupName = null,
    IReadOnlyList<int>? ComponentIds = null);

public sealed record PieceRateDto(
    int PieceRateId, int OperationId, string OperationCode, string OperationName, int ProductId, string ProductCode,
    decimal Rate, DateOnly EffectiveDate, string Status, DateTime? SubmittedAt, DateTime? ApprovedAt,
    string? ApprovalNote, string? RejectReason);

public sealed record PieceRateQuery : PageQuery
{
    public int? OperationId { get; init; }
    public int? ProductId { get; init; }

    /// <summary>PascalCase, vd. "PendingApproval".</summary>
    public string? Status { get; init; }
}

// ---------- DEV-ALL-215: bảng giá của mã hàng (mọi đơn giá cùng ngày hiệu lực) ----------

public sealed record ProductRateDto(
    int ProductId, string ProductCode, DateOnly EffectiveDate, string Status, int OperationCount, decimal TotalRate,
    DateTime? SubmittedAt, DateTime? ApprovedAt, string? ApprovalNote, string? RejectReason);

public sealed record ProductRateQuery : PageQuery
{
    public int? ProductId { get; init; }

    /// <summary>PascalCase, vd. "PendingApproval".</summary>
    public string? Status { get; init; }
}

/// <summary>Đơn giá từng công đoạn của một bảng giá.</summary>
public sealed record ProductRateItemsQuery
{
    public int ProductId { get; init; }
    public DateOnly EffectiveDate { get; init; }
    public string Status { get; init; } = string.Empty;
}

/// <summary>DEV-ALL-224: chỉ trả cờ vượt mức, không trả đơn giá CMT / tỷ lệ (tầng mật).</summary>
public sealed record ProductRateBudgetCheckDto(bool IsOverBudget, bool IsAboveValue = false);

public sealed record SetProductRateDto(int ProductId, decimal TotalPrice, DateOnly EffectiveDate, bool Submit);

public sealed record ProductRateKeyDto(int ProductId, DateOnly EffectiveDate);

public sealed record ApproveProductRateDto(int ProductId, DateOnly EffectiveDate, string? Note);

public sealed record RejectProductRateDto(int ProductId, DateOnly EffectiveDate, string Reason);

/// <summary>Đơn giá hiệu lực đã duyệt tại một ngày: dùng để khóa vào sản lượng / Scrap.</summary>
public sealed record EffectivePieceRate(int PieceRateId, decimal Rate);

// ================= KI-03: phân công công đoạn (UC52) =================

public sealed record OperationAssignmentDto(
    int OperationAssignmentId, int OrderId, int OperationId, string OperationCode, string OperationName,
    int ProductId, string ProductCode, int WorkerId, string WorkerCode, string WorkerName, DateOnly ValidFrom,
    decimal? UnitRate = null, bool RateApproved = false);

public sealed record AssignOperationDto(int OrderId, int OperationId, int WorkerId);

/// <summary>Một công nhân làm nhiều công đoạn: phân công một lần, hợp lệ hết mới lưu.</summary>
public sealed record AssignOperationsDto(int OrderId, int WorkerId, IReadOnlyList<int> OperationIds);

/// <summary>Đổi phân công = đóng dòng cũ rồi mở dòng mới cho người khác (giữ lịch sử).</summary>
public sealed record ReplaceAssignmentDto(int NewWorkerId);

/// <summary>Chép phân công đang hiệu lực của tổ từ đơn cũ sang đơn mới (cùng công đoạn / mã hàng).</summary>
public sealed record CopyAssignmentsDto(int FromOrderId, int ToOrderId);

// ================= KI-04 + KI-11: sản lượng cuối ca (UC55) =================

/// <summary>Một dòng lưới: một công nhân × công đoạn của một dòng đơn trong ca. Quantity = null nghĩa là chưa nhập.</summary>
/// <param name="TransferableQty">DEV-ALL-64: báo vượt số được giao thì chuyển được tối đa chừng này từ người cùng công đoạn còn dư
/// và phần tổ chưa giao.</param>
public sealed record OutputGridRowDto(
    int OperationId, string OperationCode, string OperationName, int WorkerId, string WorkerCode, string WorkerName,
    long? OutputRecordId, int? Quantity, decimal? UnitRate, bool RateApproved, bool IsOutsideAssignment,
    bool NoAttendanceWarning, bool CanEdit, DateTime? EditDeadline, byte[]? RowVer,
    int CapQty = 0, int ReportedQty = 0, string? GroupName = null, int TransferableQty = 0);

public sealed record OutputGridDto(
    DateOnly WorkDate, string ShiftCode, int OrderLineId, int SewingTeamId, int ReceivedFromWarehouse,
    IReadOnlyList<OutputGridRowDto> Rows);

/// <summary>RowVer có khi sửa dòng đã nhập (lấy từ lưới) để phát hiện hai người sửa cùng lúc; dòng mới để trống.</summary>
public sealed record OutputLineInput(int OperationId, int WorkerId, int Quantity, byte[]? RowVer = null);

/// <summary>SewingTeamId chỉ Quản đốc điền (sửa hộ tổ); Reason bắt buộc khi sửa sau hạn (UC22). Quantity 0 = xóa dòng đã nhập.</summary>
/// <param name="TransferExcess">DEV-ALL-64: true = dòng vượt số được giao thì chuyển phần vượt từ người cùng công đoạn còn dư, rồi phần
/// tổ chưa giao (tổ trưởng đã xác nhận); false = chặn như cũ.</param>
public sealed record SaveOutputDto(
    DateOnly WorkDate, string ShiftCode, int OrderLineId, int? SewingTeamId, string? Reason,
    IReadOnlyList<OutputLineInput> Rows, bool TransferExcess = false);

public sealed record OutputSaveResultDto(int Inserted, int Updated, int Deleted, IReadOnlyList<string> Warnings);

// ================= KI-06 + KI-11: QC (UC57) =================

public sealed record QcBatchDto(
    int QcBatchId, DateOnly WorkDate, string ShiftCode, TimeOnly BatchTime, int SewingTeamId, string SewingTeamCode,
    int OrderLineId, string OrderCode, string ProductCode, string Color, string SizeCode, int FinishedQty,
    int InspectorId, string InspectorName, DateTime EditDeadline, bool CanEdit, byte[] RowVer,
    int? DefectRecordId = null, string? DefectCode = null);

/// <summary>SewingTeamId chỉ Quản đốc điền; QA/QC thuộc một tổ may nên tổ lấy theo tài khoản (bỏ chọn tổ).</summary>
public sealed record CreateQcBatchDto(
    DateOnly WorkDate, string ShiftCode, TimeOnly BatchTime, int? SewingTeamId, int OrderLineId, int FinishedQty);

public sealed record UpdateQcBatchDto(int FinishedQty, string? Reason, byte[] RowVer);

public sealed record DeleteQcBatchDto(string? Reason, byte[] RowVer);

public sealed record QcBatchQuery : PageQuery
{
    public DateOnly? WorkDate { get; init; }
    public int? SewingTeamId { get; init; }
    public int? OrderLineId { get; init; }
}

/// <summary>Hàng đang có trên chuyền của một (tổ, dòng đơn): BTP đã nhận − đã QC đạt − Scrap.</summary>
public sealed record OnLineQtyDto(int SewingTeamId, int OrderLineId, int Received, int Finished, int Scrap, int OnLine);

// ================= KI-08: hàng hỏng (UC56) =================

public sealed record DefectDto(
    int DefectRecordId, string DefectCode, DateOnly WorkDate, string? ShiftCode, int SewingTeamId, int OrderLineId,
    string OrderCode, string ProductCode, int? OperationId, string? OperationCode, string? OperationName,
    int ResponsibleWorkerId, string ResponsibleWorkerName, string DefectType, int Quantity, string DefectReasonCode,
    string? ReasonNote, decimal? ScrapUnitRate, DateTime? WorkerNotifiedAt, DateTime EditDeadline, string Status,
    DateTime RecordedAt, bool CanEdit, byte[] RowVer, int OrderId,
    int? ReplacementRequestId, string? ReplacementRequestCode, string? ReplacementRequestStatus,
    string SewingTeamCode = "", DateTime? UpdatedAt = null);

/// <summary>DefectType nhận "Rework" | "Scrap" | "OutputErr" | "QcLoss" (QA/QC làm mất, OperationId bỏ qua, ResponsibleWorkerId là QA/QC); ReasonCode nhận PascalCase ("SkippedStitch", "Other"...).</summary>
public sealed record CreateDefectDto(
    DateOnly WorkDate, string? ShiftCode, int OrderLineId, int OperationId, int ResponsibleWorkerId, string DefectType,
    int Quantity, string ReasonCode, string? ReasonNote);

/// <summary>Hủy phiếu: Reason bắt buộc với mọi vai trò (ghi vào nhật ký).</summary>
public sealed record CancelDefectDto(string? Reason, byte[] RowVer);

/// <summary>
/// Sửa phiếu. Không đổi được ngày làm việc và dòng đơn (ghi sai thì hủy rồi ghi lại). Reason bắt buộc khi Quản đốc sửa, tổ
/// trưởng không bắt buộc; ghi vào nhật ký.
/// </summary>
public sealed record UpdateDefectDto(
    string? ShiftCode, int OperationId, int ResponsibleWorkerId, string DefectType, int Quantity, string ReasonCode,
    string? ReasonNote, string? Reason, byte[] RowVer);

/// <summary>
/// Trần số lượng của phiếu đang nhập (để form báo lỗi ngay lúc nhập): Rework / Scrap theo hàng đang trên chuyền, Nhập sai sản lượng theo
/// sản lượng đã nhập trong ngày, QA/QC làm mất theo SP hoàn thiện tổ đang giữ. ExceptDefectId: phiếu đang sửa (không tính chính nó).
/// </summary>
public sealed record DefectLimitQuery
{
    public int OrderLineId { get; init; }
    public string DefectType { get; init; } = string.Empty;
    public int? OperationId { get; init; }
    public int? ResponsibleWorkerId { get; init; }
    public DateOnly? WorkDate { get; init; }
    public int? ExceptDefectId { get; init; }
}

/// <summary>MaxQuantity null = chưa đủ thông tin để tính trần. Basis: trần dựa trên số nào (hiện dưới ô số lượng).</summary>
public sealed record DefectLimitDto(int? MaxQuantity, string Basis);

public sealed record DefectQuery : PageQuery
{
    public DateOnly? WorkDate { get; init; }
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    /// <summary>Quản đốc lọc theo tổ; tổ trưởng luôn chỉ thấy tổ mình.</summary>
    public int? SewingTeamId { get; init; }
    /// <summary>Recorded | Confirmed | Cancelled.</summary>
    public string? Status { get; init; }
    /// <summary>Rework | Scrap.</summary>
    public string? DefectType { get; init; }
}

// ================= KI-10: IOutputQueryService (dùng chung cho UC19, UC21, UC59) =================

/// <summary>Tiến độ một dòng đơn: đặt, cắt, vào kho BTP, cấp tổ, hoàn thiện (QC), nhập kho TP, đã giao, lỗi (UC21).</summary>
public sealed record OrderLineProgressDto(
    int OrderLineId, int OrderId, string OrderCode, int ProductId, string ProductCode, string Color, string SizeCode,
    int OrderedQty, int CutQty, int CutHandedToWarehouseQty, int IssuedToSewingQty, int FinishedQty,
    int FinishedReceivedQty, int DeliveredQty, int ReworkQty, int ScrapQty, decimal? DefectRatePct);

/// <summary>Công đoạn may đang dùng của các mã hàng trong một đơn, để tổ trưởng chọn khi phân công / ghi hàng hỏng. Kèm đơn giá hiệu lực hôm nay.</summary>
public sealed record OperationOptionDto(
    int OperationId, int ProductId, string ProductCode, string OperationCode, string OperationName,
    short StationSequence, bool IsFinalStep, string? GroupName = null, byte? SkillLevel = null, decimal? StandardTimeSec = null,
    decimal? UnitRate = null, bool RateApproved = false);

// ================= Chia dòng đơn (mã hàng × màu × size) cho tổ may (DEV-ALL-49) =================
public sealed record OrderLineTeamQuery : PageQuery
{
    /// <summary>Chỉ các dòng đơn chưa chia cho tổ nào.</summary>
    public bool OnlyUnallotted { get; init; }
}

public sealed record AllottedTeamDto(int TeamId, string TeamCode);

/// <summary>Một dòng đơn (mã hàng × màu × size) của đơn đang mở và các tổ may được chia.</summary>
public sealed record OrderLineTeamDto(
    int OrderLineId, int OrderId, string OrderCode, DateOnly DueDate, int ProductId, string ProductCode,
    string Color, string SizeCode, int OrderedQty, IReadOnlyList<AllottedTeamDto> Teams);

/// <summary>Danh sách tổ may mới của dòng đơn; danh sách rỗng là bỏ chia.</summary>
public sealed record SetOrderLineTeamsDto(int OrderLineId, IReadOnlyList<int> TeamIds);

/// <summary>Chia nhiều dòng đơn cho thêm tổ may một lần; tổ đang được chia giữ nguyên.</summary>
public sealed record AddOrderLineTeamsDto(IReadOnlyList<int> OrderLineIds, IReadOnlyList<int> TeamIds);

// ================= KI-01: nhập công đoạn từ file Excel quy trình công nghệ =================

/// <summary>Một dòng "bước công việc" đọc từ sheet quy trình. <c>ParseError</c> có khi ô không đọc được hoặc sai giá trị.</summary>
/// <param name="GroupName">DEV-ALL-116: cột NHÓM CÔNG ĐOẠN (null = ô trống hoặc file không có cột).</param>
/// <param name="ComponentNames">Cột CHI TIẾT tách theo dấu ";"; null = file không có cột (giữ nguyên chi tiết đang gắn).</param>
/// <param name="IsFinal">Cột CUỐI có đánh x.</param>
public sealed record OperationExcelRowDto(
    int RowNumber, int Stt, string? Name, byte? SkillLevel, decimal? StandardTimeSec, string? Equipment,
    string? ParseError, string? GroupName = null, IReadOnlyList<string>? ComponentNames = null, bool IsFinal = false);

/// <summary>Một sheet quy trình công nghệ trong file (có cột "BƯỚC CÔNG VIỆC" và "TGCT"). Has…Column: có cột tùy chọn (DEV-ALL-116).</summary>
public sealed record OperationExcelSheetDto(
    string SheetName, string? ProductText, IReadOnlyList<OperationExcelRowDto> Rows,
    bool HasGroupColumn = false, bool HasComponentColumn = false);

/// <summary>
/// Action nhận "New" | "Update" | "Unchanged" | "Error". ChangeNote: nhóm / chi tiết đổi thế nào (DEV-ALL-116). DEV-ALL-213:
/// ConvertedTime = TGQĐ (TGCT × hệ số bậc); Rate = phần của giá tổng, null khi chưa nhập giá tổng hoặc còn dòng lỗi.
/// </summary>
public sealed record OperationImportRowDto(
    int RowNumber, int Stt, string OperationCode, string? OperationName, byte? SkillLevel, decimal? StandardTimeSec,
    string? Equipment, decimal? ConvertedTime, decimal? Rate, string Action, string? Error, string RateAction = "None", string? RateNote = null,
    string? GroupName = null, IReadOnlyList<string>? ComponentNames = null, string? ChangeNote = null,
    string? Warning = null);

/// <param name="SkillFactors">Hệ số TGQĐ đang áp dụng, để Kế toán đối chiếu.</param>
/// <param name="RateSum">Tổng đơn giá đã chia (sau làm tròn từng dòng); null khi chưa chia.</param>
/// <param name="OutsideFile">DEV-ALL-215: công đoạn đang dùng không có trong file, cũng được chia giá tổng.</param>
/// <param name="RateProblem">Lý do chưa đặt được bảng giá mới (không nhập được).</param>
/// <param name="CurrentFinalStep">DEV-ALL-238: công đoạn cuối đang giữ ("mã tên"); <c>CurrentFinalStt</c> = dòng của nó trong file.</param>
/// <param name="FinalSttInFile">STT của dòng đánh x ở cột CUỐI (DEV-ALL-116), để màn hình chọn sẵn công đoạn cuối.</param>
public sealed record OperationImportPreviewDto(
    string SheetName, IReadOnlyList<string> SheetNames, string? ProductText, int NewCount, int UpdateCount,
    int UnchangedCount, int ErrorCount, bool ProductHasFinalStep, int RateNewCount,
    int RateUpdateCount, int RateUnchangedCount, int RateSkippedCount, IReadOnlyList<OperationImportRowDto> Rows,
    IReadOnlyList<SkillFactorDto> SkillFactors, decimal TotalConvertedTime, decimal? RateSum,
    bool HasGroupColumn = false, bool HasComponentColumn = false, int? FinalSttInFile = null,
    int RemoveCount = 0, IReadOnlyList<string>? Removed = null, IReadOnlyList<string>? Blocked = null, int WarningCount = 0,
    IReadOnlyList<string>? OutsideFile = null, string? RateProblem = null,
    string? CurrentFinalStep = null, int? CurrentFinalStt = null);

public sealed record OperationImportResultDto(
    int Created, int Updated, int Unchanged, int RateCreated, int RateUpdated, int RateUnchanged, int RateSkipped,
    int Removed = 0);

// ================= DEV-ALL-213: hệ số quy đổi TGQĐ theo bậc (Admin cấu hình) =================

public sealed record SkillFactorDto(byte SkillLevel, decimal Factor);

public sealed record SkillFactorsDto(IReadOnlyList<SkillFactorDto> Factors);
