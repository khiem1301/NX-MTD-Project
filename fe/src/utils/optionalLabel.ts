import { MESSAGES } from '@/constants/messages';
import { fill } from '@/utils/format';

const OPTIONAL_SUFFIX = fill(MESSAGES.common.optionalLabel, '').trim();

/**
 * Nhãn của ô ghi chú / lý do không bắt buộc; ô bắt buộc đã có dấu * của antd.
 * Nhãn đã ghi sẵn "(không bắt buộc)" thì giữ nguyên, không ghi lặp.
 */
export const optionalLabel = (label: string) =>
  label.includes(OPTIONAL_SUFFIX) ? label : fill(MESSAGES.common.optionalLabel, label);
