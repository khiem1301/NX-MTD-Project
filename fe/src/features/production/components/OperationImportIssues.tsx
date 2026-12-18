import { Alert, Flex } from 'antd';
import { fill } from '@/utils/format';
import { PRODUCTION_TEXT } from '../constants';
import type { OperationImportPreview } from '../types';
import { groupImportErrors } from '../utils/operationImportErrors';

const text = PRODUCTION_TEXT.operations.import;

/** Bề rộng tối thiểu của một cảnh báo: đủ chỗ thì nằm cạnh nhau, hẹp thì xuống dòng. */
const WARNING_STYLE = { flex: '1 1 360px' };

type OperationImportIssuesProps = {
  data: OperationImportPreview;
  checkError?: string;
  finalNotice: string | null;
};

/** Những điều cần xử lý trước khi nhập: dòng lỗi (kèm lý do), vướng bảng giá, và cảnh báo không chặn. Không có thì ẩn hẳn. */
export function OperationImportIssues({
  data,
  checkError,
  finalNotice,
}: OperationImportIssuesProps) {
  const errors = groupImportErrors(data.rows);
  const outside = data.outsideFile ?? [];
  const warnings = [
    finalNotice,
    data.newCount + data.updateCount > 0 ? text.priceChangeWarning : null,
    outside.length > 0 ? fill(text.outsideFile, outside.length, outside.join(', ')) : null,
    data.warningCount > 0 ? fill(text.componentWarning, data.warningCount) : null,
  ].filter((warning) => warning !== null);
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
      {warnings.length > 0 && (
        <Flex gap={8} wrap>
          {warnings.map((warning) => (
            <Alert key={warning} type="warning" showIcon style={WARNING_STYLE} message={warning} />
          ))}
        </Flex>
      )}
    </>
  );
}
