import type { ReactNode } from 'react';
import { ExcelEditsAlert } from '@/components/common/ExcelEditsAlert';
import { hasExcelEdits, type ExcelEditSummary } from '@/components/common/excelEdits';
import { MESSAGES } from '@/constants/messages';
import { confirmDialog } from './confirmDialog';

const text = MESSAGES.common.excelEdits;

/**
 * DEV-ALL-251 — chặn bước Lưu của luồng nhập Excel khi dữ liệu đã sửa khác file: hiện cảnh báo nêu số ô / dòng khác và chỉ lưu khi
 * người dùng xác nhận. Không có gì khác file thì chạy `onOk` luôn (luồng đã có hộp xác nhận riêng dùng `withExcelEdits` thay vì hàm này).
 */
export const confirmIfExcelEdited = (summary: ExcelEditSummary, onOk: () => void | Promise<unknown>) => {
  if (!hasExcelEdits(summary)) {
    void onOk();
    return;
  }
  confirmDialog({
    title: text.title,
    content: (
      <>
        <ExcelEditsAlert summary={summary} />
        {text.question}
      </>
    ),
    okText: text.okText,
    cancelText: text.cancelText,
    onOk,
  });
};

/** Nội dung hộp xác nhận có sẵn của luồng nhập, thêm khung cảnh báo khi có chỗ khác file Excel. */
export const withExcelEdits = (summary: ExcelEditSummary, content: ReactNode): ReactNode =>
  hasExcelEdits(summary) ? (
    <>
      <ExcelEditsAlert summary={summary} />
      {content}
    </>
  ) : (
    content
  );
