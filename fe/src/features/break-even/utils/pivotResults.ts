import type { BreakEvenResultItem, BreakEvenRow } from '../types';

/**
 * Mỗi dòng kết quả là một mã hàng của một lần tính (định phí chia theo sản lượng). Lần tính mới nhất đứng trước; trong một lần
 * tính giữ thứ tự mã hàng như BE trả. Dòng của cách chia đã bỏ (giờ công) trong dữ liệu cũ bị bỏ qua.
 */
export const pivotResults = (items: BreakEvenResultItem[]): BreakEvenRow[] =>
  items
    .filter((item) => item.allocationBasis === 'Output')
    .map((item) => ({
      key: `${item.calculatedAt}|${item.productId}`,
      calculatedAt: item.calculatedAt,
      productId: item.productId,
      productCode: item.productCode,
      finishedQty: item.finishedQty,
      cmtUnitPrice: item.cmtUnitPrice,
      revenue: item.revenue,
      variableCost: item.variableCost,
      result: item,
    }))
    .sort((a, b) => b.calculatedAt.localeCompare(a.calculatedAt));

export type BreakEvenSummary = {
  calculatedAt: string;
  revenue: number;
  variableCost: number;
  fixedCost: number;
  surplus: number;
  riskCount: number;
};

/** Tổng quan lần tính mới nhất; null khi chưa có dòng nào. */
export const summarize = (rows: BreakEvenRow[]): BreakEvenSummary | null => {
  if (rows.length === 0) return null;
  const latest = rows[0]!.calculatedAt;
  const run = rows.filter((r) => r.calculatedAt === latest);
  const sum = (pick: (r: BreakEvenRow) => number) => run.reduce((s, r) => s + pick(r), 0);
  return {
    calculatedAt: latest,
    revenue: sum((r) => r.revenue),
    variableCost: sum((r) => r.variableCost),
    fixedCost: sum((r) => r.result.allocatedFixedCost),
    surplus: sum((r) => r.result.surplusValue),
    riskCount: run.filter((r) => r.result.isAtRisk).length,
  };
};
