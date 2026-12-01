import { Flex, Tag, Typography } from 'antd';
import { HintTip } from '@/components/common/HintTip';
import { fill, formatCurrency, formatQty } from '@/utils/format';
import { PRODUCTION_TEXT } from '../constants';
import type { OperationImportPreview } from '../types';

const text = PRODUCTION_TEXT.operations.import;

/** Một dòng tóm tắt: số công đoạn theo kết quả (chỉ hiện mục khác 0), tổng TGQĐ và tổng đơn giá đã chia. */
export function OperationImportSummary({ data }: { data: OperationImportPreview }) {
  const counts = [
    { key: 'New', value: data.newCount },
    { key: 'Update', value: data.updateCount },
    { key: 'Unchanged', value: data.unchangedCount },
    { key: 'Error', value: data.errorCount },
  ].filter((c) => c.value > 0);
  const factors = data.skillFactors
    .map((f) => fill(text.skillFactorItem, f.skillLevel, formatQty(f.factor)))
    .join(', ');
  const isRateUnchanged =
    data.rateUnchangedCount > 0 && data.rateNewCount + data.rateUpdateCount === 0;

  return (
    <Flex wrap gap={8} align="center">
      {counts.map((c) => (
        <Tag key={c.key} color={text.action[c.key]?.color}>
          {`${text.action[c.key]?.text}: ${c.value}`}
        </Tag>
      ))}
      <Typography.Text>
        {fill(text.totalConvertedTime, formatQty(data.totalConvertedTime))}
      </Typography.Text>
      <HintTip text={fill(text.skillFactors, factors)} />
      {data.rateSum !== null && (
        <Typography.Text strong>{fill(text.rateSum, formatCurrency(data.rateSum))}</Typography.Text>
      )}
      {isRateUnchanged && <Typography.Text type="secondary">{text.rateUnchanged}</Typography.Text>}
    </Flex>
  );
}
