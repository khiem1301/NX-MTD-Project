import { confirmDialog } from '@/utils/confirmDialog';
import { formatCurrency } from '@/utils/format';
import { LABELS } from '../constants';
import type { PurchaseOrderFormValues } from '../utils/purchaseOrderForm';
import { purchaseOrderTotal } from '../utils/purchaseOrderTotal';

/** Hộp xác nhận trước khi tạo đơn mua. Cảnh báo vượt mức chi NVL đã hiện ngay trong form lúc nhập (DEV-ALL-224). */
export const useConfirmPurchaseOrder =
  (onConfirm: (values: PurchaseOrderFormValues) => void) => (values: PurchaseOrderFormValues) => {
    confirmDialog({
      title: LABELS.confirmCreateTitle,
      content: `${LABELS.purchaseOrderTotal}: ${formatCurrency(purchaseOrderTotal(values.lines))}. ${LABELS.confirmCreateContent}`,
      onOk: () => onConfirm(values),
    });
  };
