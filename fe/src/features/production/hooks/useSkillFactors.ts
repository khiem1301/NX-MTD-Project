import { useQuery } from '@tanstack/react-query';
import { useApiMutation } from '@/hooks/useApiMutation';
import { productionApi } from '../api/productionApi';
import { PRODUCTION_TEXT } from '../constants';
import type { SkillFactors } from '../types';
import { skillFactorsKey } from './productionKeys';

/** DEV-ALL-213: hệ số TGQĐ theo bậc (chỉ Admin gọi). */
export const useSkillFactors = () =>
  useQuery({ queryKey: skillFactorsKey, queryFn: productionApi.getSkillFactors });

export const useSaveSkillFactors = () =>
  useApiMutation((body: SkillFactors) => productionApi.saveSkillFactors(body), {
    invalidate: [skillFactorsKey],
    successMessage: PRODUCTION_TEXT.saved,
  });
