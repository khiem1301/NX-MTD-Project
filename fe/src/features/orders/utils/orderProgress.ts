import type { OrderProgress } from '../types';

export type OrderProgressStage = 'cut' | 'sew' | 'qc' | 'ship';

/** Tối đa của chặng chưa đủ toàn bộ: không hiện 100% khi chưa xong hết. */
const MAX_PARTIAL_PERCENT = 99;

/** Tiến độ mua NVL của đơn: số NVL đã mua đủ / số NVL cần mua; null = đơn không có NVL phải mua. */
export const purchaseProgress = (p: OrderProgress) => {
  if (p.purchaseCount <= 0) return null;
  const done = p.purchaseDoneCount >= p.purchaseCount;
  const percent = done ? 100 : Math.min(MAX_PARTIAL_PERCENT, Math.round(p.purchasePct));
  return { done: p.purchaseDoneCount, total: p.purchaseCount, percent };
};

/** Số lượng và % của từng chặng so với số đặt; chặng chưa đủ không làm tròn lên 100%. */
export const orderProgressStages = (p: OrderProgress) => {
  const percent = (qty: number) => {
    if (p.orderedQty <= 0 || qty <= 0) return 0;
    if (qty >= p.orderedQty) return 100;
    return Math.min(MAX_PARTIAL_PERCENT, Math.round((100 * qty) / p.orderedQty));
  };
  const stages: [OrderProgressStage, number][] = [
    ['cut', p.cutQty],
    ['sew', p.issuedToSewingQty],
    ['qc', p.finishedQty],
    ['ship', p.deliveredQty],
  ];
  return stages.map(([stage, qty]) => ({ stage, qty, percent: percent(qty) }));
};
