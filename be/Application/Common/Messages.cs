namespace NX_MTD.Application.Common;

/// <summary>Chuỗi tiếng Việt theo mã MSG trong SRS.</summary>
public static class Messages
{
    public const string InvalidCredentials = "Tên đăng nhập hoặc mật khẩu không đúng.";       // MSG04
    public const string AccountLocked = "Tài khoản đã bị khóa. Vui lòng liên hệ Admin.";     // MSG06
    public const string AccountDisabled = "Nhân viên đã nghỉ việc, không thể đăng nhập.";
    public const string InvalidRefreshToken = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
    public const string UsernameRequired = "Vui lòng nhập tên đăng nhập.";                   // MSG01
    public const string PasswordRequired = "Vui lòng nhập mật khẩu.";                         // MSG01
    public const string Unauthorized = "Bạn chưa đăng nhập hoặc phiên đã hết hạn.";
    public const string Forbidden = "Bạn không có quyền thực hiện thao tác này.";
    public const string InternalError = "Lỗi hệ thống. Vui lòng thử lại.";
    public const string ConcurrencyConflict = "Dữ liệu đã bị người khác thay đổi. Vui lòng tải lại.";
    public const string LoggedOut = "Đã đăng xuất.";

    // --- Chấm công & suất ăn (Minh) ---
    public const string AttendanceEmployeeNotFound = "Không tìm thấy nhân viên.";
    public const string AttendanceCodeAlreadyMapped = "Mã chấm công này đã gán cho nhân viên khác.";
    public const string AttendanceEmployeeHasCode = "Nhân viên này đã có mã chấm công.";
    public const string AttendanceCodeNotFound = "Không có lượt quẹt nào mang mã chấm công này.";
    public const string AttendanceEmptyBatch = "Lô dữ liệu chấm công rỗng.";
    public const string AttendanceSyncStatusInvalid = "Trạng thái phiên đồng bộ không hợp lệ.";
    public const string AttendanceSyncOverdue =
        "Chưa đồng bộ được chấm công hơn 30 phút. Có thể nhập file dự phòng.";                // MSG23
    public const string NotifyAttendanceSyncOverdueTitle = "Đồng bộ chấm công RJ bị gián đoạn";
    public const string NotifyAttendanceSyncOverdueBody =
        "Chưa đồng bộ được chấm công hơn {0} phút (lần cuối: {1}). Kiểm tra agent / máy RJ hoặc nhập file Excel dự phòng.";
    public const string AttendanceRjEmployeeSyncRequested =
        "Đã gửi yêu cầu. Agent sẽ đồng bộ nhân viên và lượt quẹt từ máy RJ trong vài giây (cần agent đang chạy).";
    public const string DateRangeInvalid = "Ngày kết thúc phải không nhỏ hơn ngày bắt đầu.";
    public const string DateRangeTooWide = "Khoảng ngày tối đa là {0} ngày.";
    public const string AttendanceAdjustmentExists = "Nhân viên này đã có chấm bù cho ngày này.";
    public const string AttendanceEmployeeInactive = "Nhân viên đã nghỉ việc, không thể chấm bù.";
    public const string AttendanceAdjustmentNoTime = "Vui lòng nhập giờ vào hoặc giờ ra.";
    public const string AttendanceAdjustmentRequestRequired = "Chấm bù theo đơn phải chọn đơn xin chấm công.";
    public const string AttendanceRequestInvalid = "Đơn xin chấm công bù phải ở trạng thái đã duyệt.";
    // Đơn Chấm công bù nhiều nhân viên (DEV-ALL-249).
    public const string AttendanceCorrectionNoLines = "Đơn chấm công bù không có dòng chi tiết, chọn nhân viên ở phần nội dung.";
    public const string AttendanceCorrectionDateInvalid = "Chọn ngày cần chấm bù, không được sau hôm nay.";
    public const string AttendanceCorrectionNoEmployee = "Vui lòng chọn ít nhất một nhân viên.";
    public const string AttendanceCorrectionTooMany = "Một đơn chấm bù tối đa {0} nhân viên.";
    public const string AttendanceCorrectionTimeOrder = "Giờ ra phải sau giờ vào.";
    public const string AttendanceCorrectionEmployeeInvalid =
        "Nhân viên không hợp lệ (không tồn tại, không thuộc tổ của bạn hoặc đã nghỉ việc): {0}.";
    public const string AttendanceAdjustmentEmployeesRequired = "Vui lòng chọn ít nhất một nhân viên.";
    public const string AttendanceAdjustmentBatchFailed = "Chưa chấm công hộ cho ai. Cần xử lý trước: {0}.";
    public const string AttendanceAdjustmentBatchExists = "{0} (đã có chấm bù ngày này)";
    public const string AttendanceAdjustmentBatchInactive = "{0} (đã nghỉ việc)";
    public const string AttendanceAdjustmentBatchNotFound = "mã nhân viên số {0} (không tồn tại)";
    public const string AttendanceAdjustmentBatchSaved = "Đã chấm công hộ cho {0} nhân viên.";
    public const string AttendancePeriodLockedMessage = "Tháng {0} đã khóa, không thể thay đổi dữ liệu.";   // MSG21
    public const string AttendanceExcelInvalid = "File Excel không đúng định dạng (cần cột: mã chấm công, ngày, giờ vào, giờ ra).";
    public const string AttendanceExcelEmpty = "File Excel không có dòng dữ liệu nào.";

    // ---- Chung ----
    public const string Saved = "Đã lưu.";                                                      // MSG03
    public const string NoData = "Không có dữ liệu phù hợp.";                                   // MSG02
    public const string NotFound = "Không tìm thấy dữ liệu hoặc bạn không có quyền xem.";
    public const string ReasonRequired = "Vui lòng nhập lý do.";                                // MSG09
    public const string Submitted = "Đã gửi, đang chờ xác nhận.";                               // MSG10
    public const string Confirmed = "Đã xác nhận.";                                             // MSG11
    public const string Returned = "Đã trả lại kèm lý do.";                                     // MSG12
    public const string Duplicate = "Dữ liệu bị trùng với bản ghi đã có. Vui lòng kiểm tra lại.";
    public const string ValueOutOfRange = "Dữ liệu vượt quá độ dài hoặc giới hạn cho phép.";
    public const string DbRule = "Không lưu được: dữ liệu vi phạm quy tắc của hệ thống.";
    public const string ConstraintViolation = "Không lưu được: dữ liệu đang được dùng ở nơi khác hoặc giá trị không hợp lệ.";
    public static string Required(string field) => $"Vui lòng nhập {field}.";                  // MSG01

    // ---- Đính kèm ----
    public const string AttachmentOwnerTypeInvalid = "Loại chứng từ đính kèm không hợp lệ.";
    public const string AttachmentPurposeInvalid = "Loại ảnh không hợp lệ.";
    public const string AttachmentFileEmpty = "Vui lòng chọn ảnh.";
    public const string AttachmentFileTooLarge = "Ảnh vượt quá dung lượng cho phép ({0} MB).";
    public const string AttachmentFileTypeNotAllowed = "Chỉ nhận ảnh JPG, PNG hoặc WEBP.";
    public const string AttachmentLimitReached = "Đã đủ {0} ảnh, không thể thêm.";
    public const string AttachmentPurposeNotAllowed = "Bạn không được thêm loại ảnh này.";

    // DEV-ALL-125: SĐT / email không trùng giữa khách hàng và nhà cung cấp
    public const string PartnerPhoneDuplicate = "Số điện thoại đã dùng cho {0}.";
    public const string PartnerEmailDuplicate = "Email đã dùng cho {0}.";
    public const string PartnerOwnerCustomer = "khách hàng {0}";
    public const string PartnerOwnerSupplier = "nhà cung cấp {0}";
    public const string AttachmentUploaded = "Đã tải ảnh lên.";
    public const string AttachmentRemoved = "Đã gỡ ảnh.";

    // ---- Đơn từ ----
    public const string RequestTypeNotAllowed = "Bạn không được tạo loại đơn này.";
    public const string RequestAlreadyDecided = "Đơn đã được xử lý, không thể thay đổi.";
    public const string RequestNotEditable = "Chỉ sửa hoặc hủy được đơn đang chờ.";
    public const string RequestManualCompleteNotAllowed = "Loại đơn này tự hoàn thành khi xong bước tiếp theo, không bấm tay.";
    public const string RequestCancelled = "Đã hủy đơn.";
    public const string RequestCompleted = "Đã hoàn thành đơn.";
    public const string RequestNotCompleted = "Đã ghi nhận đơn không hoàn thành.";
    public const string RequestContentRequired = "Vui lòng nhập nội dung đơn.";
    public const string RequestHandlerRoleRequired = "Vui lòng chọn người xử lý đơn.";
    public const string RequestHandlerRoleInvalid = "Không gửi được đơn cho vai trò này.";
    public const string RequisitionWorkOrderInvalid = "Lệnh cắt không phải của tổ hoặc đã xong / đã hủy.";
    public const string RequisitionNotWorkOrderFabric = "{0} không có trong số vải hệ thống tính cho lệnh cắt này.";
    public const string RequisitionOverWorkOrderCap = "Vượt trần vải của lệnh cắt (số mét hệ thống tính + tỉ lệ sai lệch): {0}.";
    public const string RequisitionOverCapLine = "{0}: trần {1}, các đơn khác đã xin {2}, đơn này {3}";
    public const string OtherRequestNoLines = "Đơn khác không có dòng chi tiết, ghi yêu cầu ở phần nội dung.";
    public const string MachineRepairNoLines = "Đơn sửa máy không có dòng chi tiết, ghi máy nào hỏng và lỗi gì ở phần nội dung.";
    public const string RequisitionLinesRequired = "Đơn xin phải có ít nhất một dòng.";
    public const string RequisitionMaterialRequired = "Đơn Xin NVL phải chọn NVL trong danh mục cho từng dòng.";
    public const string RequisitionMaterialInvalid = "NVL đã chọn không còn dùng hoặc không tồn tại.";
    public const string RequisitionFabricQtyInvalid = "Vải {0}: số lượng phải lớn hơn 0, tối đa 2 chữ số sau dấu phẩy và không quá 9.999.999.";
    public const string RequisitionOtherQtyInvalid = "NVL {0} không phải vải nên phải là số nguyên (không số lẻ) từ 1 đến 9.999.999.";
    public const string RequisitionItemRequired = "Mỗi dòng phải ghi tên hàng cần xin.";
    public const string RequisitionDuplicateItem = "Hàng cần xin bị nhập trùng ở nhiều dòng; gộp thành một dòng.";
    public const string RequisitionPieceQtyInvalid = "Số lượng BTP phải là số nguyên từ 1 đến 1.000.000.";
    public const string MachineRequestQtyInvalid = "Số lượng phải là số nguyên (không số lẻ) từ 1 đến {0}.";
    public const string RequisitionTargetDatePast = "Ngày cần không được trước hôm nay.";
    public const string RequisitionTooManyLines = "Đơn xin tối đa {0} dòng.";
    public const string RequisitionOrderRequired = "Chọn đơn hàng của đơn xin.";
    public const string RequisitionMaterialNotInOrder = "NVL không có trong NVL của đơn hàng: {0}.";
    public const string RequisitionPieceLineRequired = "Mỗi dòng đơn Xin BTP phải chọn mã hàng – màu – size của đơn hàng.";
    public const string RequisitionOrderLineNotInOrder = "Dòng đơn đã chọn không thuộc đơn hàng của đơn xin.";
    public const string RequisitionOverStock = "Số xin vượt số khả dụng trong kho: {0}.";
    public const string RequisitionOverStockLine = "{0} xin {1}, khả dụng {2}";
    public const string NotifyNewRequestTitle = "Có đơn mới cần xử lý";
    public const string NotifyNewRequestBody = "Đơn {0} ({1}) đang chờ bạn xử lý.";
    public const string NotifyRequestChangedTitle = "Đơn của bạn đã được cập nhật";
    public const string NotifyRequestChangedBody = "Đơn {0}: {1}.";

    // ---- Mã hàng, đơn hàng ----
    public const string ProductCodeDuplicate = "Mã hàng đã tồn tại.";
    public const string StagedProductUnbound = "Dòng hàng trỏ mã hàng mới không có trong danh sách tạo cùng đơn.";
    public const string ProductCodeLocked = "Mã hàng đã dùng trong đơn hàng, không đổi được mã.";
    public const string ProductNotActive = "Mã hàng {0} đã ngừng sản xuất.";
    public const string ProductInvalidStatus = "Trạng thái mã hàng không cho phép thao tác này.";
    public const string ProductImageInvalid = "Ảnh không hợp lệ, vui lòng chọn lại ảnh.";
    public const string ProductImageUsedTwice = "Không dùng một ảnh hai lần.";
    public const string OrderCodeDuplicate = "Mã đơn hàng đã tồn tại.";
    public const string OrderNotEditable = "Đơn hàng ở trạng thái này không sửa được.";
    public const string OrderLinesRequired = "Vui lòng nhập ít nhất một dòng màu × size.";
    public const string OrderQtyInvalid = "Số lượng đặt phải từ 1 đến 1.000.000.";
    public const string OrderBudgetPercentInvalid = "Tỷ lệ phải từ 0 đến 100%.";
    // DEV-ALL-228: trần nhập liệu
    public const string OrderQtyAboveLimit = "Số lượng {0} - size {1} vượt trần {2:#,0} sản phẩm.";
    public const string OrderLimitQtyOutOfRange = "Trần số lượng mỗi size phải lớn hơn 0 và không quá {0}.";
    public const string OrderLimitPriceOutOfRange = "Trần đơn giá phải lớn hơn 0 và không quá {0}.";
    public const string OrderBudgetTotalInvalid = "Tổng % mua NVL và % trả công phải nhỏ hơn 100% để công ty có lãi.";
    // DEV-ALL-229: mốc % xét bậc
    public const string GradeAiNothingMissing = "Mọi công nhân trong tổ đã có trong bản gợi ý.";
    public const string GradeAiOverloaded = "AI đang quá tải. Vui lòng thử tạo lại sau vài phút.";
    public const string GradeAiQuotaExceeded = "Đã hết hạn mức gọi AI. Vui lòng thử lại sau hoặc báo quản trị kiểm tra hạn mức.";
    public const string GradeCriteriaInvalid = "Hiệu suất từ 0 đến 1000%, tỉ lệ lỗi và tỉ lệ nghỉ từ 0 đến 100%.";
    public const string ProductRateAboveValue = "Tổng tiền trả công phải nhỏ hơn giá trị thực tế của mã hàng.";
    public const string OrderDueBeforeReceived = "Ngày giao phải sau hoặc bằng ngày nhận.";
    public const string StagedProductUnused = "Mã hàng mới không có dòng nào trong đơn.";
    public const string OrderQtyBelowCut = "Số lượng đặt không được nhỏ hơn số đã cắt ({0}).";
    public const string OrderStopNoLines = "Đơn không có dòng hàng, không dừng được.";
    public const string OrderLineRemoveNotAllowed = "Đơn đã vào sản xuất, không xóa được dòng đơn.";
    public const string OrderLineKeyLocked = "Đơn đã vào sản xuất, không đổi mã hàng / màu / size của dòng cũ.";
    public const string OrderInvalidStatus = "Trạng thái đơn hàng không cho phép thao tác này.";
    public const string OrderFullyDispatched = "Hàng của đơn đã xuất hết cho khách, không dừng được đơn. Chờ khách nhận hàng là đơn sang Đã giao.";
    public const string NotifyDispatchAutoCancelTitle = "Phiếu xuất hàng bị hủy do đơn đóng";
    public const string NotifyDispatchAutoCancelBody = "Phiếu {0} của đơn {1} chưa xuất kho đã được hủy vì đơn hàng đã hủy / dừng.";
    public const string OrderCloseReasonCancelled = "Tự động xử lý do đơn hàng bị hủy.";
    public const string OrderCloseReasonStopped = "Tự động xử lý do đơn hàng bị dừng.";
    public const string NotifyWorkOrderAutoClosedTitle = "Lệnh cắt đã đóng do đơn hàng dừng / hủy";
    public const string NotifyWorkOrderAutoClosedBody = "Lệnh cắt {0} của đơn {1} đã được hủy hoặc đóng vì đơn hàng đã hủy / dừng.";
    public const string NotifyWorkOrderStillOpenTitle = "Lệnh cắt chưa đóng được khi đơn dừng / hủy";
    public const string NotifyWorkOrderStillOpenBody = "Lệnh cắt {0} của đơn {1} còn phiếu bàn giao / trả vải chờ kho hoặc BTP đã cắt chưa vào kho, vui lòng xử lý rồi đóng lệnh.";
    public const string NotifyKpiAutoCancelBody = "Chỉ tiêu KPI {0} sản phẩm của đơn {1} đã bị hủy vì đơn hàng đã hủy / dừng.";
    public const string OrderCancelled = "Đã hủy đơn hàng.";
    public const string OrderStopped = "Đã dừng đơn hàng.";
    public const string EmployeeImportSummary = "{0} dòng hợp lệ, {1} dòng lỗi, {2} dòng trùng. Chỉ các dòng hợp lệ được nhập.";
    public const string EmployeeImportDone = "Đã nhập {0} nhân viên, {1} dòng không nhập được.";
    public const string EmployeeImportEmpty = "File không có dòng nhân viên nào.";
    public const string EmployeeImportTooMany = "File tối đa {0} dòng.";
    public const string EmployeeImportExists = "Mã nhân viên đã có trong hệ thống.";
    public const string EmployeeImportRepeated = "Mã nhân viên bị lặp trong file.";
    public const string EmployeeImportAttendanceRepeated = "Mã chấm công bị lặp trong file.";
    public const string EmployeeImportTeamUnknown = "Không tìm thấy tổ có mã {0}.";
    public const string GradeCodeInvalid = "Bậc thợ không có trong danh mục hoặc đã ngừng dùng.";
    public const string GradeCodeMalformed = "Mã bậc chỉ gồm chữ hoa và số, tối đa 5 ký tự.";
    public const string GradeCodeDuplicate = "Mã bậc này đã có trong danh mục.";
    public const string GradeCodeInUse = "Bậc này đã được dùng (nhân viên, đề xuất hoặc tiền bậc) nên không xóa được. Hãy chuyển sang ngừng dùng.";
    public const string GradeCodeStatusInvalid = "Trạng thái bậc chỉ nhận Active hoặc Inactive.";
    public const string GradeLevelLocked = "Mức tiền bậc đã có hiệu lực là lịch sử lương, không sửa hoặc xóa. Hãy thêm mức mới với ngày hiệu lực mới.";
    public const string GradeLevelEffectiveInPast = "Ngày hiệu lực của mức tiền bậc sửa lại phải sau hôm nay.";
    public const string GradeLevelDuplicate = "Bậc này đã có mức tiền cho ngày hiệu lực đó.";
    public const string GradeWorkerNotInTeam = "Chỉ đề xuất bậc cho công nhân đang làm việc trong tổ của bạn.";
    public const string GradeSameAsCurrent = "Bậc đề xuất trùng bậc hiện tại.";
    public const string GradePendingExists = "Công nhân này đã có đề xuất đang chờ quyết định.";
    public const string GradeProposedToday = "Hôm nay bạn đã đề xuất bậc cho công nhân này.";
    public const string GradeProposed = "Đã gửi đề xuất bậc thợ.";
    public const string GradeAlreadyDecided = "Đề xuất đã được quyết định, không đổi được (GBR-22).";
    public const string ManagerCannotAssignRole = "Quản đốc không gán hoặc đổi được vai trò Admin, Quản đốc, Kế toán.";
    public const string EmployeeAccountManageForbidden =
        "Chỉ Admin và Quản đốc được tạo / quản lý tài khoản nhân viên.";
    public const string GradeWorkerInvalid = "Chỉ đặt bậc cho công nhân đang làm việc.";
    public const string GradeSupersededNote = "Quản đốc đã đặt bậc trực tiếp nên đề xuất này không còn hiệu lực.";
    public const string GradeSetToday = "Hôm nay bạn đã đặt bậc cho công nhân này.";
    public const string GradeSet = "Đã đặt bậc thợ.";
    public const string GradeApplied = "Đã áp dụng bậc thợ.";
    public const string GradeNotApplied = "Đã ghi nhận không áp dụng bậc thợ.";
    // AI gợi ý bậc thợ cho cả tổ (DEV-ALL-148)
    public const string GradeAiNotConfigured = "Chức năng AI gợi ý bậc chưa được cấu hình (thiếu khóa Gemini). Vui lòng liên hệ Admin.";
    public const string GradeAiFailed = "AI chưa trả được gợi ý. Vui lòng thử tạo lại sau ít phút.";
    public const string GradeAiNoWorkers = "Tổ chưa có công nhân đang làm việc để đánh giá.";
    public const string GradeAiNoDraft = "Chưa có gợi ý AI hoặc gợi ý đã hết hạn. Vui lòng tạo gợi ý mới.";
    public const string GradeAiWorkerNotInDraft = "Công nhân không có trong gợi ý AI hiện tại.";
    public const string GradeAiLookbackInvalid = "Số ngày lấy dữ liệu phải từ {0} đến {1} ngày.";
    public const string GradeAiGenerated = "AI đã gợi ý bậc cho cả tổ.";
    public const string GradeAiItemRemoved = "Đã bỏ gợi ý của công nhân này.";
    public const string GradeAiItemSaved = "Đã lưu chỉnh sửa gợi ý.";
    public const string GradeAiMissingAdvice = "AI không trả gợi ý cho công nhân này, tạm giữ bậc hiện tại.";
    public const string GradeAiNoChange = "Không có công nhân nào đổi bậc so với bậc hiện tại nên không có đề xuất nào được gửi.";
    public const string GradeAiConfirmed = "Đã gửi {0} đề xuất bậc ({1} mới, {2} thay đề xuất cũ đang chờ).";
    public const string GradeAiSkipLeftTeam = "{0}: không còn làm việc trong tổ, bỏ qua.";
    public const string GradeAiSkipProposedToday = "{0}: hôm nay bạn đã có đề xuất cho công nhân này đã được quyết định, bỏ qua.";
    public const string GradeAiSkipInvalidGrade = "{0}: bậc đã chọn không còn dùng, bỏ qua.";
    public const string GradeAiReplacedAudit = "Thay đề xuất bậc đang chờ bằng gợi ý AI tổ trưởng đã xác nhận";
    public const string GradeAiNotifyTitle = "Có đề xuất bậc thợ chờ duyệt";
    public const string GradeAiNotifyBody = "Tổ trưởng gửi {0} đề xuất bậc thợ (từ gợi ý AI).";
    public const string AnnouncementTooLong = "Nội dung thông báo tối đa 1000 ký tự.";
    public const string AnnouncementTargetRequired = "Vui lòng chọn ít nhất một tổ hoặc một vai trò nhận thông báo.";
    public const string AnnouncementScopeInvalid = "Phạm vi gửi phải là toàn xưởng, theo tổ hoặc theo vai trò.";
    public const string AnnouncementNoRecipient = "Không có người nhận nào trong phạm vi đã chọn.";
    public const string AnnouncementSent = "Đã gửi thông báo cho {0} người.";
    public const string OrderStarted = "Đã chuyển đơn hàng sang sản xuất.";
    public const string OrderMaterialsAwaiting = "Đơn chưa nhận NVL nào (đang chờ NVL), chưa thể chuyển sang sản xuất.";
    public const string OrderHeaderLocked = "Đơn đã vào sản xuất, chỉ sửa ngày giao, ghi chú, số lượng, đơn giá và thêm dòng.";
    public const string NotifyNewOrderTitle = "Có đơn hàng mới";
    public const string NotifyNewOrderBody = "Đơn {0}, giao ngày {1}. Vui lòng xem NVL của đơn.";
    public const string CustomerNotFound = "Khách hàng không tồn tại.";
    public const string CustomerNameDuplicate = "Tên khách hàng đã tồn tại.";
    public const string CustomerNotActive = "Khách hàng đã ngừng hợp tác, vui lòng chọn khách hàng khác.";
    public const string CustomerDiscontinued = "Đã chuyển khách hàng sang ngừng hợp tác.";
    public const string ProductNotFound = "Mã hàng không tồn tại.";

    // ---- Nhân sự, tài khoản, tổ ----
    public const string PasswordMismatch = "Mật khẩu nhập lại không khớp.";                      // MSG05
    public const string WrongCurrentPassword = "Mật khẩu hiện tại không đúng.";                  // MSG07
    public const string PasswordChanged = "Đã đổi mật khẩu. Các thiết bị khác đã được đăng xuất."; // MSG08
    public const string EmployeeCodeDuplicate = "Mã nhân viên đã tồn tại.";
    public const string EmployeeEmailDuplicate = "Email đã tồn tại.";
    public const string EmployeeTeamTypeMismatch = "Vai trò không phù hợp với loại tổ.";
    public const string EmployeeAttendanceCodeTaken = "Mã chấm công {0} đã gán cho nhân viên khác.";
    public const string EmployeeNotActive = "Nhân viên đã nghỉ việc.";
    public const string EmployeeCreated = "Đã thêm nhân viên và tạo tài khoản.";
    public const string EmployeeResigned = "Đã cho nhân viên nghỉ việc.";
    public const string AccountCannotLockSelf = "Không thể tự khóa tài khoản của mình.";
    public const string AccountInvalidStatus = "Trạng thái tài khoản không cho phép thao tác này.";
    public const string AccountLockedDone = "Đã khóa tài khoản.";
    public const string AccountUnlockedDone = "Đã mở khóa tài khoản.";
    public const string PasswordResetDone = "Đã đặt lại mật khẩu tạm.";
    public const string TeamCodeDuplicate = "Mã tổ đã tồn tại.";
    public const string TeamNotActive = "Tổ đã ngừng hoạt động.";
    public const string TeamLeaderInvalidTeam = "Tổ trưởng / tổ phó phải thuộc tổ cắt hoặc tổ may đang hoạt động.";
    public const string TeamLeaderExistsNamed = "Tổ {0} đã có tổ trưởng: {1}.";
    public const string TeamDeputyExistsNamed = "Tổ {0} đã có tổ phó: {1}.";
    public const string TeamHasActiveMembers = "Tổ còn {0} nhân viên đang làm, chuyển hết trước khi ngừng / đổi loại tổ.";
    public const string TeamTransferFutureDate = "Ngày hiệu lực không được sau hôm nay.";
    public const string TeamTransferLeader = "{0} đang là tổ trưởng / tổ phó. Bổ nhiệm người khác trước khi chuyển tổ.";
    public const string TeamMemberNotInTeam = "Nhân viên không thuộc tổ này.";
    public const string TeamAppointed = "Đã bổ nhiệm. Người giữ chức cũ (nếu có) đã chuyển về Công nhân.";
    public const string TeamTransferred = "Đã chuyển {0} nhân viên.";
    /// <summary>Thêm vào message thành công khi có thu hồi sản lượng giao chưa làm xong ở tổ may cũ.</summary>
    public const string TeamTransferSettledSuffix = " Đã chốt sản lượng đã báo và thu hồi phần chưa làm xong ở tổ cũ; đã quyết toán việc tổ may.";
    public const string TeamMemberHasTeam = "{0} đang thuộc tổ khác. Dùng Chuyển sang tổ khác.";
    public const string TeamRemoveLeader = "{0} đang là tổ trưởng / tổ phó. Thôi giữ chức trước khi loại khỏi tổ.";
    public const string TeamMembersAdded = "Đã thêm {0} nhân viên vào tổ.";
    public const string TeamMembersRemoved = "Đã loại {0} nhân viên khỏi tổ.";
    public const string TeamDismissed = "Đã thôi giữ chức. Người này chuyển về Công nhân của tổ.";
    public const string TeamDismissInvalidRole = "Người này không giữ chức tổ trưởng / tổ phó.";
    public const string TeamAppointInvalidRole = "Chỉ bổ nhiệm được công nhân, tổ trưởng, tổ phó của tổ.";
    public const string CannotActOnSelf = "Không thể tự thao tác trên tài khoản của mình.";
    public const string ResignedWasLeader = "Đã cho nghỉ. Tổ {0} hiện chưa có {1}, hãy bổ nhiệm người thay.";

    // --- Suất ăn (UC30) ---
    public const string MealTeamNotFound = "Không tìm thấy tổ.";
    public const string MealNotFound = "Không tìm thấy suất ăn ngày này.";
    public const string MealLocked =
        "Đã chốt suất ăn, không thể thay đổi.";                                                 // MSG22
    public const string MealGuestLocked =
        "Đã chốt suất ăn, không thể thay đổi suất khách.";                                       // MSG22
    public const string MealSettingsSaved = "Đã lưu giờ chốt suất ăn.";
    public const string MealSettingsTimeInvalid = "Giờ phải theo dạng HH:mm (ví dụ 08:30).";
    public const string MealSettingsOrder = "Giờ nhắc phải sớm hơn giờ chốt.";
    public const string MealSettingsCutoffRange = "Giờ chốt phải trong khoảng từ {0} đến {1}.";
    public const string MealNotClosedYet = "Suất ăn ngày này chưa chốt.";
    public const string MealCountInvalid = "Số suất ăn phải lớn hơn hoặc bằng 0.";
    public const string MealCountExceedsMembers = "Số suất ăn ({0}) không được vượt quá số người trong tổ ({1}).";
    public const string MealPriceInvalid = "Đơn giá suất ăn phải lớn hơn hoặc bằng 0.";
    public const string MealCountTooLarge = "Số suất ăn tối đa {0} suất.";
    public const string MealPriceTooLarge = "Đơn giá suất ăn tối đa {0} đồng.";
    public const string MealNoAttendance =
        "Chưa có chấm công hôm nay nên chưa có suất ăn. Chỉ người đã quẹt vân tay mới được tick.";
    public const string EmployeeFloorRoleWebCreateForbidden =
        "Công nhân / tổ trưởng / tổ phó chỉ được tạo bằng cách lấy từ máy chấm công Ronald Jack Pro.";
    public const string EmployeeRjNotFound =
        "Không tìm thấy mã chấm công này trên danh sách RJ. Kiểm tra agent đã đồng bộ nhân viên chưa.";
    public const string EmployeeRjAlreadyImported =
        "Mã chấm công này đã được gắn với nhân viên trên hệ thống.";
    public const string EmployeeImportedFromRj =
        "Đã tạo nhân viên từ Ronald Jack Pro. Mật khẩu tạm chỉ hiện một lần.";
    public const string MealEmployeeNotInTeam = "Nhân viên không thuộc tổ của bạn.";
    public const string MealMemberUpdated = "Đã cập nhật suất ăn.";
    public const string NotifyMealReminderTitle = "Nhắc xác nhận suất ăn";
    public const string NotifyMealReminderBody =
        "Tổ {0} chưa xác nhận suất ăn ngày {1}. Hiện còn {2} suất đang tick; vui lòng rà soát trước {3}.";

    // --- Bảng lương + khóa tháng (UC06, UC31, UC32) ---
    public const string PayrollNotFound = "Không tìm thấy bảng lương.";
    public const string PayrollEmpty = "Bảng lương chưa có phiếu lương nào, không thể gửi duyệt.";
    public const string PayrollInvalidStatusForImport =
        "Bảng lương đang chờ duyệt hoặc đã duyệt, không thể nhập lại. Vui lòng mở lại về Nháp trước.";
    public const string PayrollInvalidStatusForWithdraw = "Chỉ bảng lương đang chờ duyệt mới hủy gửi duyệt được.";
    public const string NotifyPayrollWithdrawnTitle = "Bảng lương đã được thu hồi";
    public const string NotifyPayrollWithdrawnBody = "Kế toán đã hủy gửi duyệt bảng lương tháng {0}, không cần duyệt nữa.";
    public const string PayrollInvalidStatusForSubmit = "Chỉ bảng lương ở trạng thái Nháp mới gửi duyệt được.";
    public const string PayrollInvalidStatusForApprove = "Chỉ bảng lương đang chờ duyệt mới duyệt được.";
    public const string PayrollInvalidStatusForReject = "Chỉ bảng lương đang chờ duyệt mới từ chối được.";
    public const string PayrollInvalidStatusForReopen = "Chỉ bảng lương đã duyệt mới mở lại được.";
    public const string PayrollStatusInvalid = "Trạng thái bảng lương không hợp lệ.";
    public const string PayrollRejectReasonRequired = "Vui lòng nhập lý do từ chối.";          // MSG09
    public const string PayrollReopenReasonRequired = "Vui lòng nhập lý do mở lại.";            // MSG09
    public const string PayrollExcelInvalid =
        "File Excel không đúng mẫu bảng thanh toán lương (cần sheet có cột SLĐ và cột Thực lĩnh/Còn lĩnh).";
    public const string PayrollFileNotFound = "Bảng lương này chưa có file gốc để tải.";
    public const string PayrollExcelEmpty = "File Excel không có dòng dữ liệu nào.";
    public const string PayrollPeriodMonthInvalid = "Tháng phải theo định dạng YYYY-MM.";
    public const string PayslipNotFound = "Chưa có phiếu lương đã duyệt cho tháng này.";
    public const string ExcelExported = "Đã xuất file Excel.";                                  // MSG27

    // --- Chi phí tháng (UC12, UC33) ---
    public const string MonthlyCostNotFound = "Chưa có dữ liệu chi phí tháng này.";
    public const string MonthlyCostPeriodMonthInvalid = "Tháng phải theo định dạng YYYY-MM.";
    public const string MonthlyCostExcelInvalid =
        "File Excel không đúng định dạng (cần cột: loại chi phí, kiểu, mã hàng, số tiền, số lượng, ghi chú).";
    public const string MonthlyCostExcelEmpty = "File Excel không có dòng dữ liệu nào.";
    public const string MonthlyCostTooManyRows = "Bảng có {0} dòng, vượt giới hạn {1} dòng.";
    public const string ImportFileMissing = "Chưa chọn file Excel.";
    public const string ImportFileEmpty = "File rỗng (0 byte). Hãy chọn lại file Excel .xlsx.";
    public const string ImportFileWrongType = "Chỉ nhận file Excel .xlsx (không nhận .xls, .csv hoặc định dạng khác).";
    public const string ImportFileTooLarge = "File quá lớn (tối đa {0} MB).";

    // --- KPI tổ may (UC19 KPI tổ may — Quản đốc lập/sửa/hủy chỉ tiêu, khác UC19 lệnh cắt) ---
    public const string KpiNotFound = "Không tìm thấy chỉ tiêu KPI.";
    public const string KpiOrderNotFound = "Không tìm thấy đơn hàng.";
    public const string KpiOrderClosed = "Đơn hàng đã dừng, đã hủy hoặc đã giao xong, không đặt chỉ tiêu được.";
    public const string KpiTeamInvalid = "Tổ may không hợp lệ hoặc đã ngừng hoạt động.";
    public const string KpiProductNotInOrder = "Mã hàng không thuộc đơn hàng đã chọn.";
    public const string KpiTeamNotAllotted = "Mã hàng này chưa được chia cho tổ. Chia ở màn Chia đơn cho tổ may trước khi đặt chỉ tiêu.";
    public const string KpiPeriodOverlap =
        "Kỳ bị trùng với chỉ tiêu {0:dd/MM/yyyy} - {1:dd/MM/yyyy} của tổ này cho cùng đơn hàng và mã hàng. Kỳ mới phải bắt đầu sau ngày kết thúc của chỉ tiêu đó hoặc kết thúc trước ngày bắt đầu.";
    public const string KpiExceedsOrderQty = "Chỉ tiêu vượt số lượng đơn đặt: đơn đặt {0}, đã giao ở các chỉ tiêu khác {1}, đặt được tối đa {2}.";
    public const string KpiStartBeforeReceived = "Ngày bắt đầu kỳ không được trước ngày nhận đơn ({0:dd/MM/yyyy}).";
    public const string KpiStartInPast = "Ngày bắt đầu kỳ không được ở trong quá khứ.";
    public const string KpiEndInPast = "Ngày kết thúc kỳ không được ở trong quá khứ.";
    public const string KpiDailyTargetOutOfPeriod = "Ngày đặt KPI phải nằm trong kỳ của chỉ tiêu.";
    public const string KpiDailyTargetDuplicateDate = "Mỗi ngày chỉ đặt một KPI.";
    public const string KpiDailyTargetQtyMustBePositive = "KPI của ngày phải lớn hơn 0.";
    public const string KpiDayLocked = "Không sửa được KPI của ngày đã qua; KPI của hôm nay chỉ sửa được trước {0:HH:mm}.";
    public const string KpiPlanExceedsTotal = "Tổng KPI các ngày ({0}) vượt chỉ tiêu cả kỳ ({1}).";
    public const string KpiTotalBelowPlan = "Chỉ tiêu cả kỳ không được nhỏ hơn tổng KPI đã đặt cho các ngày ({0}). Hãy sửa KPI từng ngày trước.";
    public const string KpiInvalidStatusForEdit = "Chỉ có thể sửa chỉ tiêu KPI đang hoạt động (ACTIVE).";
    public const string KpiInvalidStatusForFinish = "Chỉ kết thúc được đơn của tổ khi chỉ tiêu KPI còn hoạt động (ACTIVE).";
    public const string NotifyEndOfOrderMismatchTitle = "Lệch kiểm cuối đơn của tổ";
    public const string KpiFinished = "Đã kết thúc đơn của tổ và chốt chỉ tiêu KPI.";
    public const string KpiInvalidStatusForCancel = "Chỉ có thể hủy chỉ tiêu KPI đang hoạt động (ACTIVE).";
    public const string KpiTargetBelowActual = "Chỉ tiêu cả kỳ không được nhỏ hơn số tổ đã làm được ({0}).";
    public const string KpiTargetQtyMax = "Chỉ tiêu sản lượng tối đa 1.000.000.";
    public const string KpiPeriodTooLong = "Kỳ chỉ tiêu tối đa 366 ngày.";
    public const string KpiDailyTargetQtyMax = "KPI của ngày tối đa 1.000.000.";
    public const string KpiDailyTargetTooMany = "Một lần lưu tối đa 366 ngày.";
    public const string KpiTargetQtyMustBePositive = "Chỉ tiêu sản lượng phải lớn hơn 0.";
    public const string KpiLinesRequired = "Vui lòng nhập chỉ tiêu cho ít nhất một màu × size.";
    public const string KpiLinesTooMany = "Một chỉ tiêu tối đa 500 màu × size.";
    public const string KpiLineDuplicate = "Mỗi màu × size chỉ nhập một lần.";
    public const string KpiLineQtyMustBePositive = "Chỉ tiêu của mỗi màu × size phải lớn hơn 0.";
    public const string KpiLineQtyMax = "Chỉ tiêu của mỗi màu × size tối đa 1.000.000.";
    public const string KpiLineNotAllotted = "Có màu × size không thuộc mã hàng hoặc chưa được chia cho tổ.";
    public const string KpiLineExceedsOrderQty = "Màu {0}, size {1} vượt số lượng đơn đặt: đặt {2}, đã giao cho tổ khác {3}, đặt được tối đa {4}.";
    public const string KpiLineBelowActual = "Màu {0}, size {1}: chỉ tiêu không được nhỏ hơn số tổ đã làm được ({2}).";

    // --- Doanh thu (UC27) + Hòa vốn, giá trị thặng dư (UC11, GBR-17, chỉ Admin) ---
    public const string RevenuePeriodMonthInvalid = "Tháng phải theo định dạng YYYY-MM.";
    public const string BreakEvenPeriodMonthInvalid = "Tháng phải theo định dạng YYYY-MM.";
    /// <summary>MSG25.</summary>
    public const string BreakEvenNotReady = "Chưa thể tính: bảng lương tháng chưa được duyệt hoặc chi phí tháng chưa được nhập.";
    public const string BreakEvenNoOutput = "Tháng này chưa có mã hàng nào hoàn thiện, không có dữ liệu để tính hòa vốn.";
    public const string BreakEvenNotFound = "Chưa có dữ liệu hòa vốn cho tháng này.";
    /// <summary>MSG26 — dùng khi BreakEvenQty tính được (đơn giá &gt; biến phí/sp).</summary>
    public const string BreakEvenAtRiskWarning = "Mã hàng {0} có nguy cơ lỗ: mới đạt {1}% điểm hòa vốn.";
    /// <summary>Biến thể MSG26 khi BreakEvenQty = NULL (đơn giá ≤ biến phí/sp, không thể hòa vốn) — không có
    /// "%" để báo vì không tính được điểm hòa vốn (xem docs/CODE_DEVIATIONS.md).</summary>
    public const string BreakEvenAtRiskWarningNoBreakEven =
        "Mã hàng {0} có nguy cơ lỗ: không thể đạt điểm hòa vốn với đơn giá hiện tại.";
    public const string BreakEvenCalculated = "Đã tính hòa vốn tháng {0}.";

    // --- Báo cáo kế toán (UC36, CHỈ Kế toán) ---
    public const string AccountingReportPeriodMonthInvalid = "Tháng phải theo định dạng YYYY-MM.";

    // --- Nhà cung cấp + đơn mua + thanh toán (UC14, UC23, UC34) ---
    public const string SupplierNameDuplicate = "Tên nhà cung cấp đã tồn tại.";
    public const string SupplierNotActive = "Nhà cung cấp đã ngừng hợp tác, vui lòng chọn nhà cung cấp khác.";
    public const string SupplierNotFound = "Nhà cung cấp không tồn tại.";
    public const string SupplierSaved = "Đã lưu nhà cung cấp.";
    public const string SupplierDiscontinued = "Đã ngừng hợp tác với nhà cung cấp.";
    public const string PurchaseOrderInvalidStatus = "Trạng thái đơn mua không cho phép thao tác này.";
    public const string PurchaseOrderLinesMismatch = "Danh sách dòng phải đủ mọi dòng của đơn mua, không thêm hoặc bớt.";
    public const string PurchaseOrderPriceRequired = "Vui lòng nhập đơn giá lớn hơn 0 cho mọi dòng trước khi đặt hàng.";
    public const string PurchaseOrderQtyLocked = "Đơn đã đặt hàng, không đổi được số lượng hoặc nhà cung cấp.";
    public const string KpiExceedsStock = "KPI theo ngày còn phải làm ({0}) vượt BTP khả dụng ({1}): kho còn {2}, tổ đang giữ {3}, tổ khác cần lấy từ kho {4}.";
    public const string ProductSpecComponentDuplicate = "Tên thành phần của mã hàng bị trùng.";
    public const string ProductSpecVariantDuplicate = "Màu – size của mã hàng bị trùng.";
    public const string ProductSpecColorDuplicate = "Mã hàng đang có hai màu trùng tên \"{0}\".";
    public const string ProductSpecNormReference = "Định mức phải dùng thành phần và màu có trong danh sách.";
    public const string ProductSpecVariantFromOrders = "Màu – size lấy từ đơn hàng, không thêm ở màn định mức.";
    public const string ProductSpecNormDuplicate = "Mỗi NVL chỉ khai một dòng cho mỗi thành phần và màu.";
    public const string ProductSpecMarkerDuplicate = "Mỗi nhóm bìa chỉ khai mỗi chi tiết và mỗi màu một lần.";
    public const string ProductSpecMarkerReference = "Nhóm bìa phải dùng chi tiết cắt (PANEL) của mã hàng và màu có trong danh sách màu – size.";
    public const string ProductSpecMarkerIncomplete = "Mỗi nhóm bìa phải có chi tiết cắt và ít nhất một màu dùng nhóm.";
    public const string ProductSpecPanelWithoutMarker = "Màu {0}: chi tiết cắt \"{1}\" chưa nằm trong nhóm bìa nào của màu này.";
    public const string ProductSpecPanelManyMarkers = "Màu {0}: chi tiết cắt \"{1}\" nằm trong hơn một nhóm bìa của màu này.";
    public const string ProductSpecMarkerNoFabric = "Nhóm bìa {0}, màu {1}: các chi tiết của nhóm chưa có vải trong định mức của màu này.";
    public const string ProductSpecMarkerManyFabrics = "Nhóm bìa {0}, màu {1}: các chi tiết dùng vải khác nhau. Một bìa chỉ trải trên một vải: chuyển màu {1} sang dạng bìa riêng, hoặc tách chi tiết khác vải sang nhóm khác.";
    public const string ProductSpecMarkerGroupLocked = "Nhóm bìa {0} đang có bìa của đơn {1} chưa xong: không đổi chi tiết của nhóm. Sửa hoặc xóa bìa của đơn trước.";
    public const string ProductSpecLayoutGroups = "Màu {0} và màu {1} cùng dùng nhóm bìa {2} nên phải cùng một dạng bìa: hai màu dùng chung mọi nhóm bìa.";
    public const string ProductSpecMarkerGroupInUse = "Không bỏ được nhóm bìa đang có bìa của đơn hàng; xóa bìa của đơn trước.";
    public const string OrderMarkerOrderClosed = "Đơn hàng đã dừng, đã hủy hoặc đã giao xong, không sửa bìa cắt được.";
    public const string OrderMarkerProductNotInOrder = "Mã hàng không có trong đơn hàng.";
    public const string OrderMarkerCodeDuplicate = "Mã bìa bị trùng trong cùng một nhóm bìa.";
    public const string OrderMarkerGroupWithoutFabric = "Nhóm bìa {0} chưa khai vải theo màu áo ở định mức mã hàng.";
    public const string OrderMarkerSizeNotInOrder = "Bìa {0}: size {1} không có trong đơn ở các màu dùng nhóm bìa của bìa.";
    public const string OrderMarkerAuditSummary = "Cập nhật bìa cắt của đơn";

    // DEV-ALL-115: nhập Excel định mức mã hàng + bìa của đơn
    public const string SpecImportExcelInvalid = "File Excel sai mẫu, không đọc được. Hãy dùng file mẫu của hệ thống.";
    public const string SpecImportNothing = "File không có thay đổi nào hợp lệ để nhập.";
    public const string SpecImportDone = "Đã nhập: {0} thành phần, {1} dòng định mức, {2} nhóm bìa, {3} bìa của đơn.";
    public const string SpecImportSummary = EmployeeImportSummary;
    public const string SpecImportDuplicateRow = "Trùng với dòng {0}.";
    public const string SpecImportHasErrors = "File còn dòng lỗi nên chưa lưu gì. {0}";
    public const string SpecImportErrorRow = "Dòng {0}: {1}";
    public const string SpecImportMarkerStatusInvalid = "Trạng thái bìa chỉ nhận ACTIVE hoặc DISCONTINUED.";
    public const string SpecImportSizeNotInOrder = "Size {0} không có trong đơn.";
    public const string SpecImportNameTooLong = "Tên chi tiết tối đa 100 ký tự.";
    public const string SpecImportPiecesRange = "Số chi tiết / áo từ 1 đến 99.";
    public const string SpecImportNoteTooLong = "Ghi chú quy cách tối đa 200 ký tự.";
    public const string SpecImportColorUnknown = "Màu \"{0}\" chưa có trong đơn hàng nào của mã hàng này.";
    public const string SpecImportComponentUnknown = "Chi tiết \"{0}\" chưa có ở mã hàng (thêm ở bảng Thành phần).";
    public const string SpecImportComponentNotPanel = "Chi tiết \"{0}\" là phụ liệu (TRIM); nhóm bìa chỉ gồm chi tiết cắt (PANEL).";
    public const string SpecImportMaterialUnknown = "Mã NVL \"{0}\" không có trong danh mục NVL đang dùng.";
    public const string SpecImportMaterialDiscontinued = "Mã NVL \"{0}\" đã ngừng sử dụng.";
    public const string SpecImportMaterialCodeTooLong = "Mã NVL tối đa 30 ký tự.";
    public const string SpecImportMaterialNameTooLong = "Tên NVL tối đa 200 ký tự.";
    public const string SpecImportMaterialUnitTooLong = "Đơn vị tối đa 20 ký tự.";
    public const string SpecImportTypeInvalid = "Loại phải là PANEL (vải cắt) hoặc TRIM (phụ liệu).";
    public const string SpecImportMarkerNoRange = "Nhóm bìa từ 1 đến {0}.";
    public const string SpecImportGroupUnknown = "Nhóm bìa {0} chưa khai ở mã hàng (bảng Nhóm bìa).";
    public const string SpecImportNoSizeOfOrder = "Bìa không có size nào của đơn.";
    public const string SpecImportSizesIgnored = "Cột size {0} không có trong đơn nên bị bỏ qua.";
    public const string SpecImportOtherProductRow = "Mã hàng \"{0}\" không phải mã hàng đang nhập ({1}) nên không nhập được. Đổi mã hàng hoặc xóa dòng này.";
    public const string SpecImportOtherProductRows = "{0} dòng bìa của mã hàng khác bị bỏ qua.";
    public const string SpecImportMarkersSkipped = "Chưa chọn đơn hàng nên bảng Bìa của đơn bị bỏ qua.";
    public const string SpecImportMarkerCheckLater = "Bìa của đơn sẽ được kiểm lại đầy đủ (size theo màu, vải của nhóm) khi bấm Nhập, sau khi lưu định mức.";
    public const string SpecImportRemovedDone = " Đã xóa {0} dòng cũ không có trong file (chưa được dùng ở đâu).";
    public const string SpecImportKeptUsed = "Giữ nguyên, không xóa vì đã được dùng ở bảng khác: {0}.";
    public const string SpecImportNoChange = "Không có thay đổi nào so với dữ liệu đang có.";
    // DEV-ALL-121: nhập riêng từng bảng từ form mã hàng
    public const string SpecImportPartUnknown = "Bảng \"{0}\" không hợp lệ (chỉ nhận components, norms, groups, markers).";
    // DEV-ALL-122: popup kiểm tra Excel trước khi lưu
    public const string SpecImportPendingColor = "Màu {0} chưa có ở mã hàng — tự tạo khi bấm Lưu.";
    public const string SpecImportPendingMarker = "Bìa của đơn kiểm khi Lưu đơn (cần đơn có mã hàng này).";
    public const string OrderMaterialPendingOrder = "Kiểm đầy đủ khi Lưu đơn (cần đơn).";
    public const string MaterialNotInCatalog =
        "NVL \"{0}\" chưa có trong danh mục NVL. Khi Xác nhận sẽ hỏi có thêm vào danh mục không; không thêm thì dòng này bị bỏ qua khi lưu.";
    public const string ExcelBundleEmpty = "File không có bảng nào nhận được (Mã hàng, Thành phần, Định mức NVL, Nhóm bìa, Bìa của đơn, NVL của đơn, NVL). Hãy dùng file mẫu.";
    // DEV-ALL-192: sheet NVL (thông tin đầy đủ của NVL) đi kèm file nhập.
    public const string MaterialSheetMissing = "File Excel sai mẫu: không có bảng có cột 'Mã NVL', 'Tên NVL' và 'Loại'. Hãy dùng file mẫu của hệ thống.";
    public const string MaterialSheetTypeInvalid = "Loại NVL phải là FABRIC (vải) hoặc TRIM (phụ liệu).";
    public const string MaterialSheetConflict = "NVL \"{0}\" trùng mã với NVL trong hệ thống nhưng khác thông tin ({1}). Sửa cho giống hệ thống hoặc đổi mã.";
    public const string MaterialSheetPendingConflict =
        "NVL \"{0}\" trùng mã với NVL đã nhập ở NVL của đơn nhưng khác thông tin ({1}). Sửa cho giống hoặc đổi mã.";
    public const string MaterialSheetNew = "NVL \"{0}\" chưa có trong danh mục: sẽ được thêm vào danh mục khi lưu.";
    public const string MaterialFieldName = "tên";
    public const string MaterialFieldType = "loại";
    public const string MaterialFieldUnit = "đơn vị";
    public const string MaterialFieldColor = "màu";
    public const string MaterialFieldWidth = "khổ vải";
    public const string SpecImportGroupColorsSkipped =
        "Nhóm bìa {0}: bỏ qua màu {1} (mã hàng chưa có màu này trong đơn hàng nào).";
    public const string SpecImportPartMissing = "File không có bảng {0}. Kiểm tra tên cột trên dòng tiêu đề (dùng file mẫu).";

    // DEV-ALL-120: tạo mã hàng hàng loạt từ Excel
    public const string ProductImportSingleOnly = "Chỉ nhập một mã hàng mỗi lần. Xóa dòng này (mã hàng khác tạo ở lần nhập riêng).";
    public const string ProductImportExists = "Mã hàng đã có, bỏ qua.";

    // DEV-ALL-118: nhập dòng hàng của đơn từ Excel
    public const string OrderImportProductUnknown = "Mã hàng \"{0}\" không có trong danh mục.";
    public const string OrderImportProductInactive = "Mã hàng \"{0}\" đã ngừng sản xuất.";
    public const string OrderImportColorTooLong = "Màu tối đa 50 ký tự.";
    public const string OrderImportSizeInvalid = "Size không được trống và tối đa 10 ký tự.";
    public const string OrderImportQtyInvalid = "Số lượng mỗi size phải là số nguyên dương.";
    public const string OrderImportSizeDuplicate = "Một size xuất hiện hai lần trong dòng.";
    public const string OrderImportPriceInvalid = "Đơn giá CMT từ 0 đến 100.000.000, tối đa 2 số lẻ.";
    public const string OrderImportQtyTooLarge = "Số lượng mỗi size tối đa 1.000.000.";
    public const string OrderImportNoQty = "Dòng chưa có số lượng size nào.";
    public const string OrderImportPriceMismatch = "Mã hàng {0} có đơn giá CMT khác dòng trước: mỗi mã hàng một đơn giá.";
    public const string ProductSpecPanelManyFabrics = "Chi tiết cắt \"{0}\" màu {1} khai hơn một vải. Mỗi chi tiết cắt chỉ một vải: tách vải lót, mex, bo thành chi tiết riêng (vd \"Lót {0}\", \"Mex {0}\").";
    public const string ProductSpecMaterialInvalid = "NVL trong định mức không tồn tại hoặc đã ngừng dùng.";
    public const string ProductVariantInactive = "Màu – size {0} của mã hàng {1} đã ngừng sản xuất.";
    public const string PurchaseOrderOrderDateFuture = "Ngày đặt hàng không được sau hôm nay.";
    public const string PurchaseOrderDeliveryCountInvalid = "Số lần nhà cung cấp dự kiến giao phải từ 1 trở lên.";
    public const string PurchaseOrderPlaced = "Đã đặt hàng. Kế toán sẽ xác nhận thanh toán.";
    public const string PurchaseOrderCancelled = "Đã hủy đơn mua.";
    public const string PurchaseOrderRepriced = "Đã cập nhật đơn giá và gửi lại Kế toán.";
    public const string PaymentConfirmed = "Đã xác nhận thanh toán đơn mua.";
    public const string PaymentReturned = "Đã trả lại Quản đốc kèm lý do.";
    public const string PaymentMethodInvalid = "Hình thức thanh toán phải là chuyển khoản hoặc tiền mặt.";
    public const string PaymentAmountInvalid = "Số tiền thanh toán phải lớn hơn 0.";
    public const string PaymentAmountExceedsTotal = "Số tiền thanh toán không được lớn hơn số còn phải thanh toán (giá trị đơn mua hoặc giá trị thực tế, trừ số đã thanh toán).";
    public const string PaymentUpdated = "Đã sửa lần thanh toán.";
    public const string FinalAmountSaved = "Đã lưu giá trị chốt của đơn hàng.";
    public const string FinalAmountReasonRequired = "Phải nhập lý do khi chốt hoặc đổi giá trị đơn hàng.";
    public const string FinalAmountBelowPaid = "Giá trị chốt không phù hợp với số đã thanh toán: tổng đã thanh toán phải nằm giữa 0 và giá trị chốt.";
    public const string OrderPaymentNeedFinalAmount = "Phải chốt giá trị đơn hàng trước khi ghi nhận thanh toán.";
    public const string OrderPaymentAmountInvalid = "Số tiền thanh toán phải khác 0 (dương: khách trả, âm: mình trả khách).";
    public const string OrderPaymentOutOfRange = "Tổng đã thanh toán phải nằm giữa 0 và giá trị chốt của đơn hàng.";
    public const string OrderPaymentAdded = "Đã ghi nhận lần thanh toán.";
    public const string PaymentEditExpired = "Đã quá 24 giờ kể từ lúc nhập nên không sửa được lần thanh toán này.";
    public const string PaymentEditReasonRequired = "Phải nhập lý do khi sửa lần thanh toán.";
    // DEV-ALL-129: đơn Chốt không bù — Kế toán nhập Tổng giá trị thực tế
    public const string PaymentActualAmountRequired = "Nhập giá trị thực tế của đơn Chốt không bù (lớn hơn 0) trước khi thanh toán.";
    public const string ActualAmountEditReasonRequired = "Phải nhập lý do khi sửa giá trị thực tế.";
    public const string PurchaseOrderEditExpired = "Đơn mua chỉ sửa được trong 24 giờ kể từ lúc tạo.";
    public const string PurchaseOrderEditLocked = "Đơn mua đã có phiếu nhập hoặc đã thanh toán nên không sửa được.";
    public const string PurchaseOrderEditReasonRequired = "Phải nhập lý do khi sửa đơn mua.";
    public const string PurchaseOrderUpdated = "Đã sửa đơn mua.";
    public const string PaymentProofRequired = "Mỗi lần thanh toán phải đính kèm ít nhất một ảnh chứng từ mới (tải ảnh lên trước khi xác nhận).";
    public const string ActualAmountSaved = "Đã lưu giá trị thực tế của đơn mua.";
    public const string ActualAmountEditExpired = "Giá trị thực tế chỉ sửa được trong 24 giờ kể từ lần nhập đầu tiên.";
    public const string FinalAmountFirstEntry = "Nhập lần đầu";   // lý do ghi sẵn khi chưa nhập lý do (CK_CustomerOrder_Final)
    public const string FinalAmountEditExpired = "Giá trị chốt chỉ sửa được trong 24 giờ kể từ lần nhập đầu tiên.";
    public const string PaymentActualAmountExceedsTotal = "Tổng giá trị thực tế không được lớn hơn tổng giá trị đơn mua.";
    public const string PaymentActualBelowPaid = "Tổng giá trị thực tế không được nhỏ hơn số đã thanh toán.";
    public const string PaymentAmountExceedsActual = "Số tiền thanh toán không được lớn hơn tổng giá trị thực tế (trừ số đã thanh toán).";
    public const string PaymentDateRequired = "Vui lòng chọn ngày thanh toán.";
    public const string PaymentDateFuture = "Ngày thanh toán không được sau hôm nay.";
    public const string PaymentDateBeforeOrder = "Ngày thanh toán không được trước ngày đặt hàng.";
    public const string PurchaseOrderLineMaterialAmbiguous = "Mỗi dòng chỉ chọn NVL có sẵn hoặc nhập NVL mới.";
    public const string DeliveryDateDuplicated = "Ngày giao của các lần không được trùng nhau.";
    public const string NumberTooLarge = "Số lượng hoặc số tiền vượt giới hạn cho phép.";
    public const string NotifyIncomingCustomerTitle = "Khách sẽ cấp NVL";
    public const string NotifyIncomingCustomerBody = "Đơn {0}: khách cấp {1} {2} {3}. Xem màn NVL chờ nhận để lập phiếu nhập khi hàng về.";
    public const string NotifyCustomerDeliveryBody = "Đơn {0}: khách dự kiến giao NVL {1} lần, {2}. Xem màn NVL chờ nhận để lập phiếu nhập khi hàng về.";
    public const string NotifyIncomingPoTitle = "Có đơn mua NVL chờ nhận";
    public const string NotifyIncomingPoBody = "Đơn mua {0} (NCC {1}) đã đặt hàng. Xem màn NVL chờ nhận để lập phiếu nhập khi hàng về.";
    public const string NotifyPoPlacedTitle = "Đơn mua chờ thanh toán";
    public const string NotifyPoPlacedBody = "Đơn mua {0} (NCC {1}) đã đặt hàng, chờ xác nhận thanh toán.";
    public const string NotifyPoPaidTitle = "Đơn mua đã thanh toán";
    public const string NotifyPoPaidBody = "Đơn mua {0} đã được Kế toán xác nhận thanh toán.";
    public const string NotifyPoReturnedTitle = "Đơn mua bị trả lại";
    public const string NotifyPoReturnedBody = "Kế toán trả lại đơn mua {0}: {1}";
    public const string NotifyPoRepricedTitle = "Đơn mua chờ thanh toán lại";
    public const string NotifyPoRepricedBody = "Đơn mua {0} đã được Quản đốc cập nhật đơn giá.";

    // --- Công đoạn + đơn giá (UC25, UC26), phân công (UC52), sản lượng (UC55), QC (UC57), hàng hỏng (UC56) ---
    public const string ProductionSewingTeamOnly = "Chức năng này chỉ dành cho tổ trưởng / tổ phó tổ may.";
    /// <summary>QA/QC thuộc một tổ may; tài khoản chưa gán tổ may thì không nhập QC / bàn giao thành phẩm được.</summary>
    public const string QcSewingTeamRequired = "Tài khoản QA/QC chưa thuộc tổ may nào. Nhờ Admin gán QA/QC vào một tổ may rồi đăng nhập lại.";
    public const string OperationComponentInvalid = "Công đoạn chỉ gắn chi tiết vải (PANEL) của đúng mã hàng; phụ liệu không gắn công đoạn.";
    // ---- Khổ vải / khổ bìa (DEV-ALL-102); {0} là tên trường ----
    public const string WidthPositive = "{0} phải lớn hơn 0.";
    public const string WidthTooLarge = "{0} tối đa 3,5 m.";
    public const string WidthDecimals = "{0} tối đa {1} số lẻ.";
    public const string OperationCodeDuplicate = "Mã công đoạn đã tồn tại trong mã hàng này.";
    public const string OperationSequenceDuplicate = "Số thứ tự công đoạn đã tồn tại trong mã hàng này.";
    public const string OperationProductRequired = "Vui lòng chọn mã hàng.";
    public const string MaterialCodeFormat = "Mã NVL chỉ gồm chữ không dấu, số và các ký tự . _ -";
    public const string OperationCodeFormat = "Mã công đoạn chỉ gồm chữ không dấu, số và các ký tự . _ -";
    public const string OperationCodeTooLong = "Mã công đoạn tối đa 30 ký tự.";
    public const string OperationStandardTimeInvalid = "Thời gian chuẩn phải lớn hơn 0.";
    public const string OperationFinalMustBeSewing = "Công đoạn cuối phải là công đoạn của tổ may.";
    public const string OperationHasOpenWork = "Không ngừng dùng được: công nhân còn việc đang giao hoặc chưa làm xong của công đoạn này trong đơn đang mở. Hãy thu hồi việc trước.";
    public const string OperationGroupDuplicate = "Tên nhóm công đoạn đã có trong mã hàng này.";
    public const string OperationGroupProductMismatch = "Công đoạn và nhóm phải cùng mã hàng.";
    public const string OperationDuplicateInRequest = "Công đoạn bị chọn trùng.";
    public const string OperationFinalStepExists = "Mã hàng này đã có công đoạn may cuối đang dùng. Chỉ được một công đoạn cuối.";
    public const string OperationFinalStepRequired = "Không ngừng dùng được: đây là công đoạn may cuối đang dùng duy nhất của mã hàng. Hãy chọn công đoạn cuối khác trước.";
    public const string OperationNotActive = "Công đoạn đã ngừng dùng.";
    public const string OperationImportSttOutOfRange = "STT vượt giới hạn (1–32767).";
    public const string OperationProductMismatch = "Công đoạn không thuộc mã hàng của dòng đơn này.";
    public const string OperationExcelInvalid = "File Excel sai mẫu: không đọc được bảng bước công việc.";
    public const string OperationExcelEmpty = "File Excel không có công đoạn hợp lệ nào để nhập.";
    public const string OperationImportSheetNotFound = "Không tìm thấy sheet đã chọn trong file Excel.";
    public const string OperationImportRemoved = " Đã xóa {0} công đoạn không có trong file (chưa từng dùng).";
    public const string OperationImportRemoveReason = "Nhập Excel thay thế: không có trong file, chưa từng dùng";
    public const string OperationImportDone =
        "Đã nhập công đoạn: thêm {0}, cập nhật {1}, không đổi {2}. Đơn giá: thêm {3}, cập nhật {4}, không đổi {5}, bỏ qua {6}.";
    public const string NotifyPieceRatesImportedBody = "Sheet {0}: có {1} đơn giá công đoạn mới nhập từ Excel đang chờ duyệt.";
    public const string OperationImportFinalNotFound = "Số thứ tự công đoạn cuối không có trong các dòng hợp lệ của file.";
    public const string OperationImportFinalRequired = "Chọn công đoạn cuối trước khi nhập: mã hàng chưa có công đoạn cuối.";
    // DEV-ALL-116: cột NHÓM CÔNG ĐOẠN, CHI TIẾT, CUỐI khi nhập công đoạn
    public const string OperationImportManyFinals = "Cột CUỐI chỉ được đánh x ở một công đoạn.";
    public const string OperationImportComponentUnknown = "\"{0}\" chưa có ở mã hàng";
    public const string OperationImportComponentNotPanel = "\"{0}\" là phụ liệu (TRIM), công đoạn chỉ gắn chi tiết cắt (PANEL)";
    public const string OperationImportComponentsSkipped = "Chi tiết không gắn vào công đoạn (bỏ qua): {0}.";
    public const string OperationImportGroupChange = "Nhóm: {0} → {1}";
    public const string OperationImportComponentChange = "Chi tiết: {0} → {1}";
    public const string OperationImportNone = "(trống)";
    // DEV-ALL-213: đơn giá chia từ giá tổng theo TGQĐ
    public const string OperationImportSkillMissing = "Thiếu bậc (cột BẬC).";
    public const string OperationImportSkillRange = "Bậc phải là số nguyên từ 1 đến 9.";
    public const string OperationImportSkillNoFactor = "Bậc {0} chưa có hệ số TGQĐ. Nhờ Admin cấu hình hệ số.";
    public const string OperationImportTimeMissing = "Thiếu TGCT (phải lớn hơn 0).";
    public const string OperationImportRateZero = "Đơn giá tính ra bằng 0: kiểm tra lại giá tổng.";
    public const string OperationImportTotalRequired = "Nhập giá tổng của toàn bộ công đoạn.";
    public const string OperationImportTotalInvalid = "Giá tổng phải lớn hơn 0, tối đa 2 số lẻ và không vượt quá {0:N0} đồng.";
    public const string OperationImportHasErrors = "Còn {0} dòng lỗi. Sửa hoặc xóa dòng lỗi rồi nhập, vì giá tổng được chia cho tất cả công đoạn.";
    // DEV-ALL-215: đơn giá đặt và duyệt theo cả mã hàng
    public const string ProductRateNoOperation = "Mã hàng chưa có công đoạn may đang dùng.";
    public const string ProductRateOperationsIncomplete = "Chưa chia được giá: công đoạn {0} thiếu bậc, TGCT hoặc bậc chưa có hệ số.";
    public const string ProductRatePending = "Mã hàng đang có bảng giá hiệu lực {0:dd/MM/yyyy} chờ duyệt. Chờ Admin duyệt hoặc từ chối rồi mới đặt giá mới.";
    public const string ProductRateDateApproved = "Ngày {0:dd/MM/yyyy} đã có đơn giá được duyệt. Chọn ngày hiệu lực khác.";
    public const string ProductRateUnchanged = "Giá không đổi so với giá đang có.";
    public const string ProductRateSubmitted = "Đã gửi duyệt bảng giá của mã hàng.";
    public const string ProductRateApproved = "Đã duyệt bảng giá của mã hàng.";
    public const string ProductRateRejected = "Đã từ chối bảng giá của mã hàng.";
    public const string NotifyProductRateSubmittedBody = "Mã hàng {0}: bảng giá {1} công đoạn, hiệu lực {2:dd/MM/yyyy}, đang chờ duyệt.";
    public const string NotifyProductRateApprovedBody = "Bảng giá mã hàng {0} hiệu lực {1:dd/MM/yyyy} đã được duyệt.";
    public const string NotifyProductRateRejectedBody = "Bảng giá mã hàng {0} hiệu lực {1:dd/MM/yyyy} bị từ chối: {2}";
    public const string OperationImportOnlyFields = "Mã công đoạn, thứ tự, bậc và thời gian chuẩn chỉ đổi được bằng nhập Excel.";
    public const string SkillFactorsSaved = "Đã lưu hệ số TGQĐ.";
    public const string SkillFactorRequired = "Nhập hệ số cho ít nhất một bậc.";
    public const string SkillFactorNotSequential = "Bậc phải đánh số liên tiếp từ 1, mỗi bậc một hệ số.";
    public const string SkillFactorInvalid = "Hệ số phải lớn hơn 0, không quá 10 và tối đa 4 số lẻ.";
    public const string ReplacementCuttingNeedsDefect = "Đơn cắt bù phải gắn với một phiếu hàng hỏng.";
    public const string ReplacementCuttingDefectCancelled = "Phiếu hàng hỏng này đã bị hủy.";
    public const string ReplacementCuttingDefectNotScrap = "Chỉ phiếu hàng hỏng loại Hủy (Scrap) mới cần cắt bù.";
    public const string ReplacementCuttingOtherTeam = "Phiếu hàng hỏng này không thuộc tổ của bạn.";
    public const string ReplacementCuttingOrderMismatch = "Đơn hàng của đơn cắt bù phải là đơn hàng của phiếu hàng hỏng.";
    public const string ReplacementCuttingLines = "Mỗi dòng cắt bù cần có chi tiết cần cắt (không trùng nhau), đúng dòng đơn của phiếu hàng hỏng và số lượng từ 1 đến số hàng đã hủy.";
    public const string ReplacementCuttingDuplicate = "Phiếu hàng hỏng này đã có đơn cắt bù.";
    public const string PieceRateInvalidStatus = "Trạng thái đơn giá không cho phép thao tác này.";
    /// <summary>MSG18 (GBR-11): chưa có đơn giá được duyệt thì không nhập sản lượng.</summary>
    public const string PieceRateNotApproved = "Công đoạn {0} chưa có đơn giá được duyệt hiệu lực đến ngày {1}, chưa nhập được sản lượng.";
    public const string AllocationPieceRateMissing = "Công đoạn {0} chưa có đơn giá được duyệt, chưa giao được cho công nhân.";
    public const string NotifyOperationEditedTitle = "Kế toán chỉnh sửa công đoạn";
    public const string OperationEditFinalSet = "đặt làm công đoạn cuối";
    public const string OperationEditFinalUnset = "bỏ khỏi công đoạn cuối";
    public const string OperationEditSkill = "bậc {0} → {1}";
    public const string OperationEditTime = "TGCT {0} → {1} giây";
    public const string OperationEditNone = "—";
    public const string NotifyOperationEditedBody = "Mã hàng {0}: {1}. Đơn giá có thể cần chia lại và gửi duyệt.";
    public const string NotifyPieceRateSubmittedTitle = "Đơn giá chờ duyệt";
    public const string NotifyPieceRateDecidedTitle = "Đơn giá đã được xử lý";
    public const string AssignmentWorkerInvalid = "Chỉ phân công được cho công nhân đang làm của tổ mình.";
    public const string AssignmentOperationNotSewing = "Chỉ phân công được công đoạn của tổ may.";
    public const string AssignmentIncomplete = "Chưa nhận được BTP: còn {0} công đoạn chưa phân công công nhân ({1}). Vào màn Phân công công đoạn để phân công đủ.";
    public const string AssignmentNoOperations = "Chưa nhận được BTP: mã hàng {0} chưa có công đoạn may đang dùng. Kế toán cần khai công đoạn, sau đó tổ phân công công nhân.";
    public const string AssignmentOrderInvalid = "Đơn hàng không tồn tại hoặc đã đóng.";
    public const string AssignmentNotFound = "Không tìm thấy phân công đang hiệu lực.";
    public const string AssignmentSaved = "Đã lưu phân công.";
    public const string AssignmentOperationsRequired = "Chọn ít nhất một công đoạn.";
    public const string AssignmentOperationsDuplicate = "Công đoạn bị chọn trùng.";
    public const string AssignmentOperationsTooMany = "Mỗi lần giao tối đa {0} công đoạn.";
    public const string AssignmentClosed = "Đã kết thúc phân công.";
    public const string AssignmentCopied = "Đã chép {0} phân công.";
    public const string AssignmentCopySameOrder = "Đơn nguồn và đơn đích phải khác nhau.";
    public const string AssignmentProductNotAllotted = "Mã hàng này chưa được chia cho tổ của bạn. Quản đốc cần chia cho tổ trước.";
    public const string OrderLineNotAllotted = "Màu, size này chưa được chia cho tổ của bạn. Quản đốc cần chia cho tổ trước.";
    public const string OrderLineLabel = "{0} {1}/{2}";
    public const string OrderLineTeamTeamInvalid = "Tổ được chia phải là tổ may đang hoạt động.";
    public const string OrderLineTeamInUse = "Không bỏ được {0}: tổ đã có phiếu cấp BTP của màu, size này, hoặc đây là màu, size cuối của mã hàng mà tổ đã phân công công đoạn, có chỉ tiêu KPI.";
    public const string OrderLineTeamDuplicate = "Tổ may bị chọn trùng.";
    public const string OrderLineTeamLineDuplicate = "Dòng đơn bị chọn trùng.";
    public const string OrderLineTeamNotifyTitle = "Tổ được chia mã hàng mới";
    public const string OrderLineTeamNotifyBody = "Tổ bạn được chia {0} của đơn {1}, vui lòng phân công công đoạn trước khi nhận BTP.";
    /// <summary>{0}=mã đơn đang làm, {1}=% hiện tại (1 chữ số thập phân), {2}=ngưỡng %.</summary>
    public const string TeamOrderBusy =
        "Tổ đang làm đơn {0} (đã nhập kho TP {1}% / đặt). Chỉ giao đơn khác khi đạt từ {2}% hoặc đơn đã đóng.";
    public const string OutputDateFuture = "Không nhập sản lượng cho ngày chưa tới.";
    public const string WorkDateBeforeOrderStart = "Ngày {0} trước ngày nhận đơn {1}. Chỉ ghi, giao việc trong thời gian gia công của đơn (từ ngày nhận đơn đến hôm nay).";
    public const string OutputQtyInvalid = "Số lượng phải là số nguyên không âm.";
    public const string OutputQtyMax = "Số lượng tối đa 1.000.000.";
    public const string OutputTooManyRows = "Một lần lưu tối đa 2.000 dòng sản lượng.";
    public const string OutputRowsRequired = "Chưa có dòng sản lượng nào để lưu.";
    public const string OutputDuplicateRow = "Công đoạn và công nhân bị lặp trong danh sách.";
    public const string OutputTeamRequired = "Quản đốc phải chọn tổ may.";
    /// <summary>MSG16: vượt số BTP tổ / công nhân đã nhận.</summary>
    public const string OutputExceedsCap = "Sản lượng công đoạn {0} vượt số lần được giao ({1}): còn tối đa {2}. Hãy giao thêm việc cho công nhân ở màn Giao việc.";
    public const string OutputExceedsCapTrigger = "Sản lượng vượt số lần được giao cho công nhân ở công đoạn này.";
    public const string OutputLockBusy = "Đang có người khác lưu sản lượng / giao việc cho dòng đơn này. Vui lòng thử lại.";
    /// <summary>DEV-ALL-64: chuyển phần báo vượt từ người cùng công đoạn / phần tổ chưa giao.</summary>
    public const string OutputTransferNotEnough = "Công đoạn {0} báo vượt số được giao {1} lần nhưng người cùng công đoạn và phần tổ chưa giao chỉ còn {2}.";
    public const string OutputTransferNote = "Chuyển sang {0} khi nhập sản lượng ca {1} ngày {2} (báo vượt số được giao).";
    public const string OutputTransferDone = "Đã chuyển {0} lần {1} từ {2} sang {3}.";
    public const string OutputTransferFromPool = "phần tổ chưa giao";
    /// <summary>MSG17: công nhân chưa có chấm công hôm đó (cảnh báo, không chặn).</summary>
    public const string OutputNoAttendanceWarning = "{0} chưa có giờ chấm công ngày {1}.";
    public const string OutputSaved = "Đã lưu sản lượng.";
    /// <summary>MSG20: quá hạn sửa của tổ trưởng / QA-QC, chỉ Quản đốc sửa có lý do.</summary>
    public const string QcUpdateReasonRequired = "Sửa số hàng đạt phải nhập lý do.";
    public const string ProductionEditDeadlinePassed = "Đã quá hạn sửa. Chỉ Quản đốc được sửa và phải nhập lý do.";
    public const string ProductionPeriodLocked = "Tháng {0} đã khóa, không thể thay đổi sản lượng.";
    public const string QcDateFuture = "Không nhập QC cho ngày chưa tới.";
    /// <summary>MSG19: QC vượt số hàng đang có trên chuyền.</summary>
    public const string QcExceedsOnLine = "Số đạt vượt hàng đang có trên chuyền ({0}).";
    public const string QcBatchDuplicate = "Đã có đợt QC cùng ca, giờ, tổ và dòng đơn.";
    public const string QcQtyInvalid = "Số hàng đạt phải là số nguyên lớn hơn 0.";
    public const string QcQtyMax = "Số hàng đạt tối đa 1.000.000.";
    public const string QcBelowHandedOver = "Không giảm hoặc xóa được: tổng QC đạt của dòng đơn còn {0}, thấp hơn số đã bàn giao cho kho thành phẩm ({1}).";
    public const string QcBatchSaved = "Đã lưu đợt QC.";
    public const string QcBatchDeleted = "Đã xóa đợt QC.";
    public const string DefectReasonInvalid = "Lý do lỗi không hợp lệ.";
    public const string DefectTypeInvalid = "Loại phiếu phải là Rework, Scrap hoặc Nhập sai sản lượng.";
    public const string DefectOutputErrorNoOutput = "Công nhân không có sản lượng công đoạn này trong ngày {0} để trừ.";
    public const string DefectOutputErrorExceeds = "Số trừ vượt sản lượng đã nhập: ngày {0} công nhân có {1}, đã trừ {2}, chỉ còn trừ được {3}.";
    public const string DefectOutputErrorBody = "nhập sai sản lượng (đã trừ khỏi sản lượng của bạn)";
    public const string DefectOutputErrorCancelOverCap = "Không hủy được: công nhân đã nhập lại sản lượng, hủy phiếu này sẽ làm sản lượng vượt số lần được giao.";
    public const string DefectNoteRequired = "Lý do 'Khác' bắt buộc ghi chú.";
    public const string DefectInvalidStatus = "Phiếu lỗi này không còn hiệu lực để thao tác.";
    public const string DefectSaved = "Đã ghi phiếu lỗi.";
    public const string DefectCancelled = "Đã hủy phiếu lỗi.";
    public const string DefectUpdated = "Đã cập nhật phiếu lỗi.";
    public const string DefectCancelReasonRequired = "Vui lòng nhập lý do hủy phiếu.";
    public const string DefectUpdateReasonRequired = "Quản đốc sửa phiếu phải nhập lý do.";
    public const string DefectEditWindowPassed = "Đã quá 24 giờ kể từ lúc lập phiếu, tổ trưởng không sửa / hủy được. Liên hệ Quản đốc.";
    public const string DefectOrderClosed = "Đơn hàng đã đóng, không sửa / hủy phiếu lỗi được.";
    public const string DefectHasReplacement = "Phiếu đã có đơn cắt bù {0} ({1}). Hủy đơn cắt bù trước rồi mới sửa / hủy phiếu.";
    public const string DefectIncreaseOverOnLine = "Không tăng được: số tăng thêm {0} vượt số hàng đang trên chuyền của tổ ở dòng đơn này ({1}).";
    public const string DefectExceedsOnLine = "Số lượng vượt hàng đang có trên chuyền của tổ ở dòng đơn này ({0}).";
    public const string DefectNothingChanged = "Phiếu không có thay đổi nào.";
    public const string NotifyDefectTitle = "Bạn có phiếu lỗi mới";
    public const string NotifyDefectBody = "Ngày {0}: {1} cái {2} ở công đoạn {3}. Nếu ghi sai, hãy báo tổ trưởng.";
    public const string NotifyDefectUpdatedTitle = "Phiếu lỗi được chỉnh sửa";
    public const string NotifyDefectUpdatedBody = "Phiếu {0} đã được chỉnh sửa: {1} cái {2} ở công đoạn {3}.";
    public const string NotifyDefectCancelledTitle = "Phiếu lỗi bị hủy";
    // DEV-ALL-212: phiếu QA/QC làm mất SP hoàn thiện của tổ.
    public const string QcBatchFromDefect = "Dòng QC âm này do phiếu {0} (QA/QC làm mất) tạo ra; hãy sửa hoặc hủy phiếu đó ở màn Phiếu lỗi.";
    public const string DefectLimitOnLine = "Hàng đang trên chuyền của tổ ở dòng này";
    public const string DefectLimitHolding = "SP hoàn thiện tổ đang giữ sau khi QA/QC kiểm";
    public const string DefectLimitOutput = "Sản lượng công nhân đã nhập ở công đoạn trong ngày, trừ các lần nhập sai đã ghi";
    public const string DefectQcLossExceeds = "Số QA/QC làm mất ({0}) vượt số sản phẩm hoàn thiện tổ đang giữ sau khi QA/QC kiểm ({1}).";
    public const string DefectQcLossInspectorInvalid = "Người làm mất phải là nhân viên QA/QC còn làm việc của tổ.";
    public const string DefectQcLossTypeLocked = "Không đổi phiếu QA/QC làm mất sang loại khác (hoặc ngược lại); hãy hủy phiếu rồi lập phiếu mới.";
    public const string NotifyQcLossTitle = "Phiếu QA/QC làm mất hàng";
    public const string NotifyQcLossBody = "Tổ trưởng ghi nhận bạn làm mất {0} sản phẩm hoàn thiện của tổ ngày {1} (phiếu {2}). Lý do: {3}";
    public const string NotifyDefectCancelledBody = "Phiếu {0} đã bị hủy, không còn tính vào bạn. Lý do: {1}";

    // DEV-ALL-203: thông báo bảng lương và hủy đơn mua.
    public const string NotifyPayrollSubmittedTitle = "Bảng lương chờ duyệt";
    public const string NotifyPayrollSubmittedBody = "Kế toán đã gửi bảng lương tháng {0}, vui lòng duyệt hoặc từ chối.";
    public const string NotifyPayrollApprovedTitle = "Bảng lương đã được duyệt";
    public const string NotifyPayrollApprovedBody = "Giám đốc đã duyệt bảng lương tháng {0}, tháng đã khóa.";
    public const string NotifyPayrollRejectedTitle = "Bảng lương bị từ chối";
    public const string NotifyPayrollRejectedBody = "Giám đốc từ chối bảng lương tháng {0}: {1}";
    public const string NotifyPoCancelledTitle = "Đơn mua đã bị hủy";
    public const string NotifyPoCancelledBody = "Quản đốc đã hủy đơn mua {0}: {1}";
}
