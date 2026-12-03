import { useManagerRolePath } from '@/hooks/useRolePath';
import { confirmDialog } from '@/utils/confirmDialog';
import { formatCurrency } from '@/utils/format';
import { warehouseApi } from '../api/warehouseApi';
import { LABELS } from '../constants';
import type { PurchaseOrderFormValues } from '../utils/purchaseOrderForm';
import { purchaseOrderTotal } from '../utils/purchaseOrderTotal';

/**
 * Hộp xác nhận trước khi tạo đơn mua. DEV-ALL-224: vượt mức chi NVL của đơn hàng thì tiêu đề cảnh báo, vẫn cho tạo;
 * không kiểm được thì hỏi xác nhận như thường.
 */
export const useConfirmPurchaseOrder = (onConfirm: (values: PurchaseOrderFormValues) => void) => {
  const role = useManagerRolePath();
  const isOverBudget = async (orderId: number | undefined, amount: number) => {
    if (orderId === undefined) return false;
    try {
      return (await warehouseApi.checkPurchaseBudget(role, orderId, amount)).isOverBudget;
    } catch {
      return false;
    }
  };

  return async (values: PurchaseOrderFormValues) => {
    const total = purchaseOrderTotal(values.lines);
    const over = await isOverBudget(values.orderId, total);
    confirmDialog({
      title: over ? LABELS.overBudgetTitle : LABELS.confirmCreateTitle,
      content: `${LABELS.purchaseOrderTotal}: ${formatCurrency(total)}. ${LABELS.confirmCreateContent}`,
      onOk: () => onConfirm(values),
    });
  };
};
