import type { StatusLabel } from '@/components/common/StatusTag';
import type { PieceRateStatus } from '../types';

/** DEV-ALL-213: bậc cao nhất cấu hình được hệ số TGQĐ, khớp OperationLimits ở BE. */
export const MAX_SKILL_LEVEL = 9;
export const MAX_SKILL_FACTOR = 10;
export const SKILL_FACTOR_DECIMALS = 4;

export const OPERATIONS_TEXT = {
  title: 'Công đoạn và đơn giá',
  subtitle:
    'Nhập công đoạn của mã hàng từ Excel rồi đặt giá tổng của mã hàng (có ngày hiệu lực), gửi Admin duyệt. Mỗi mã hàng có đúng một công đoạn cuối đang dùng.',
  adminSubtitle:
    'Xem công đoạn, nhóm công đoạn và đơn giá của mã hàng. Kế toán nhập, sửa công đoạn và đặt đơn giá; Admin duyệt bảng giá ngay trên màn này.',
  summary: '{0} công đoạn đang dùng, {1} chưa có nhóm, {2} chưa có đơn giá được duyệt.',
  noRate: 'Chưa có',
  listHint:
    'Bảng giá của các mã hàng. Bấm vào biểu tượng con mắt hoặc chọn mã hàng để xem công đoạn và đơn giá chi tiết. Mã hàng chưa có công đoạn thì Nhập từ Excel hoặc Thêm công đoạn.',
  backToList: 'Quay lại danh sách mã hàng',
  rateFilter: {
    label: 'Đơn giá',
    missing: 'Chưa có giá duyệt ({0})',
    draft: 'Có bản Nháp ({0})',
    pending: 'Đang chờ duyệt ({0})',
    rejected: 'Bị từ chối ({0})',
  },
  finalDiscontinueConfirm:
    'Đây là công đoạn cuối. Ngừng dùng thì mã hàng không còn công đoạn cuối: chưa tính được hàng hoàn thiện và chưa kết thúc được chỉ tiêu KPI cho đến khi chọn công đoạn cuối khác.',
  manageGroups: 'Nhóm công đoạn',
  noGroupFilter: 'Chưa có nhóm ({0})',
  groups: {
    title: 'Nhóm công đoạn của {0}',
    hint: 'Nhóm chỉ để gom và tìm công đoạn, không ảnh hưởng phân công, đơn giá, sản lượng.',
    addPlaceholder: 'Tên nhóm mới, vd May tay',
    add: 'Thêm nhóm',
    name: 'Tên nhóm',
    count: 'Số công đoạn',
    rename: 'Đổi tên',
    remove: 'Xóa nhóm',
    removeConfirm: 'Xóa nhóm này? {0} công đoạn trong nhóm sẽ về chưa có nhóm.',
    empty: 'Mã hàng này chưa có nhóm công đoạn.',
  },
  bulk: {
    selected: 'Đã chọn {0} công đoạn. Xếp vào:',
    group: 'Chọn nhóm',
    noGroups: 'Chưa có nhóm. Thêm ở nút Nhóm công đoạn.',
    apply: 'Xếp nhóm',
    ungroup: 'Bỏ nhóm',
    clear: 'Bỏ chọn',
    tooMany: 'Mỗi lần đổi tối đa {0} công đoạn, hãy bỏ bớt.',
    done: 'Đã đổi nhóm {0} công đoạn.',
    none: 'Các công đoạn đã chọn đã đúng nhóm này, không có gì thay đổi.',
  },
  skillFactors: {
    title: 'Hệ số quy đổi TGQĐ theo bậc',
    hint: 'TGQĐ = TGCT × hệ số của bậc, dùng để chia giá tổng khi Kế toán nhập công đoạn từ Excel. Bậc đánh số liên tiếp từ 1; đổi hệ số không làm đổi đơn giá đã nhập.',
    level: 'Bậc {0}',
    add: 'Thêm bậc',
    remove: 'Xóa bậc {0}',
    factorPlaceholder: 'Nhập hệ số',
    renumbered:
      'Các bậc phía sau đã được đánh số lại. Công đoạn đang ghi số bậc cũ giữ nguyên số bậc, nên lần chia giá sau sẽ tính theo hệ số mới của số bậc đó.',
    reset: 'Bỏ các chỗ đã sửa',
    save: 'Lưu hệ số',
  },
  edit: 'Sửa công đoạn',
  add: 'Thêm công đoạn',
  addTitle: 'Thêm công đoạn',
  addHint:
    'Thêm công đoạn cho mã hàng đang chọn, sau đó đặt lại giá mã hàng để chia cho công đoạn mới.',
  importExcel: 'Nhập từ Excel',
  noFinalStep:
    'Mã hàng này chưa có công đoạn cuối. Bấm "Sửa" ở công đoạn cuối của quy trình và tick "Là công đoạn cuối".',
  import: {
    title: 'Nhập công đoạn từ file Excel quy trình công nghệ',
    hint: 'Cột: STT, BƯỚC CÔNG VIỆC, BẬC, TGCT. Mã công đoạn sinh từ STT (7 thành OP07); nhập lại file thì cập nhật, không tạo trùng. Nhập giá tổng của toàn bộ công đoạn: TGQĐ = TGCT × hệ số bậc, đơn giá = giá tổng / tổng TGQĐ × TGQĐ.',
    chooseFile: 'Chọn file Excel (.xlsx)',
    chooseFileHint:
      'Cột STT, BƯỚC CÔNG VIỆC, BẬC, TGCT; tùy chọn NHÓM CÔNG ĐOẠN, CHI TIẾT (cách nhau dấu ;), CUỐI (đánh x).',
    checking: 'Đang kiểm tra...',
    resetEdits: 'Bỏ các chỗ đã sửa',
    addRow: 'Thêm dòng',
    productInFile: 'Mã hàng ghi trong file',
    componentWarning:
      '{0} dòng có chi tiết không gắn được vào công đoạn (chưa có ở mã hàng hoặc là phụ liệu): các chi tiết đó bị bỏ qua, vẫn nhập các phần còn lại. Chi tiết từng dòng ở cột Kết quả.',
    sheet: 'Sheet',
    finalStep: 'Công đoạn cuối',
    finalStepPlaceholder: 'Chọn công đoạn cuối',
    finalStepRequired: 'Bắt buộc chọn công đoạn cuối.',
    finalNotInFile: 'File không đánh dấu công đoạn cuối (cột CUỐI).',
    finalKeptTemplate: 'File không đánh dấu công đoạn cuối (cột CUỐI): đang giữ {0}.',
    finalDiffersTemplate:
      'File đánh dấu STT {0} là công đoạn cuối, đang giữ {1}. Muốn đổi thì chọn lại ở ô "Công đoạn cuối".',
    finalKeepTemplate: 'Giữ {0}',
    finalMovedTemplate: 'Công đoạn cuối sẽ đổi từ {0} sang STT {1}.',
    confirm: 'Nhập công đoạn',
    confirmTitle: 'Nhập công đoạn vào mã hàng?',
    confirmContent:
      'Công đoạn mới được thêm, công đoạn trùng mã được cập nhật. Không công đoạn nào bị xóa.',
    resultTemplate: 'Đã nhập công đoạn: thêm {0}, cập nhật {1}, không đổi {2}.',
    rateResultTemplate: ' Đơn giá: thêm {0}, cập nhật {1}, không đổi {2}, bỏ qua {3}.',
    removedResultTemplate: 'Đã ngừng dùng {0} công đoạn không có trong file.',
    pickComponents: 'Chọn chi tiết của mã hàng',
    noComponentOptions: 'Mã hàng chưa có chi tiết vải (PANEL). Khai ở màn Mã hàng trước.',
    totalPrice: 'Giá tổng của toàn bộ công đoạn (đ)',
    totalPricePlaceholder: 'Vd 32727',
    totalPriceRequired: 'Bắt buộc nhập giá tổng lớn hơn 0.',
    outsideFile:
      '{0} công đoạn đang dùng không có trong file cũng được chia giá tổng: {1}. Muốn chỉ chia cho công đoạn trong file thì chọn thay thế dữ liệu cũ.',
    hasErrors: '{0} dòng lỗi: sửa hoặc xóa hết thì mới tính đơn giá và nhập được.',
    errorLine: 'STT {0}: {1}',
    skillFactors: 'TGQĐ = TGCT × hệ số bậc (Admin cấu hình): {0}',
    skillFactorItem: 'bậc {0} × {1}',
    totalConvertedTime: 'Tổng TGQĐ: {0}',
    rateSum: 'Tổng đơn giá sau làm tròn: {0}',
    effectiveDate: 'Đơn giá hiệu lực từ',
    submitRates: 'Gửi Admin duyệt luôn (bỏ chọn thì lưu Nháp)',
    rateUnchanged: 'Giá không đổi so với giá đang có.',
    priceChangeWarning:
      'Có công đoạn thêm mới hoặc đổi bậc / thời gian chuẩn nên đơn giá được chia lại: nhập giá tổng và tick gửi Admin duyệt để bảng giá mới được duyệt, nếu không giá chỉ lưu Nháp.',
    columns: {
      stt: 'STT',
      name: 'Bước công việc',
      skill: 'Bậc',
      time: 'TG chuẩn (giây)',
      group: 'Nhóm công đoạn',
      components: 'Chi tiết',
      convertedTime: 'TGQĐ',
      rate: 'Đơn giá (đ)',
      action: 'Kết quả',
    },
    action: {
      New: { text: 'Thêm mới', color: 'green' },
      Update: { text: 'Cập nhật', color: 'blue' },
      Unchanged: { text: 'Không đổi', color: 'default' },
      Error: { text: 'Lỗi', color: 'red' },
    } as Record<string, StatusLabel>,
  },
  discontinue: 'Ngừng dùng',
  reactivate: 'Dùng lại',
  discontinueConfirm: 'Ngừng dùng công đoạn này? Sản lượng cũ vẫn giữ nguyên.',
  columns: {
    code: 'Mã',
    name: 'Tên công đoạn',
    sequence: 'Thứ tự',
    skill: 'Bậc',
    standardTime: 'TG chuẩn (s)',
    teamType: 'Loại tổ',
    operation: 'Công đoạn',
    isFinal: 'Cuối',
    group: 'Nhóm công đoạn',
    rate: 'Đơn giá',
    status: 'Trạng thái',
  },
  /** Dòng đơn giá mới dưới đơn giá đang áp dụng: "→ 1.700 ₫ từ 22/11/2026". */
  nextRateLine: '→ {0} từ {1}',
  form: {
    code: 'Mã công đoạn',
    name: 'Tên công đoạn',
    sequence: 'Thứ tự',
    skill: 'Bậc (1-9)',
    standardTime: 'TG chuẩn (giây)',
    lockedHint:
      'Mã, thứ tự, bậc và thời gian chuẩn chỉ đổi được bằng nhập Excel. Đổi bậc hoặc thời gian chuẩn làm đổi đơn giá: phải nhập lại giá tổng và gửi Admin duyệt.',
    newPriceWarning:
      'Công đoạn mới làm đổi cách chia giá của mã hàng. Sau khi lưu, hệ thống mở ô nhập giá tổng để bạn nhập giá và gửi Admin duyệt lại.',
    isFinal: 'Là công đoạn cuối (tính hàng hoàn thiện)',
    isFinalMoves: 'Công đoạn cuối hiện tại sẽ chuyển sang công đoạn này.',
    codeFormat: 'Mã chỉ gồm chữ không dấu, số và các ký tự . _ -',
    group: 'Nhóm công đoạn',
    groupHint: 'Chọn hoặc gõ tên mới (vd May tay) để nhóm công đoạn; tìm theo tên ở màn Giao việc.',
    components: 'Chi tiết vải công đoạn làm trên',
    componentsHint:
      'Chỉ chi tiết cắt (Panel), vải lấy theo định mức mã hàng. Một công đoạn làm được trên nhiều chi tiết (vd Tra tay: Tay áo, Thân trước). Bỏ trống nếu không gắn chi tiết.',
  },
  filterGroup: 'Nhóm',
  searchOperation: 'Tìm mã, tên',
  teamType: { Sewing: 'Tổ may', Cutting: 'Tổ cắt' } as Record<string, string>,
  status: {
    Active: { text: 'Đang dùng', color: 'green' },
    Discontinued: { text: 'Đã ngừng', color: 'default' },
  } as Record<string, StatusLabel>,
} as const;

export const PIECE_RATES_TEXT = {
  history: 'Lịch sử đơn giá',
  noHistory: 'Công đoạn này chưa có đơn giá nào.',
  submit: 'Gửi duyệt',
  approve: 'Duyệt',
  reject: 'Từ chối',
  note: 'Ghi chú (không bắt buộc)',
  columns: {
    effectiveDate: 'Hiệu lực từ',
    rate: 'Đơn giá',
    status: 'Trạng thái',
    note: 'Ghi chú / lý do từ chối',
  },
  status: {
    Draft: { text: 'Nháp', color: 'default' },
    PendingApproval: { text: 'Chờ duyệt', color: 'orange' },
    Approved: { text: 'Đã duyệt', color: 'green' },
    Rejected: { text: 'Bị từ chối', color: 'red' },
  } as Record<PieceRateStatus, StatusLabel>,
} as const;

/** DEV-ALL-215: đơn giá đặt và duyệt theo cả mã hàng. */
export const PRODUCT_RATES_TEXT = {
  panelTitle: 'Đơn giá mã hàng',
  set: 'Đặt giá mã hàng',
  setTitle: 'Đặt giá mã hàng {0}',
  setHint:
    'Giá tổng được chia cho mọi công đoạn đang dùng của mã hàng theo TGQĐ (TGCT × hệ số bậc). Admin duyệt cả bảng giá.',
  totalPrice: 'Giá tổng của toàn bộ công đoạn (đ)',
  totalPriceRequired: 'Nhập giá tổng lớn hơn 0.',
  totalPriceMax: 'Giá tổng không được vượt quá 100.000.000 đồng.',
  overBudgetTitle: 'Cảnh báo giá: vượt mức trả công của mã hàng',
  aboveValue: 'Tổng tiền trả công phải nhỏ hơn giá trị thực tế của mã hàng.',
  effectiveDate: 'Đơn giá hiệu lực từ',
  submitNow: 'Gửi Admin duyệt luôn (bỏ chọn thì lưu Nháp)',
  empty: 'Mã hàng chưa có bảng giá nào.',
  view: 'Xem đơn giá từng công đoạn',
  detailTitle: 'Bảng giá {0} hiệu lực {1}',
  submitConfirm: 'Gửi bảng giá này cho Admin duyệt?',
  approveTitle: 'Duyệt giá cả mã hàng',
  rejectTitle: 'Từ chối giá cả mã hàng',
  columns: {
    product: 'Mã hàng',
    effectiveDate: 'Hiệu lực từ',
    operationCount: 'Số công đoạn',
    totalRate: 'Tổng đơn giá',
    status: 'Trạng thái',
    note: 'Ghi chú / lý do từ chối',
    operation: 'Công đoạn',
    rate: 'Đơn giá',
  },
  done: {
    submitted: 'Đã gửi duyệt bảng giá.',
    approved: 'Đã duyệt giá mã hàng.',
    rejected: 'Đã từ chối giá mã hàng.',
  },
} as const;
