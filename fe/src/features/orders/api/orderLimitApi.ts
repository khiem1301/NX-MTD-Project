import { API } from '@/constants/apiEndpoints';
import { apiClient } from '@/services/apiClient';
import type { ApiResponse } from '@/types/api';

/** DEV-ALL-228: trần nhập liệu đơn hàng (khớp OrderLimitsDto); 0 = không giới hạn. */
export type OrderLimits = {
  maxQtyPerSize: number;
  maxUnitPrice: number;
};

export const orderLimitApi = {
  get: async (): Promise<OrderLimits> =>
    (await apiClient.get<ApiResponse<OrderLimits>>(API.orderLimits)).data.data,
  save: async (body: OrderLimits): Promise<OrderLimits> =>
    (await apiClient.put<ApiResponse<OrderLimits>>(API.orderLimits, body)).data.data,
};
