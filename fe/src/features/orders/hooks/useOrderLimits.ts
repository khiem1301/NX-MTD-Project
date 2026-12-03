import { useQuery } from '@tanstack/react-query';
import { useApiMutation } from '@/hooks/useApiMutation';
import { MESSAGES } from '@/constants/messages';
import { orderLimitApi, type OrderLimits } from '../api/orderLimitApi';

const queryKey = ['order-limits'] as const;

export const useOrderLimits = () => useQuery({ queryKey, queryFn: orderLimitApi.get });

export const useSaveOrderLimits = () =>
  useApiMutation((body: OrderLimits) => orderLimitApi.save(body), {
    invalidate: [queryKey],
    successMessage: MESSAGES.orders.limits.saved,
  });
