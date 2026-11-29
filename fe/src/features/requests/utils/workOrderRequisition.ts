import type { WorkOrderMaterialAllowance } from '@/types/workOrder';
import { FABRIC_QTY_DECIMALS } from '../constants';

const SCALE = 10 ** FABRIC_QTY_DECIMALS;
const roundDown = (value: number) => Math.floor(value * SCALE + 1e-9) / SCALE;

/**
 * Dòng gợi ý khi chọn lệnh cắt: mỗi vải còn xin được đều có một dòng. Vải đã tính số cần thì xin phần còn thiếu
 * (cần − đã xin, không quá số còn xin được); chưa tính số cần hoặc đã đủ theo số cần thì xin hết số còn xin được.
 * Vải hết số còn xin được hoặc không xin theo lệnh được thì bỏ.
 */
export const suggestLines = (allowance: readonly WorkOrderMaterialAllowance[]) =>
  allowance
    .filter((a) => a.remainingQty !== null && a.remainingQty > 0)
    .map((a) => {
      const remaining = a.remainingQty ?? 0;
      const missing = a.needQty === null ? 0 : a.needQty - a.requestedQty;
      return {
        materialId: a.materialId,
        quantity: roundDown(missing > 0 ? Math.min(remaining, missing) : remaining),
      };
    })
    .filter((l) => l.quantity > 0);

/** Số còn xin được của một vải theo lệnh; undefined = vải không xin theo lệnh được. */
export const remainingOf = (
  allowance: readonly WorkOrderMaterialAllowance[] | undefined,
  materialId: number | undefined,
) => allowance?.find((a) => a.materialId === materialId)?.remainingQty ?? undefined;
