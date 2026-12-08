import { useQuery } from '@tanstack/react-query';
import { MESSAGES } from '@/constants/messages';
import { useApiMutation } from '@/hooks/useApiMutation';
import { gradeCriteriaApi, type GradeCriterion } from '../api/gradeCriteriaApi';
import { GRADE_KEY } from './useGrade';

// Nằm dưới GRADE_KEY để thêm / ngừng / xóa bậc thì danh sách mốc nạp lại.
const queryKey = [...GRADE_KEY, 'criteria'] as const;

export const useGradeCriteria = () => useQuery({ queryKey, queryFn: gradeCriteriaApi.get });

export const useSaveGradeCriteria = () =>
  useApiMutation((items: GradeCriterion[]) => gradeCriteriaApi.save(items), {
    invalidate: [queryKey],
    successMessage: MESSAGES.gradeCriteria.saved,
  });
