import { useQuery } from '@tanstack/react-query';
import { useDebouncedValue } from '@/hooks/useDebouncedValue';
import { productionApi } from '../api/productionApi';

/** DEV-ALL-224 / 228: kiểm giá tổng ngay lúc nhập; không kiểm được thì không cảnh báo (máy chủ vẫn chặn khi lưu). */
export function useRateBudgetCheck(productId: number, totalPrice: number | null | undefined) {
  const typed = useDebouncedValue(totalPrice ?? 0);
  const check = useQuery({
    queryKey: ['product-rate-budget-check', productId, typed],
    queryFn: () => productionApi.checkProductRateBudget(productId, typed),
    enabled: typed > 0,
    retry: false,
  });
  // Đang gõ dở thì không giữ cảnh báo của số cũ.
  return typed > 0 && typed === totalPrice ? check.data : undefined;
}
