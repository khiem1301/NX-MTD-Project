import { Alert } from 'antd';
import { PRODUCTION_TEXT } from '../constants';
import { useRateBudgetCheck } from '../hooks/useRateBudgetCheck';

const text = PRODUCTION_TEXT.productRates;

type RateBudgetAlertProps = { productId: number; totalPrice: number | null | undefined };

/** Cảnh báo ngay dưới ô giá tổng: đỏ khi không được phép lưu, vàng khi vượt mức trả công. */
export function RateBudgetAlert({ productId, totalPrice }: RateBudgetAlertProps) {
  const check = useRateBudgetCheck(productId, totalPrice);
  if (check?.isAboveValue)
    return <Alert type="error" showIcon message={text.aboveValue} style={{ marginBottom: 12 }} />;
  if (check?.isOverBudget)
    return (
      <Alert
        type="warning"
        showIcon
        message={text.overBudgetTitle}
        style={{ marginBottom: 12 }}
      />
    );
  return null;
}
