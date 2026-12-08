import { API } from '@/constants/apiEndpoints';
import { apiClient } from '@/services/apiClient';
import type { ApiResponse } from '@/types/api';

/** DEV-ALL-229: khớp GradeCriterionDto; null = không đặt mốc. */
export type GradeCriterion = {
  gradeCode: string;
  minEfficiencyPercent: number | null;
  maxDefectRatePercent: number | null;
  maxAbsenceRatePercent: number | null;
};

export const gradeCriteriaApi = {
  get: async (): Promise<GradeCriterion[]> =>
    (await apiClient.get<ApiResponse<GradeCriterion[]>>(API.gradeCriteria)).data.data,
  save: async (items: GradeCriterion[]): Promise<GradeCriterion[]> =>
    (await apiClient.put<ApiResponse<GradeCriterion[]>>(API.gradeCriteria, items)).data.data,
};
