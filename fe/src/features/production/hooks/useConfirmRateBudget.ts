import { confirmDialog } from '@/utils/confirmDialog';
import { productionApi } from '../api/productionApi';
import { PRODUCTION_TEXT } from '../constants';

const text = PRODUCTION_TEXT.productRates;

/**
 * DEV-ALL-224: giá tổng vượt mức trả công của mã hàng thì hỏi lại trước khi lưu, vẫn cho lưu. Không vượt hoặc không kiểm được
 * thì lưu luôn.
 */
export const useConfirmRateBudget =
  () => async (productId: number, totalPrice: number, onConfirm: () => void) => {
    const isOverBudget = await productionApi
      .checkProductRateBudget(productId, totalPrice)
      .then((r) => r.isOverBudget)
      .catch(() => false);
    if (!isOverBudget) return onConfirm();
    confirmDialog({
      title: text.overBudgetTitle,
      content: text.overBudgetContent,
      onOk: onConfirm,
    });
  };
