import { Typography } from 'antd';
import type { OrderMaterial } from '../types';
import { formatQty } from '@/utils/format';
import { RIGHT } from '../utils/purchaseLineGridStyle';

/** DEV-ALL-232: đơn vị, số đơn cần và số còn cần mua của NVL trên dòng đơn mua (ba ô trong lưới của dòng; nhãn cột ở hàng tiêu đề). */
export function PurchaseLineInfo({ info }: { info?: OrderMaterial }) {
  const cell = (value: string | undefined, right = false) => (
    <Typography.Text style={{ lineHeight: '32px', ...(right ? RIGHT : {}) }}>
      {value ?? '—'}
    </Typography.Text>
  );
  return (
    <>
      {cell(info?.unit)}
      {cell(info && formatQty(info.requiredQty), true)}
      {cell(info && formatQty(info.toBuyQty), true)}
    </>
  );
}
