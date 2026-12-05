import { ROLES } from '@/constants/roles';
import { ROUTES } from '@/constants/routes';
import type { MenuEntry } from '@/types/menu';
import { GR_LABELS } from './constants';

export const gradeMenu: MenuEntry[] = [
  {
    key: 'grades',
    label: 'Bậc thợ',
    path: ROUTES.grades,
    roles: [ROLES.TeamLeader, ROLES.TeamDeputy, ROLES.Admin, ROLES.Manager],
  },
  {
    key: 'grade-criteria',
    label: 'Mốc % xét bậc',
    path: ROUTES.gradeCriteria,
    roles: [ROLES.Admin],
  },
  {
    key: 'grade-levels',
    label: GR_LABELS.levelsTitle,
    path: ROUTES.gradeLevels,
    roles: [ROLES.Admin],
  },
];
