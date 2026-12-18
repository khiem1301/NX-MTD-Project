import { API } from '@/constants/apiEndpoints';
import { apiClient } from '@/services/apiClient';
import type { ApiResponse } from '@/types/api';

/** DEV-ALL-228: trần nhập liệu Admin lưu. */
export type OrderLimitsInput = {
  maxQtyPerSize: number;
  maxUnitPrice: number;
};

/** Trần đang áp dụng (khớp OrderLimitsDto), kèm mức cao nhất hệ thống nhận được (DEV-ALL-240). */
export type OrderLimits = OrderLimitsInput & {
  systemMaxQtyPerSize: number;
  systemMaxUnitPrice: number;
};

export const orderLimitApi = {
  get: async (): Promise<OrderLimits> =>
    (await apiClient.get<ApiResponse<OrderLimits>>(API.orderLimits)).data.data,
  save: async (body: OrderLimitsInput): Promise<OrderLimits> =>
    (await apiClient.put<ApiResponse<OrderLimits>>(API.orderLimits, body)).data.data,
};
