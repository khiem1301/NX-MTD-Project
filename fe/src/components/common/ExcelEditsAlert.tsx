import { Alert } from 'antd';
import { MESSAGES } from '@/constants/messages';
import { fill } from '@/utils/format';
import { describeExcelEdits, hasExcelEdits, type ExcelEditSummary } from './excelEdits';

const text = MESSAGES.common.excelEdits;

/** Khung cảnh báo đặt trong hộp xác nhận khi lưu; không có thay đổi thì không hiện gì. */
export function ExcelEditsAlert({ summary }: { summary: ExcelEditSummary }) {
  if (!hasExcelEdits(summary)) return null;
  return (
    <Alert
      type="warning"
      showIcon
      message={fill(text.warning, describeExcelEdits(summary))}
      style={{ marginBottom: 8 }}
    />
  );
}
