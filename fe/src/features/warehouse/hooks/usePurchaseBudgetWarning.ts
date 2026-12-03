import { useQuery } from '@tanstack/react-query';
import { useDebouncedValue } from '@/hooks/useDebouncedValue';
import { useManagerRolePath } from '@/hooks/useRolePath';
import { warehouseApi } from '../api/warehouseApi';

/** DEV-ALL-224: đang nhập đơn mua mà tiền vượt mức chi NVL của đơn hàng thì trả true; không kiểm được thì thôi. */
export function usePurchaseBudgetWarning(orderId: number | undefined, amount: number): boolean {
  const role = useManagerRolePath();
  const typed = useDebouncedValue(amount);
  const check = useQuery({
    queryKey: ['purchase-budget-check', role, orderId, typed],
    queryFn: () => warehouseApi.checkPurchaseBudget(role, orderId as number, typed),
    enabled: orderId !== undefined && typed > 0,
    retry: false,
  });
  return orderId !== undefined && amount > 0 && check.data?.isOverBudget === true;
}
