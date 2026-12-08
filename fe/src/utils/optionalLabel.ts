import { MESSAGES } from '@/constants/messages';
import { fill } from '@/utils/format';

/** Nhãn của ô ghi chú / lý do không bắt buộc; ô bắt buộc đã có dấu * của antd. */
export const optionalLabel = (label: string) => fill(MESSAGES.common.optionalLabel, label);
