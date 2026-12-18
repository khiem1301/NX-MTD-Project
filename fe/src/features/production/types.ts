import type { PageParams } from '@/types/api';

/** Vai trò gọi API sản lượng / hàng hỏng (tổ trưởng và tổ phó dùng chung đường dẫn team-leader). */
export type OutputRole = 'team-leader' | 'manager';
export type QcRole = 'qa-qc' | 'manager';
export type PieceRateRole = 'accountant' | 'admin';

export type ShiftCode = 'Morning' | 'Afternoon' | 'Overtime';
/** Bộ lọc màn sản lượng: ca thật để nhập, hoặc Cả ngày chỉ xem tổng. */
export type ShiftFilter = ShiftCode | 'AllDay';
/** BE trả ca dạng mã DB ("MORNING") ở một số DTO, nhận cả hai dạng khi gửi lên; ALL = lưới xem cả ngày. */
export type ShiftValue = ShiftCode | 'MORNING' | 'AFTERNOON' | 'OVERTIME' | 'ALL';

// ---------- KI-01: công đoạn + đơn giá ----------

export type OperationStatus = 'Active' | 'Discontinued';

/** Đơn giá mới nhất của công đoạn nếu chưa thành đơn giá hiện hành (Nháp, Chờ duyệt, Bị từ chối, hoặc đã duyệt nhưng chưa tới ngày hiệu lực). */
export type OperationRate = {
  pieceRateId: number;
  rate: number;
  effectiveDate: string;
  status: PieceRateStatus;
  rejectReason: string | null;
};

export type Operation = {
  operationId: number;
  productId: number;
  productCode: string;
  operationCode: string;
  operationName: string;
  stationSequence: number;
  skillLevel: number | null;
  standardTimeSec: number | null;
  teamType: 'Sewing' | 'Cutting';
  isFinalStep: boolean;
  status: OperationStatus;
  currentRate: number | null;
  nextRate: OperationRate | null;
  /** Đơn giá đã duyệt, chưa tới ngày hiệu lực, gần nhất; cột Đơn giá chỉ hiện bản này. */
  upcomingRate: OperationRate | null;
  operationGroupId: number | null;
  /** Nhóm chứa công đoạn này (vd "May tay"). */
  groupName: string | null;
  /** Các chi tiết (thành phần) công đoạn làm trên đó. */
  componentIds: number[];
};

/** Dòng xem trước khi nhập công đoạn từ Excel. Action: dòng nào thêm mới / cập nhật / không đổi / lỗi. */
export type OperationImportAction = 'New' | 'Update' | 'Unchanged' | 'Error';
export type OperationImportRateAction = 'None' | 'New' | 'Update' | 'Unchanged' | 'Skipped';

export type OperationImportRow = {
  rowNumber: number;
  stt: number;
  operationCode: string;
  operationName: string | null;
  skillLevel: number | null;
  standardTimeSec: number | null;
  equipment: string | null;
  /** DEV-ALL-213: TGQĐ = TGCT × hệ số bậc. */
  convertedTime: number | null;
  /** Phần của giá tổng; null khi chưa nhập giá tổng hoặc còn dòng lỗi. */
  rate: number | null;
  action: OperationImportAction;
  error: string | null;
  /** Cách xử lý đơn giá: None (chưa chia) | New | Update | Unchanged | Skipped. */
  rateAction: OperationImportRateAction;
  rateNote: string | null;
  /** DEV-ALL-116: cột NHÓM CÔNG ĐOẠN / CHI TIẾT (null khi file không có cột), và nhóm / chi tiết đổi thế nào. */
  groupName: string | null;
  componentNames: string[] | null;
  changeNote: string | null;
  /** Cảnh báo không chặn dòng, vd chi tiết ở cột CHI TIẾT không gắn được. */
  warning: string | null;
};

/** DEV-ALL-213: hệ số quy đổi TGQĐ của một bậc (Admin cấu hình). */
export type SkillFactor = { skillLevel: number; factor: number };

export type SkillFactors = { factors: SkillFactor[] };

export type OperationImportPreview = {
  sheetName: string;
  sheetNames: string[];
  productText: string | null;
  newCount: number;
  updateCount: number;
  unchangedCount: number;
  errorCount: number;
  productHasFinalStep: boolean;
  rateNewCount: number;
  rateUpdateCount: number;
  rateUnchangedCount: number;
  rateSkippedCount: number;
  rows: OperationImportRow[];
  skillFactors: SkillFactor[];
  totalConvertedTime: number;
  /** Tổng đơn giá đã chia (sau làm tròn từng dòng); null khi chưa chia. */
  rateSum: number | null;
  hasGroupColumn: boolean;
  hasComponentColumn: boolean;
  /** STT của dòng đánh x ở cột CUỐI: màn hình chọn sẵn làm công đoạn cuối. */
  finalSttInFile: number | null;
  /** DEV-ALL-238: công đoạn cuối đang giữ ("mã tên") và dòng của nó trong file (nếu có). */
  currentFinalStep: string | null;
  currentFinalStt: number | null;
  /** Chế độ thay thế: công đoạn sẽ ngừng dùng vì không có trong file; và công đoạn đang có việc mở nên giữ nguyên. */
  removeCount: number;
  removed: string[] | null;
  blocked: string[] | null;
  /** Số dòng có cảnh báo (chi tiết không gắn được). */
  warningCount: number;
  /** DEV-ALL-215: công đoạn đang dùng không có trong file, cũng được chia giá tổng. */
  outsideFile: string[] | null;
  /** Lý do chưa đặt được bảng giá mới; có thì chưa nhập được. */
  rateProblem: string | null;
};

export type OperationImportResult = {
  created: number;
  updated: number;
  unchanged: number;
  rateCreated: number;
  rateUpdated: number;
  rateUnchanged: number;
  rateSkipped: number;
  removed: number;
};

export type OperationImportParams = {
  productId: number;
  sheetName?: string;
  finalStt?: number;
  /** Đổi công đoạn cuối đang có sang dòng finalStt. */
  moveFinal?: boolean;
  /** Ngày hiệu lực của đơn giá chia từ giá tổng (yyyy-MM-dd). */
  effectiveDate?: string;
  /** DEV-ALL-213: giá tổng của toàn bộ công đoạn, bắt buộc khi nhập. */
  totalPrice?: number;
  /** Gửi Admin duyệt luôn (Chờ duyệt) thay vì để Nháp. */
  submitRates?: boolean;
  /** Thay thế: công đoạn may đang dùng không có trong file bị ngừng dùng. */
  replace?: boolean;
};

/** Một dòng công đoạn đã đọc từ file và sửa trên màn hình (khớp OperationExcelRowDto của BE). */
export type OperationExcelRowBody = {
  rowNumber: number;
  stt: number;
  name: string | null;
  skillLevel: number | null;
  standardTimeSec: number | null;
  equipment: string | null;
  /** Lỗi ô lúc đọc file (vd TGCT không phải số); sửa dòng thì bỏ, máy chủ kiểm lại nội dung. */
  parseError: string | null;
  groupName: string | null;
  componentNames: string[] | null;
  isFinal: boolean;
};

/** Bảng công đoạn gửi lên để kiểm lại / nhập (khớp OperationExcelSheetDto của BE). */
export type OperationExcelSheetBody = {
  sheetName: string;
  productText: string | null;
  hasGroupColumn: boolean;
  hasComponentColumn: boolean;
  rows: OperationExcelRowBody[];
};

/** API công đoạn theo vai trò: Admin không đặt được đơn giá (DEV-ALL-50). */
export type OperationRole = 'accountant' | 'admin';

/** Nhóm công đoạn của mã hàng; `operationCount` tính cả công đoạn đã ngừng dùng. */
export type OperationGroup = {
  operationGroupId: number;
  groupName: string;
  operationCount: number;
};

export type SetOperationsGroupPayload = {
  productId: number;
  operationIds: number[];
  operationGroupId: number | null;
};

export type SaveOperationPayload = {
  productId: number;
  operationCode: string;
  operationName: string;
  stationSequence: number;
  skillLevel?: number | null;
  standardTimeSec?: number | null;
  teamType?: 'Sewing' | 'Cutting';
  isFinalStep: boolean;
  groupName?: string | null;
  componentIds?: number[];
};

export type PieceRateStatus = 'Draft' | 'PendingApproval' | 'Approved' | 'Rejected';

export type PieceRate = {
  pieceRateId: number;
  operationId: number;
  operationCode: string;
  operationName: string;
  productId: number;
  productCode: string;
  rate: number;
  effectiveDate: string;
  status: PieceRateStatus;
  submittedAt: string | null;
  approvedAt: string | null;
  approvalNote: string | null;
  rejectReason: string | null;
};

export type PieceRateQuery = Pick<PageParams, 'page' | 'pageSize'> & {
  operationId?: number;
  productId?: number;
  status?: PieceRateStatus;
};

/** DEV-ALL-215: bảng giá của mã hàng = mọi đơn giá cùng ngày hiệu lực. */
export type ProductRate = {
  productId: number;
  productCode: string;
  effectiveDate: string;
  status: PieceRateStatus;
  operationCount: number;
  totalRate: number;
  submittedAt: string | null;
  approvedAt: string | null;
  approvalNote: string | null;
  rejectReason: string | null;
};

export type ProductRateQuery = Pick<PageParams, 'page' | 'pageSize'> & {
  productId?: number;
  status?: PieceRateStatus;
};

export type ProductRateKey = { productId: number; effectiveDate: string };
export type ProductRateItemsQuery = ProductRateKey & { status: PieceRateStatus };
export type SetProductRatePayload = ProductRateKey & { totalPrice: number; submit: boolean };
export type ApproveProductRatePayload = ProductRateKey & { note?: string };
export type RejectProductRatePayload = ProductRateKey & { reason: string };

// ---------- KI-03: phân công ----------

export type OperationAssignment = {
  operationAssignmentId: number;
  orderId: number;
  operationId: number;
  operationCode: string;
  operationName: string;
  productId: number;
  productCode: string;
  workerId: number;
  workerCode: string;
  workerName: string;
  validFrom: string;
  unitRate: number | null;
  rateApproved: boolean;
};

export type OperationOption = {
  operationId: number;
  productId: number;
  productCode: string;
  operationCode: string;
  operationName: string;
  stationSequence: number;
  isFinalStep: boolean;
  groupName: string | null;
  skillLevel: number | null;
  /** Thời gian chuẩn của công đoạn (giây). */
  standardTimeSec?: number | null;
  unitRate: number | null;
  rateApproved: boolean;
};

/** Một dòng đơn (mã hàng × màu × size) của đơn đang mở và các tổ may được chia (DEV-ALL-49). */
export type OrderLineTeamRow = {
  orderLineId: number;
  orderId: number;
  orderCode: string;
  dueDate: string;
  productId: number;
  productCode: string;
  color: string;
  sizeCode: string;
  orderedQty: number;
  teams: { teamId: number; teamCode: string }[];
};

export type OrderLineTeamParams = {
  keyword?: string;
  onlyUnallotted?: boolean;
  page: number;
  pageSize: number;
};

export type SetOrderLineTeamsPayload = { orderLineId: number; teamIds: number[] };

export type AddOrderLineTeamsPayload = { orderLineIds: number[]; teamIds: number[] };

export type AssignPayload = { orderId: number; operationId: number; workerId: number };
export type AssignManyPayload = { orderId: number; workerId: number; operationIds: number[] };
export type CopyAssignmentsPayload = { fromOrderId: number; toOrderId: number };

// ---------- KI-04: sản lượng cuối ca ----------

export type OutputGridRow = {
  operationId: number;
  operationCode: string;
  operationName: string;
  /** Nhóm công đoạn; nhập sản lượng nhóm sẽ điền cho mọi công đoạn trong nhóm. */
  groupName?: string | null;
  workerId: number;
  workerCode: string;
  workerName: string;
  outputRecordId: number | null;
  quantity: number | null;
  unitRate: number | null;
  rateApproved: boolean;
  isOutsideAssignment: boolean;
  noAttendanceWarning: boolean;
  canEdit: boolean;
  editDeadline: string | null;
  rowVer: string | null;
  /** Số lần công nhân đã được giao ở công đoạn này (trần sản lượng). */
  capQty: number;
  /** Tổng sản lượng đã báo của công nhân ở công đoạn này (mọi ca, mọi ngày). */
  reportedQty: number;
  /** Báo vượt số được giao thì chuyển được tối đa chừng này từ người cùng công đoạn còn dư và phần tổ chưa giao. */
  transferableQty: number;
};

export type OutputGrid = {
  workDate: string;
  shiftCode: ShiftValue;
  orderLineId: number;
  sewingTeamId: number;
  receivedFromWarehouse: number;
  rows: OutputGridRow[];
};

export type OutputGridQuery = {
  workDate: string;
  orderLineId: number;
  sewingTeamId?: number;
  /** Khi true: xem tổng cả ngày (không gửi shiftCode ca thật). */
  allDay?: boolean;
  shiftCode?: ShiftCode;
};

export type OutputLineInput = {
  operationId: number;
  workerId: number;
  quantity: number;
  rowVer?: string | null;
};

export type SaveOutputPayload = {
  workDate: string;
  shiftCode: ShiftCode;
  orderLineId: number;
  sewingTeamId?: number;
  reason?: string;
  rows: OutputLineInput[];
  /** true = dòng vượt số được giao thì chuyển phần vượt trước khi lưu (tổ trưởng đã xác nhận). */
  transferExcess?: boolean;
};

export type OutputSaveResult = {
  inserted: number;
  updated: number;
  deleted: number;
  warnings: string[];
};

// ---------- KI-06: QC ----------

export type QcBatch = {
  qcBatchId: number;
  workDate: string;
  shiftCode: ShiftValue;
  batchTime: string;
  sewingTeamId: number;
  sewingTeamCode: string;
  orderLineId: number;
  orderCode: string;
  productCode: string;
  color: string;
  sizeCode: string;
  finishedQty: number;
  inspectorId: number;
  inspectorName: string;
  editDeadline: string;
  canEdit: boolean;
  rowVer: string;
  /** Dòng QC âm do phiếu QA/QC làm mất tạo ra (DEV-ALL-212): chỉ đổi qua phiếu lỗi. */
  defectRecordId?: number | null;
  defectCode?: string | null;
};

export type QcBatchQuery = Pick<PageParams, 'page' | 'pageSize'> & {
  workDate?: string;
  sewingTeamId?: number;
  orderLineId?: number;
};

export type CreateQcBatchPayload = {
  workDate: string;
  shiftCode: ShiftCode;
  batchTime: string;
  orderLineId: number;
  finishedQty: number;
};

export type UpdateQcBatchPayload = { finishedQty: number; reason?: string; rowVer: string };
export type DeleteQcBatchPayload = { reason?: string; rowVer: string };

export type OnLineQty = {
  sewingTeamId: number;
  orderLineId: number;
  received: number;
  finished: number;
  scrap: number;
  onLine: number;
};

// ---------- KI-08: hàng hỏng ----------

/** QcLoss: QA/QC làm mất sản phẩm hoàn thiện của tổ (không có công đoạn, DEV-ALL-212). */
export type DefectType = 'Rework' | 'Scrap' | 'OutputErr' | 'QcLoss';
export type DefectStatus = 'Recorded' | 'Confirmed' | 'Cancelled';
export type DefectReason =
  'SkippedStitch' | 'CrookedSeam' | 'WrongSize' | 'Torn' | 'Stained' | 'Other';

export type Defect = {
  defectRecordId: number;
  defectCode: string;
  workDate: string;
  shiftCode: ShiftValue | null;
  sewingTeamId: number;
  orderLineId: number;
  orderCode: string;
  productCode: string;
  /** null với phiếu QcLoss. */
  operationId: number | null;
  operationCode: string | null;
  operationName: string | null;
  responsibleWorkerId: number;
  responsibleWorkerName: string;
  defectType: DefectType;
  quantity: number;
  defectReasonCode: DefectReason;
  reasonNote: string | null;
  scrapUnitRate: number | null;
  workerNotifiedAt: string | null;
  editDeadline: string;
  status: DefectStatus;
  recordedAt: string;
  canEdit: boolean;
  rowVer: string;
  orderId: number;
  /** Đơn cắt bù của phiếu (mỗi phiếu tối đa một đơn). */
  replacementRequestId: number | null;
  replacementRequestCode: string | null;
  replacementRequestStatus: string | null;
  sewingTeamCode: string;
  /** Lần cập nhật gần nhất (sửa hoặc hủy phiếu). */
  updatedAt: string | null;
};

export type DefectQuery = Pick<PageParams, 'page' | 'pageSize'> & {
  workDate?: string;
  from?: string;
  to?: string;
  /** Tìm theo tên công nhân, mã hàng, tổ, mã phiếu, mã đơn. */
  keyword?: string;
  /** Chỉ Quản đốc lọc theo tổ; tổ trưởng luôn chỉ thấy tổ mình. */
  sewingTeamId?: number;
  status?: DefectStatus;
  defectType?: DefectType;
};

/** Bộ lọc danh sách phiếu hàng hỏng (không gồm số trang). */
export type DefectFilters = Omit<DefectQuery, 'page' | 'pageSize'>;

/** Trần số lượng của phiếu đang nhập (maxQuantity null = chưa đủ thông tin để tính). */
export type DefectLimit = { maxQuantity: number | null; basis: string };

export type DefectLimitQuery = {
  orderLineId: number;
  defectType: DefectType;
  operationId?: number;
  responsibleWorkerId?: number;
  workDate?: string;
  /** Phiếu đang sửa: không tính chính nó vào số đã dùng. */
  exceptDefectId?: number;
};

export type CreateDefectPayload = {
  workDate: string;
  shiftCode?: ShiftCode;
  orderLineId: number;
  operationId: number;
  responsibleWorkerId: number;
  defectType: DefectType;
  quantity: number;
  reasonCode: DefectReason;
  reasonNote?: string;
};

/** Lý do hủy bắt buộc với mọi vai trò. */
export type CancelDefectPayload = { reason: string; rowVer: string };

/** Sửa phiếu: không đổi ngày và dòng đơn. Quản đốc phải nhập lý do sửa. */
export type UpdateDefectPayload = Omit<CreateDefectPayload, 'workDate' | 'orderLineId'> & {
  reason?: string;
  rowVer: string;
};
