import type { CSSProperties } from 'react';
import { Typography } from 'antd';
import { LABELS } from '../constants';
import { purchaseLineGridStyle, RIGHT } from '../utils/purchaseLineGridStyle';

/** Hàng tiêu đề của bảng NVL: nhãn cột nằm một lần ở đây thay vì lặp ở mỗi dòng. */
export function PurchaseLineHeader({ linked }: { linked: boolean }) {
  const head = (text: string, style?: CSSProperties) => (
    <Typography.Text type="secondary" style={{ fontSize: 12, ...style }}>
      {text}
    </Typography.Text>
  );
  return (
    <div
      style={{
        ...purchaseLineGridStyle(linked),
        paddingBottom: 6,
        marginBottom: 8,
        borderBottom: '1px solid rgba(5, 5, 5, 0.1)',
      }}
    >
      {head(LABELS.material)}
      {linked && (
        <>
          {head(LABELS.unit)}
          {head(LABELS.orderRequiredQty, RIGHT)}
          {head(LABELS.toBuyQty, RIGHT)}
        </>
      )}
      {head(LABELS.orderedQty, RIGHT)}
      {head(LABELS.unitPrice, RIGHT)}
      {head(LABELS.amount, RIGHT)}
      <span />
    </div>
  );
}
