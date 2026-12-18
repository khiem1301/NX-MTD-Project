import { useQuery } from '@tanstack/react-query';
import { useApiMutation } from '@/hooks/useApiMutation';
import { MESSAGES } from '@/constants/messages';
import { orderLimitApi, type OrderLimitsInput } from '../api/orderLimitApi';

const queryKey = ['order-limits'] as const;

export const useOrderLimits = () => useQuery({ queryKey, queryFn: orderLimitApi.get });

/** Trần dùng để cảnh báo trong ô đang nhập; chưa tải được thì chưa cảnh báo. */
export const useOrderInputLimits = () => {
  const { data } = useOrderLimits();
  return {
    qty: data?.maxQtyPerSize,
    price: data?.maxUnitPrice,
  };
};

export const useSaveOrderLimits = () =>
  useApiMutation((body: OrderLimitsInput) => orderLimitApi.save(body), {
    invalidate: [queryKey],
    successMessage: MESSAGES.orders.limits.saved,
  });
