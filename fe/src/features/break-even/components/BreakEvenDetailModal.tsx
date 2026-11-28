import { Descriptions, Modal, Progress, Typography } from 'antd';
import { MODAL_WIDTH } from '@/components/common/modalSize';
import { fill, formatCurrency, formatDateTime, formatMonth, formatQty } from '@/utils/format';
import { BREAK_EVEN_TEXT } from '../constants';
import type { BreakEvenResultItem, BreakEvenRow } from '../types';

const T = BREAK_EVEN_TEXT.detail;
const PERCENT_CAP = 100;

/** UC11 / SRS 6.2 — chi tiết hòa vốn một mã hàng: số chung, rồi định phí được chia, hòa vốn và thặng dư kèm công thức. */
export function BreakEvenDetailModal({
  row,
  onClose,
}: {
  row: BreakEvenRow | null;
  onClose: () => void;
}) {
  if (!row) return null;
  const item = row.result;
  const periodMonth = item.periodMonth;
  const perUnit = row.finishedQty > 0 ? row.variableCost / row.finishedQty : 0;
  const breakEven = (i: BreakEvenResultItem) =>
    i.breakEvenQty === null ? (
      <Typography.Text type="danger">{T.noBreakEven}</Typography.Text>
    ) : (
      <>
        <strong>{formatQty(i.breakEvenQty)}</strong>
        <Typography.Text type="secondary" style={{ display: 'block', fontSize: 12 }}>
          {fill(
            T.breakEvenFormula,
            formatCurrency(i.allocatedFixedCost),
            formatCurrency(row.cmtUnitPrice),
            formatCurrency(perUnit),
          )}
        </Typography.Text>
      </>
    );
  const percent = (i: BreakEvenResultItem) =>
    i.percentReached === null ? (
      '—'
    ) : (
      <Progress
        percent={Math.min(PERCENT_CAP, i.percentReached)}
        format={() => `${i.percentReached}%`}
        status={i.percentReached >= PERCENT_CAP ? 'success' : 'exception'}
        size="small"
      />
    );
  const surplus = (i: BreakEvenResultItem) => (
    <Typography.Text strong type={i.surplusValue < 0 ? 'danger' : 'success'}>
      {formatCurrency(i.surplusValue)}
    </Typography.Text>
  );
  return (
    <Modal
      open
      width={MODAL_WIDTH.md}
      title={fill(T.title, row.productCode, formatMonth(periodMonth))}
      footer={null}
      onCancel={onClose}
      destroyOnHidden
    >
      <Typography.Text type="secondary">{formatDateTime(row.calculatedAt)}</Typography.Text>
      <Descriptions bordered size="small" column={1} style={{ margin: '8px 0 16px' }}>
        <Descriptions.Item label={T.revenue}>
          {fill(
            T.revenueFormula,
            formatQty(row.finishedQty),
            formatCurrency(row.cmtUnitPrice),
            formatCurrency(row.revenue),
          )}
          <Typography.Text type="secondary"> ({T.revenueSource})</Typography.Text>
        </Descriptions.Item>
        <Descriptions.Item label={T.variableCost}>
          {fill(T.variableFormula, formatCurrency(row.variableCost), formatCurrency(perUnit))}
          <Typography.Text type="secondary"> ({T.variableSource})</Typography.Text>
        </Descriptions.Item>
      </Descriptions>
      <Descriptions bordered size="small" column={1}>
        <Descriptions.Item label={T.share}>{`${item.sharePct}%`}</Descriptions.Item>
        <Descriptions.Item label={T.allocated}>
          {formatCurrency(item.allocatedFixedCost)}
        </Descriptions.Item>
        <Descriptions.Item label={T.breakEvenQty}>{breakEven(item)}</Descriptions.Item>
        <Descriptions.Item label={T.percent}>{percent(item)}</Descriptions.Item>
        <Descriptions.Item label={`${T.surplus} (${T.surplusFormula})`}>
          {surplus(item)}
        </Descriptions.Item>
      </Descriptions>
    </Modal>
  );
}
