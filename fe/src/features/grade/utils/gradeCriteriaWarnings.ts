import { MESSAGES } from '@/constants/messages';
import { fill } from '@/utils/format';
import type { GradeCriterion } from '../api/gradeCriteriaApi';

const text = MESSAGES.gradeCriteria.warnings;

export type PercentField =
  | 'minEfficiencyPercent'
  | 'maxDefectRatePercent'
  | 'maxAbsenceRatePercent';

/** Khoảng thường gặp; ngoài khoảng này nhiều khả năng nhập nhầm. */
const USUAL: Record<PercentField, { min: number; max: number }> = {
  minEfficiencyPercent: { min: 30, max: 150 },
  maxDefectRatePercent: { min: 0, max: 20 },
  maxAbsenceRatePercent: { min: 0, max: 40 },
};

/**
 * DEV-ALL-229: cảnh báo (không chặn lưu) cho một ô mốc %. `items` xếp từ bậc cao đến bậc thấp; bậc thấp mà khắt khe hơn bậc
 * cao gần nhất có đặt mốc thì báo.
 */
export function gradeCriterionWarning(
  items: readonly GradeCriterion[],
  index: number,
  field: PercentField,
): string | null {
  const value = items[index]?.[field];
  if (value === null || value === undefined) return null;
  if (value > USUAL[field].max) return fill(text.tooHigh, USUAL[field].max);
  if (value < USUAL[field].min) return fill(text.tooLow, USUAL[field].min);
  const higher = items
    .slice(0, index)
    .reverse()
    .find((c) => c[field] !== null);
  const limit = higher?.[field];
  if (!higher || limit === null || limit === undefined) return null;
  // Hiệu suất là mức tối thiểu, hai cột kia là mức tối đa nên chiều khắt khe ngược nhau.
  const isStricter = field === 'minEfficiencyPercent' ? value > limit : value < limit;
  return isStricter ? fill(text.stricter, higher.gradeCode) : null;
}
