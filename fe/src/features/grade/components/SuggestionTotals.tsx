import { Typography } from 'antd';
import { fill } from '@/utils/format';
import { AI_LABELS } from '../constants';

type SuggestionTotalsProps = { total: number; changed: number; missing: number };

/** Dòng tổng ở đầu bảng gợi ý (tính trên cả bản gợi ý, không theo bộ lọc). */
export function SuggestionTotals({ total, changed, missing }: SuggestionTotalsProps) {
  return (
    <Typography.Paragraph strong style={{ margin: '8px 0' }}>
      {fill(AI_LABELS.totals, total, changed, total - changed)}
      {missing > 0 && fill(AI_LABELS.totalsMissing, missing)}
    </Typography.Paragraph>
  );
}
