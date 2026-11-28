import type { StatusLabel } from '@/components/common/StatusTag';

export const STOCKTAKE_STATUS = {
  PENDING_APPROVAL: 'PENDING_APPROVAL',
  APPROVED: 'APPROVED',
  RETURNED: 'RETURNED',
} as const;

export const STOCKTAKE_STATUS_LABEL: Record<string, StatusLabel> = {
  PENDING_APPROVAL: { text: 'Chờ duyệt', color: 'gold' },
  APPROVED: { text: 'Đã duyệt', color: 'green' },
  RETURNED: { text: 'Bị trả lại', color: 'red' },
};

export const ST_LABELS = {
  title: 'Kiểm kê kho',
  create: 'Lập phiếu kiểm kê',
  edit: 'Sửa và gửi lại',
  editPending: 'Sửa phiếu',
  code: 'Mã phiếu',
  warehouse: 'Kho',
  date: 'Ngày kiểm kê',
  status: 'Trạng thái',
  createdAt: 'Ngày lập',
  lines: 'Số dòng',
  diffLines: 'Dòng lệch',
  item: 'Hàng hóa',
  unit: 'ĐVT',
  bookQty: 'Số sổ',
  countedQty: 'Số đếm',
  differenceQty: 'Chênh lệch',
  currentQty: 'Tồn hiện tại',
  stockChanged:
    'Tồn kho đã thay đổi so với số sổ lúc lập phiếu ở {0} dòng (cột Tồn hiện tại). Duyệt vẫn điều chỉnh theo chênh lệch số đếm − số sổ; nếu tồn không đủ để trừ thì hệ thống báo lỗi và phiếu giữ nguyên.',
  note: 'Ghi chú',
  approve: 'Duyệt và điều chỉnh kho',
  return: 'Trả lại',
  returnTitle: 'Trả lại phiếu kiểm kê',
  returnReason: 'Lý do trả lại',
  orderFilter: 'Lọc theo đơn hàng',
  blankHint: 'Để trống số đếm nếu khớp sổ. Dòng đếm lệch số sổ bắt buộc ghi lý do lệch.',
  diffReason: 'Lý do lệch',
  diffReasonRequired: 'Đếm lệch số sổ, vui lòng ghi lý do.',
  noRows: 'Kho này chưa có hàng để kiểm kê.',
} as const;

export const ST_MESSAGES = {
  saved: 'Đã gửi phiếu kiểm kê cho Quản đốc / Admin duyệt.',
  confirmApprove: 'Duyệt phiếu? Tồn kho sẽ được điều chỉnh theo số đếm ở các dòng lệch.',
  approved: 'Đã duyệt phiếu kiểm kê.',
  noLines: 'Nhập số đếm hoặc ghi chú cho ít nhất một dòng trước khi gửi.',
  tooManyLines: 'Một phiếu kiểm kê tối đa 1.000 dòng, hãy tách thành nhiều phiếu.',
  returned: 'Đã trả phiếu kiểm kê cho Thủ kho.',
} as const;
