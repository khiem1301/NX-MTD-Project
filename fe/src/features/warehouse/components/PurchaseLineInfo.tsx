import { Space, Typography } from 'antd';
import type { OrderMaterial } from '../types';
import { formatQty } from '@/utils/format';
import { LABELS } from '../constants';

/** DEV-ALL-232: đơn vị, số đơn cần và số còn cần mua của NVL trên dòng đơn mua. */
export function PurchaseLineInfo({ info }: { info?: OrderMaterial }) {
  const columns = [
    { label: LABELS.unit, value: info?.unit, width: 70 },
    { label: LABELS.orderRequiredQty, value: info && formatQty(info.requiredQty), width: 100 },
    { label: LABELS.toBuyQty, value: info && formatQty(info.toBuyQty), width: 100 },
  ];
  return (
    <Space align="start">
      {columns.map((c) => (
        <div key={c.label} style={{ width: c.width, marginTop: -4, lineHeight: 1.3 }}>
          <Typography.Text type="secondary" style={{ display: 'block', fontSize: 12 }}>
            {c.label}
          </Typography.Text>
          <Typography.Text>{c.value ?? '—'}</Typography.Text>
        </div>
      ))}
    </Space>
  );
}
