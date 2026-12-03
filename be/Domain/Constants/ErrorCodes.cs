namespace NX_MTD.Domain.Constants;

/// <summary>Khai báo một nơi; đồng bộ sang FE src/constants/errorCodes.ts.</summary>
public static class ErrorCodes
{
    public const string AuthInvalidCredentials = "AUTH_INVALID_CREDENTIALS";
    public const string AuthAccountLocked = "AUTH_ACCOUNT_LOCKED";
    public const string AuthAccountDisabled = "AUTH_ACCOUNT_DISABLED";
    public const string AuthInvalidRefreshToken = "AUTH_INVALID_REFRESH_TOKEN";
    public const string AuthUnauthorized = "AUTH_UNAUTHORIZED";
    public const string AuthForbidden = "AUTH_FORBIDDEN";
    public const string CommonValidation = "COMMON_VALIDATION";
    public const string CommonNotFound = "COMMON_NOT_FOUND";
    public const string CommonConcurrencyConflict = "COMMON_CONCURRENCY_CONFLICT";
    public const string CommonInternalError = "COMMON_INTERNAL_ERROR";

    // --- Chấm công & suất ăn (Minh) ---
    public const string AttendanceEmployeeNotFound = "ATTENDANCE_EMPLOYEE_NOT_FOUND";
    public const string AttendanceCodeAlreadyMapped = "ATTENDANCE_CODE_ALREADY_MAPPED";
    public const string AttendanceEmployeeHasCode = "ATTENDANCE_EMPLOYEE_HAS_CODE";
    public const string AttendanceCodeNotFound = "ATTENDANCE_CODE_NOT_FOUND";
    public const string AttendancePeriodLocked = "ATTENDANCE_PERIOD_LOCKED";
    public const string AttendanceEmptyBatch = "ATTENDANCE_EMPTY_BATCH";
    public const string AttendanceAdjustmentExists = "ATTENDANCE_ADJUSTMENT_EXISTS";
    public const string AttendanceEmployeeInactive = "ATTENDANCE_EMPLOYEE_INACTIVE";
    public const string AttendanceAdjustmentNoTime = "ATTENDANCE_ADJUSTMENT_NO_TIME";
    public const string AttendanceRequestInvalid = "ATTENDANCE_REQUEST_INVALID";
    public const string AttendanceExcelInvalid = "ATTENDANCE_EXCEL_INVALID";
    public const string AttendanceExcelEmpty = "ATTENDANCE_EXCEL_EMPTY";

    // Chung (Phase H)
    public const string CommonDuplicate = "COMMON_DUPLICATE";
    public const string CommonConstraintViolation = "COMMON_CONSTRAINT_VIOLATION";
    public const string CommonDbRule = "COMMON_DB_RULE";

    // Đính kèm (KH-07)
    public const string AttachmentOwnerTypeInvalid = "ATTACHMENT_OWNER_TYPE_INVALID";
    public const string AttachmentPurposeInvalid = "ATTACHMENT_PURPOSE_INVALID";
    public const string AttachmentFileEmpty = "ATTACHMENT_FILE_EMPTY";
    public const string AttachmentFileTooLarge = "ATTACHMENT_FILE_TOO_LARGE";
    public const string AttachmentFileTypeNotAllowed = "ATTACHMENT_FILE_TYPE_NOT_ALLOWED";
    public const string AttachmentLimitReached = "ATTACHMENT_LIMIT_REACHED";
    /// <summary>DEV-ALL-128: vai trò không được tải nhóm ảnh này (vd Thủ kho tải biên bản giao của Kế toán).</summary>
    public const string AttachmentPurposeNotAllowed = "ATTACHMENT_PURPOSE_NOT_ALLOWED";
    /// <summary>DEV-ALL-125: SĐT / email đã dùng cho khách hàng hoặc nhà cung cấp khác.</summary>
    public const string PartnerPhoneDuplicate = "PARTNER_PHONE_DUPLICATE";
    public const string PartnerEmailDuplicate = "PARTNER_EMAIL_DUPLICATE";

    // Đơn từ (KH-06)
    public const string RequestTypeNotAllowed = "REQUEST_TYPE_NOT_ALLOWED";
    public const string RequestInvalidStatus = "REQUEST_INVALID_STATUS";
    public const string RequestLinesInvalid = "REQUEST_LINES_INVALID";
    public const string RequestManualCompleteNotAllowed = "REQUEST_MANUAL_COMPLETE_NOT_ALLOWED";

    // Mã hàng, đơn hàng (KH-08)
    public const string ProductCodeDuplicate = "PRODUCT_CODE_DUPLICATE";
    public const string ProductCodeLocked = "PRODUCT_CODE_LOCKED";
    public const string ProductSpecInvalid = "PRODUCT_SPEC_INVALID";
    public const string OrderMarkerInvalid = "ORDER_MARKER_INVALID";
    /// <summary>DEV-ALL-115: file Excel định mức sai mẫu, hoặc nhập khi còn lỗi / không có gì thay đổi.</summary>
    public const string SpecImportInvalid = "SPEC_IMPORT_INVALID";
    /// <summary>DEV-ALL-121: file Excel không có bảng được yêu cầu (dùng một file nhiều sheet cho mọi mục: mục thiếu bảng thì bỏ qua).</summary>
    public const string ImportTableMissing = "IMPORT_TABLE_MISSING";
    /// <summary>DEV-ALL-118: file Excel dòng hàng của đơn sai mẫu.</summary>
    public const string OrderImportInvalid = "ORDER_IMPORT_INVALID";
    /// <summary>DEV-ALL-120: file Excel mã hàng sai mẫu hoặc không có mã mới.</summary>
    public const string KpiExceedsStock = "KPI_EXCEEDS_STOCK";
    public const string ReceiptPhotoRequired = "RECEIPT_PHOTO_REQUIRED";
    public const string DispatchIssuePhotoRequired = "DISPATCH_ISSUE_PHOTO_REQUIRED";
    public const string DispatchDeliveryPhotoRequired = "DISPATCH_DELIVERY_PHOTO_REQUIRED";
    public const string ReceiptDuplicatePending = "RECEIPT_DUPLICATE_PENDING";
    public const string ProductNotActive = "PRODUCT_NOT_ACTIVE";
    public const string ProductInvalidStatus = "PRODUCT_INVALID_STATUS";
    public const string OrderCodeDuplicate = "ORDER_CODE_DUPLICATE";
    public const string OrderNotEditable = "ORDER_NOT_EDITABLE";
    public const string OrderLimitExceeded = "ORDER_LIMIT_EXCEEDED";
    public const string ProductRateAboveValue = "PRODUCT_RATE_ABOVE_VALUE";
    public const string OrderLineRemoveNotAllowed = "ORDER_LINE_REMOVE_NOT_ALLOWED";
    public const string OrderLineKeyLocked = "ORDER_LINE_KEY_LOCKED";
    public const string OrderInvalidStatus = "ORDER_INVALID_STATUS";
    public const string OrderMaterialsAwaiting = "ORDER_MATERIALS_AWAITING";
    public const string OrderFullyDispatched = "ORDER_FULLY_DISPATCHED";
    public const string CustomerNameDuplicate = "CUSTOMER_NAME_DUPLICATE";
    public const string CustomerNotActive = "CUSTOMER_NOT_ACTIVE";

    // Nhân sự, tài khoản, tổ (KH-10)
    public const string AuthWrongCurrentPassword = "AUTH_WRONG_CURRENT_PASSWORD";
    public const string EmployeeCodeDuplicate = "EMPLOYEE_CODE_DUPLICATE";
    public const string EmployeeAttendanceCodeTaken = "EMPLOYEE_ATTENDANCE_CODE_TAKEN";
    public const string EmployeeNotActive = "EMPLOYEE_NOT_ACTIVE";
    public const string AccountCannotLockSelf = "ACCOUNT_CANNOT_LOCK_SELF";
    public const string AccountInvalidStatus = "ACCOUNT_INVALID_STATUS";
    public const string TeamCodeDuplicate = "TEAM_CODE_DUPLICATE";
    public const string TeamNotActive = "TEAM_NOT_ACTIVE";
    public const string TeamLeaderInvalidTeam = "TEAM_LEADER_INVALID_TEAM";
    public const string TeamLeaderExists = "TEAM_LEADER_EXISTS";
    public const string TeamDeputyExists = "TEAM_DEPUTY_EXISTS";
    public const string TeamHasActiveMembers = "TEAM_HAS_ACTIVE_MEMBERS";
    public const string TeamTransferFutureDate = "TEAM_TRANSFER_FUTURE_DATE";
    public const string TeamTransferLeader = "TEAM_TRANSFER_LEADER";
    public const string TeamMemberNotInTeam = "TEAM_MEMBER_NOT_IN_TEAM";
    public const string TeamMemberHasTeam = "TEAM_MEMBER_HAS_TEAM";
    public const string TeamRemoveLeader = "TEAM_REMOVE_LEADER";
    public const string TeamDismissInvalidRole = "TEAM_DISMISS_INVALID_ROLE";

    // --- Suất ăn (Minh, UC30) ---
    public const string MealTeamNotFound = "MEAL_TEAM_NOT_FOUND";
    public const string MealNotFound = "MEAL_NOT_FOUND";
    public const string MealLocked = "MEAL_LOCKED";               // trigger trg_TeamMeal_Cutoff (THROW 50020)
    public const string MealGuestLocked = "MEAL_GUEST_LOCKED";     // trigger trg_DailyMeal_GuestCutoff (THROW 50021)
    public const string MealNotClosedYet = "MEAL_NOT_CLOSED_YET";
    public const string MealCountExceedsMembers = "MEAL_COUNT_EXCEEDS_MEMBERS";
    public const string MealNoAttendance = "MEAL_NO_ATTENDANCE";
    public const string MealEmployeeNotInTeam = "MEAL_EMPLOYEE_NOT_IN_TEAM";
    public const string EmployeeFloorRoleWebCreateForbidden = "EMPLOYEE_FLOOR_ROLE_WEB_CREATE_FORBIDDEN";
    public const string EmployeeRjNotFound = "EMPLOYEE_RJ_NOT_FOUND";
    public const string EmployeeRjAlreadyImported = "EMPLOYEE_RJ_ALREADY_IMPORTED";

    // --- Bảng lương + khóa tháng (Minh, UC06/UC31/UC32) ---
    public const string PayrollNotFound = "PAYROLL_NOT_FOUND";
    public const string PayrollInvalidStatus = "PAYROLL_INVALID_STATUS";
    public const string PayrollEmpty = "PAYROLL_EMPTY";
    public const string PayrollReasonRequired = "PAYROLL_REASON_REQUIRED";
    public const string PayrollPeriodLocked = "PAYROLL_PERIOD_LOCKED";
    public const string PayrollExcelInvalid = "PAYROLL_EXCEL_INVALID";
    public const string PayrollExcelEmpty = "PAYROLL_EXCEL_EMPTY";
    public const string PayrollFileNotFound = "PAYROLL_FILE_NOT_FOUND";
    public const string PayrollPeriodMonthInvalid = "PAYROLL_PERIOD_MONTH_INVALID";
    public const string PayslipNotFound = "PAYSLIP_NOT_FOUND";

    // --- Chi phí tháng (Minh, UC12/UC33) ---
    public const string MonthlyCostNotFound = "MONTHLY_COST_NOT_FOUND";
    public const string MonthlyCostPeriodMonthInvalid = "MONTHLY_COST_PERIOD_MONTH_INVALID";
    public const string MonthlyCostPeriodLocked = "MONTHLY_COST_PERIOD_LOCKED";
    public const string MonthlyCostExcelInvalid = "MONTHLY_COST_EXCEL_INVALID";
    public const string MonthlyCostExcelEmpty = "MONTHLY_COST_EXCEL_EMPTY";
    public const string ImportFileInvalid = "IMPORT_FILE_INVALID";

    // --- KPI tổ may (Minh, UC19 KPI tổ may — khác UC19 lệnh cắt ở WorkOrderService) ---
    public const string KpiNotFound = "KPI_NOT_FOUND";
    public const string KpiInvalidStatus = "KPI_INVALID_STATUS";
    public const string KpiFinishBlocked = "KPI_FINISH_BLOCKED";
    public const string KpiInvalidReference = "KPI_INVALID_REFERENCE";
    public const string KpiPeriodOverlap = "KPI_PERIOD_OVERLAP";
    public const string KpiPeriodInvalid = "KPI_PERIOD_INVALID";
    public const string KpiExceedsOrderQty = "KPI_EXCEEDS_ORDER_QTY";
    public const string KpiPlanInvalid = "KPI_PLAN_INVALID";

    // --- Doanh thu + hòa vốn (Minh, UC27/UC11) ---
    public const string RevenuePeriodMonthInvalid = "REVENUE_PERIOD_MONTH_INVALID";
    public const string BreakEvenPeriodMonthInvalid = "BREAK_EVEN_PERIOD_MONTH_INVALID";
    public const string BreakEvenNotReady = "BREAK_EVEN_NOT_READY";                 // MSG25 (GBR-17)
    public const string BreakEvenNoOutput = "BREAK_EVEN_NO_OUTPUT";
    public const string BreakEvenNotFound = "BREAK_EVEN_NOT_FOUND";

    // --- Báo cáo kế toán (Minh, UC36 — CHỈ Kế toán) ---
    public const string AccountingReportPeriodMonthInvalid = "ACCOUNTING_REPORT_PERIOD_MONTH_INVALID";

    // Kho, cắt (Thái)
    public const string WarehouseInsufficientStock = "WAREHOUSE_INSUFFICIENT_STOCK";
    public const string WarehouseInvalidStatus = "WAREHOUSE_INVALID_STATUS";
    public const string WarehouseInvalidReference = "WAREHOUSE_INVALID_REFERENCE";
    public const string WarehouseOrderClosed = "WAREHOUSE_ORDER_CLOSED";
    public const string WarehouseTeamMismatch = "WAREHOUSE_TEAM_MISMATCH";
    public const string WarehouseCuttingTeamOnly = "WAREHOUSE_CUTTING_TEAM_ONLY";
    public const string WarehouseInvalidRequest = "WAREHOUSE_INVALID_REQUEST";
    public const string WarehouseMaterialDuplicate = "WAREHOUSE_MATERIAL_DUPLICATE";
    public const string WarehouseMaterialInactive = "WAREHOUSE_MATERIAL_INACTIVE";
    public const string WarehouseMaterialInUse = "WAREHOUSE_MATERIAL_IN_USE";
    public const string WarehouseOrderMaterialDuplicate = "WAREHOUSE_ORDER_MATERIAL_DUPLICATE";
    public const string WarehouseOrderMaterialInUse = "WAREHOUSE_ORDER_MATERIAL_IN_USE";
    /// <summary>DEV-ALL-119: file Excel NVL của đơn sai mẫu hoặc không có gì để nhập.</summary>
    public const string OrderMaterialImportInvalid = "ORDER_MATERIAL_IMPORT_INVALID";
    public const string CuttingQtyExceedsPlan = "CUTTING_QTY_EXCEEDS_PLAN";
    public const string CuttingHandoverExceedsCut = "CUTTING_HANDOVER_EXCEEDS_CUT";
    public const string ReceiptExceedsPurchase = "RECEIPT_EXCEEDS_PURCHASE";
    public const string ReceiptShortageClosed = "RECEIPT_SHORTAGE_CLOSED";
    public const string ReceiptDeliveryCountReached = "RECEIPT_DELIVERY_COUNT_REACHED";
    public const string CustomerDeliveryFull = "CUSTOMER_DELIVERY_FULL";
    public const string FgHandoverExceedsQc = "FG_HANDOVER_EXCEEDS_QC";
    public const string DispatchExceedsOrder = "DISPATCH_EXCEEDS_ORDER";
    public const string AnnouncementInvalid = "ANNOUNCEMENT_INVALID";
    public const string GradeInvalid = "GRADE_INVALID";
    /// <summary>DEV-ALL-148: AI gợi ý bậc chưa cấu hình hoặc Gemini không trả được kết quả.</summary>
    public const string GradeAiUnavailable = "GRADE_AI_UNAVAILABLE";
    public const string EmployeeImportInvalid = "EMPLOYEE_IMPORT_INVALID";
    public const string VehiclePlateDuplicate = "VEHICLE_PLATE_DUPLICATE";
    public const string VehicleInactive = "VEHICLE_INACTIVE";
    public const string VehicleTripInvalid = "VEHICLE_TRIP_INVALID";
    public const string ReturnExceedsIssued = "RETURN_EXCEEDS_ISSUED";
    public const string AllocationExceedsRequired = "ALLOCATION_EXCEEDS_REQUIRED";
    public const string PieceRetrievalExceedsHolding = "PIECE_RETRIEVAL_EXCEEDS_HOLDING";
    public const string ShortageNotResolvable = "SHORTAGE_NOT_RESOLVABLE";
    public const string ShortageExceeded = "SHORTAGE_EXCEEDED";

    // Nhà cung cấp, đơn mua, thanh toán (Minh, MI-07)
    public const string SupplierNameDuplicate = "SUPPLIER_NAME_DUPLICATE";
    public const string SupplierNotActive = "SUPPLIER_NOT_ACTIVE";
    public const string PurchaseOrderInvalidStatus = "PURCHASE_ORDER_INVALID_STATUS";
    public const string PurchaseOrderLinesMismatch = "PURCHASE_ORDER_LINES_MISMATCH";
    public const string PurchaseOrderPriceRequired = "PURCHASE_ORDER_PRICE_REQUIRED";
    public const string PurchaseOrderDateInvalid = "PURCHASE_ORDER_DATE_INVALID";
    public const string PaymentInvalid = "PAYMENT_INVALID";
    public const string PaymentEditExpired = "PAYMENT_EDIT_EXPIRED";

    // Công đoạn, đơn giá, phân công, sản lượng, QC, hàng hỏng (KI-01…KI-11, Minh làm hộ Kiều)
    public const string ProductionForbidden = "PRODUCTION_FORBIDDEN";
    public const string OperationCodeDuplicate = "OPERATION_CODE_DUPLICATE";
    public const string OperationSequenceDuplicate = "OPERATION_SEQUENCE_DUPLICATE";
    public const string OperationInvalid = "OPERATION_INVALID";
    public const string OperationGroupDuplicate = "OPERATION_GROUP_DUPLICATE";
    public const string OperationHasOpenWork = "OPERATION_HAS_OPEN_WORK";
    public const string OperationFinalStepExists = "OPERATION_FINAL_STEP_EXISTS";
    public const string OperationFinalStepRequired = "OPERATION_FINAL_STEP_REQUIRED";
    public const string OperationNotActive = "OPERATION_NOT_ACTIVE";
    public const string OperationProductMismatch = "OPERATION_PRODUCT_MISMATCH";
    public const string OperationExcelInvalid = "OPERATION_EXCEL_INVALID";
    public const string OperationExcelEmpty = "OPERATION_EXCEL_EMPTY";
    public const string OperationImportSheetNotFound = "OPERATION_IMPORT_SHEET_NOT_FOUND";
    public const string OperationImportFinalNotFound = "OPERATION_IMPORT_FINAL_NOT_FOUND";
    public const string OperationImportHasErrors = "OPERATION_IMPORT_HAS_ERRORS";
    public const string OperationImportOnlyFields = "OPERATION_IMPORT_ONLY_FIELDS";
    public const string ReplacementCuttingInvalid = "REPLACEMENT_CUTTING_INVALID";
    public const string PieceRateInvalidStatus = "PIECE_RATE_INVALID_STATUS";
    public const string ProductRatePending = "PRODUCT_RATE_PENDING";
    public const string ProductRateDateApproved = "PRODUCT_RATE_DATE_APPROVED";
    public const string ProductRateUnchanged = "PRODUCT_RATE_UNCHANGED";
    public const string ProductRateNotPriceable = "PRODUCT_RATE_NOT_PRICEABLE";
    public const string PieceRateNotApproved = "PIECE_RATE_NOT_APPROVED";
    public const string AssignmentWorkerInvalid = "ASSIGNMENT_WORKER_INVALID";
    public const string AssignmentIncomplete = "ASSIGNMENT_INCOMPLETE";
    public const string AssignmentOrderInvalid = "ASSIGNMENT_ORDER_INVALID";
    public const string AssignmentOperationNotSewing = "ASSIGNMENT_OPERATION_NOT_SEWING";
    public const string AssignmentProductNotAllotted = "ASSIGNMENT_PRODUCT_NOT_ALLOTTED";
    public const string OrderLineTeamInvalid = "ORDER_LINE_TEAM_INVALID";
    public const string OrderLineTeamInUse = "ORDER_LINE_TEAM_IN_USE";
    /// <summary>Tổ còn đơn khác chưa đạt ngưỡng nhập kho TP / SL đặt.</summary>
    public const string TeamOrderBusy = "TEAM_ORDER_BUSY";
    public const string OutputInvalid = "OUTPUT_INVALID";
    public const string OutputExceedsCap = "OUTPUT_EXCEEDS_CAP";
    public const string ProductionEditDeadlinePassed = "PRODUCTION_EDIT_DEADLINE_PASSED";
    public const string ProductionPeriodLocked = "PRODUCTION_PERIOD_LOCKED";
    public const string QcExceedsOnLine = "QC_EXCEEDS_ON_LINE";
    public const string QcBelowHandedOver = "QC_BELOW_HANDED_OVER";
    public const string QcBatchDuplicate = "QC_BATCH_DUPLICATE";
    public const string DefectInvalid = "DEFECT_INVALID";
    public const string DefectInvalidStatus = "DEFECT_INVALID_STATUS";
}
