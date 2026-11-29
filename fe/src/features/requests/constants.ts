import type { StatusLabel } from '@/components/common/StatusTag';
import {
  REQUEST_STATUS_LABEL,
  type RequestStatus,
  type RequestType,
} from '@/constants/requestTypes';
import type { AuditEntry } from '@/types/attachment';
import type { TeamType } from '@/types/auth';

const STATUS_COLOR: Record<RequestStatus, string> = {
  PendingApproval: 'gold',
  PendingProcessing: 'blue',
  Approved: 'cyan',
  Rejected: 'red',
  Completed: 'green',
  Cancelled: 'default',
  NotCompleted: 'volcano',
};

export const REQUEST_STATUS_TAG: Record<string, StatusLabel> = Object.fromEntries(
  (Object.keys(REQUEST_STATUS_LABEL) as RequestStatus[]).map((s) => [
    s,
    { text: REQUEST_STATUS_LABEL[s], color: STATUS_COLOR[s] },
  ]),
);

/** Loại đơn dùng form chung của trang này (Cơ điện + đơn Xin NVL / Xin BTP của tổ). Loại khác: luồng sở hữu làm form riêng. */
export const GENERIC_FORM_TYPES: readonly RequestType[] = [
  'SpareParts',
  'NewMachine',
  'MachineSupplies',
  'MaterialRequisition',
  'SemiFinishedRequisition',
  'DefectiveMaterial',
  'Other',
  'MachineRepair',
];

/** Loại đơn có bước duyệt, khớp NeedsApproval của RequestTypePolicies ở BE. */
export const APPROVAL_TYPES: readonly RequestType[] = [
  'SpareParts',
  'NewMachine',
  'MachineSupplies',
  'MaterialRequisition',
  'SemiFinishedRequisition',
  'AttendanceCorrection',
  'MaterialSupplement',
  'DefectiveMaterial',
  'ReplacementCutting',
  'Other',
];

/** Đơn Khác và đơn Sửa máy chỉ có nội dung, không có dòng chi tiết. */
export const NO_LINE_TYPES: readonly RequestType[] = ['Other', 'MachineRepair'];

/** Tab trạng thái đang chờ, hiện kèm số đơn. */
export const WAITING_STATUSES: readonly RequestStatus[] = [
  'PendingApproval',
  'PendingProcessing',
  'Approved',
];

/** Tổ cắt xin NVL được theo lệnh cắt của tổ (DEV-ALL-92). */
export const CUTTING_TEAM_TYPE: TeamType = 'Cutting';

/** Tổ may xin NVL / BTP phải chọn đơn hàng, chỉ xin hàng của đơn (DEV-ALL-110). */
export const SEWING_TEAM_TYPE: TeamType = 'Sewing';

/** Lệnh cắt gắn được vào đơn xin NVL: đang mở / đang cắt / đã hoàn thành, trừ lệnh hủy (khớp kiểm ở BE, DEV-ALL-92). */
export const CUTTABLE_WORK_ORDER_STATUSES: readonly string[] = ['OPEN', 'CUTTING', 'COMPLETED'];

/** Trạng thái còn mở: ngày cần đã qua thì báo quá hạn. */
export const OPEN_STATUSES: readonly RequestStatus[] = WAITING_STATUSES;

/** Dùng khi chưa có chi tiết đơn nào để đọc `maxPhotos` (SystemSetting REQUEST_MAX_PHOTOS). BE vẫn chặn. */
export const DEFAULT_MAX_PHOTOS = 5;

/** D18: sửa / hủy = UPDATE, duyệt = APPROVE, từ chối = REJECT, hoàn thành = CONFIRM. */
export const AUDIT_ACTION_LABEL: Partial<Record<AuditEntry['action'], string>> = {
  UPDATE: 'Cập nhật',
  APPROVE: 'Duyệt',
  REJECT: 'Từ chối',
  CONFIRM: 'Hoàn thành',
};

/** Giới hạn dòng đơn xin, khớp RequisitionLimits và RequestLineInputValidator ở BE (DEV-ALL-77). */
export const REQUEST_LINE_LIMITS = {
  maxLines: 50,
  /** NVL, linh kiện: tối đa 3 số lẻ. */
  maxMaterialQty: 9_999_999,
  /** Cơ điện xin linh kiện, vật tư máy: số nguyên, tối đa 9.999 (khớp MachineRequestLimits ở BE). */
  maxPartsQty: 9_999,
  /** Cơ điện xin máy mới: số nguyên, tối đa 99. */
  maxMachineQty: 99,
  /** BTP đếm theo bộ (số nguyên). */
  maxPieceQty: 1_000_000,
} as const;

/** Vải được nhập số lẻ tối đa 2 chữ số; NVL khác vải chỉ nhập số nguyên (khớp RequisitionLimits.FabricDecimals ở BE). */
export const FABRIC_MATERIAL_TYPE = 'FABRIC';
export const FABRIC_QTY_DECIMALS = 2;
