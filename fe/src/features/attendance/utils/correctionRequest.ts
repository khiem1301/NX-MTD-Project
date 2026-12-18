import { fill } from '@/utils/format';
import { ATTENDANCE_TEXT } from '../constants';
import type { CorrectionRequest } from '../types';

type PickedEmployee = { employeeId: number; label: string };

const text = ATTENDANCE_TEXT.adjust;

/**
 * DEV-ALL-249 — tách nhân viên trong đơn Chấm công bù thành: người chấm được ngay (còn làm việc, chưa có chấm bù ngày đó) và lý do
 * những người chưa đưa vào danh sách, để Kế toán biết vì sao thiếu thay vì thấy BE từ chối cả lô.
 */
export const summarizeCorrectionRequest = (
  request: CorrectionRequest,
): { usable: PickedEmployee[]; skipped: string[] } => {
  const usable: PickedEmployee[] = [];
  const skipped: string[] = [];
  for (const e of request.employees) {
    const label = `${e.employeeCode} - ${e.fullName}`;
    if (!e.isActive) skipped.push(fill(text.skippedInactive, label));
    else if (e.alreadyAdjusted) skipped.push(fill(text.skippedAdjusted, label));
    else usable.push({ employeeId: e.employeeId, label });
  }
  for (const code of request.unknownCodes) skipped.push(fill(text.skippedUnknown, code));
  return { usable, skipped };
};
