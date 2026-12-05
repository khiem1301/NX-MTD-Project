import { Alert } from 'antd';
import { fill } from '@/utils/format';
import { PRODUCTION_TEXT } from '../constants';
import type { OperationImportPreview } from '../types';
import { groupImportErrors } from '../utils/operationImportErrors';

const text = PRODUCTION_TEXT.operations.import;

type OperationImportIssuesProps = { data: OperationImportPreview; checkError?: string };

/** Những điều cần xử lý trước khi nhập: dòng lỗi (kèm lý do), vướng bảng giá, và cảnh báo không chặn. Không có thì ẩn hẳn. */
export function OperationImportIssues({ data, checkError }: OperationImportIssuesProps) {
  const errors = groupImportErrors(data.rows);
  const outside = data.outsideFile ?? [];
  return (
    <>
      {/* Lỗi giá công đã báo ngay dưới ô giá tổng. */}
      {checkError && checkError !== PRODUCTION_TEXT.productRates.aboveValue && (
        <Alert type="error" showIcon message={checkError} />
      )}
      {data.errorCount > 0 && (
        <Alert
          type="error"
          showIcon
          message={fill(text.hasErrors, data.errorCount)}
          description={
            <ul style={{ margin: 0, paddingInlineStart: 18 }}>
              {errors.map((e) => (
                <li key={e.reason}>{fill(text.errorLine, e.stts.join(', '), e.reason)}</li>
              ))}
            </ul>
          }
        />
      )}
      {data.rateProblem && <Alert type="error" showIcon message={data.rateProblem} />}
      {outside.length > 0 && (
        <Alert
          type="warning"
          showIcon
          message={fill(text.outsideFile, outside.length, outside.join(', '))}
        />
      )}
      {data.warningCount > 0 && (
        <Alert type="warning" showIcon message={fill(text.componentWarning, data.warningCount)} />
      )}
    </>
  );
}
