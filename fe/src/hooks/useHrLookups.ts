import { useQuery } from '@tanstack/react-query';
import { hrLookupApi } from '@/services/hrLookupApi';

const KEY = ['hr-lookups'] as const;

export const useTeamLookup = () =>
  useQuery({ queryKey: [...KEY, 'teams'], queryFn: hrLookupApi.teams });

/** Bậc thợ đang dùng dạng lựa chọn cho Select. */
export const useGradeCodeLookup = () => {
  const query = useQuery({ queryKey: [...KEY, 'grade-codes'], queryFn: hrLookupApi.gradeCodes });
  const options = (query.data ?? []).map((c) => ({ value: c.gradeCode, label: c.gradeCode }));
  return { ...query, options };
};

export const useTeamMemberLookup = (teamId: number | null) =>
  useQuery({
    queryKey: [...KEY, 'team-members', teamId],
    queryFn: () => hrLookupApi.teamMembers(teamId as number),
    enabled: teamId !== null,
  });
