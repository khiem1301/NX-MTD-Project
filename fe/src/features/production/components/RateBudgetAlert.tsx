import { Typography } from 'antd';
import { PRODUCTION_TEXT } from '../constants';
import { useRateBudgetCheck } from '../hooks/useRateBudgetCheck';

const text = PRODUCTION_TEXT.productRates;

type RateBudgetAlertProps = { productId: number; totalPrice: number | null | undefined };

/** Cảnh báo ngay dưới ô giá tổng: đỏ khi không được phép lưu, vàng khi vượt mức trả công. */
export function RateBudgetAlert({ productId, totalPrice }: RateBudgetAlertProps) {
  const check = useRateBudgetCheck(productId, totalPrice);
  if (!check?.isAboveValue && !check?.isOverBudget) return null;
  return (
    <Typography.Text
      type={check.isAboveValue ? 'danger' : 'warning'}
      role="alert"
      style={{ display: 'block', fontSize: 12 }}
    >
      {check.isAboveValue ? text.aboveValue : text.overBudgetTitle}
    </Typography.Text>
  );
}
