import type { OrderProgress } from '../types';

export type OrderProgressStage = 'cut' | 'sew' | 'qc' | 'ship';

/** Tối đa của chặng chưa đủ toàn bộ: không hiện 100% khi chưa xong hết. */
const MAX_PARTIAL_PERCENT = 99;

/** Tiến độ NVL của đơn: số NVL đã nhập đủ (khách cấp + mua) / số NVL cần; null = đơn chưa khai NVL. */
export const materialProgress = (p: OrderProgress) => {
  if (p.materialCount <= 0) return null;
  const done = p.materialDoneCount >= p.materialCount;
  const percent = done ? 100 : Math.min(MAX_PARTIAL_PERCENT, Math.round(p.materialPct));
  return { done: p.materialDoneCount, total: p.materialCount, percent };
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
