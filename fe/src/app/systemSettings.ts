import { toPageRoutes } from '@/components/guards/pageRoutes';
import { MESSAGES } from '@/constants/messages';
import { ROLES } from '@/constants/roles';
import { ROUTES } from '@/constants/routes';
import type { MenuEntry } from '@/types/menu';

/** DEV-ALL-230: màn "Thông số hệ thống" ghép nhiều feature nên khai báo ở tầng app. */
export const systemSettingsMenu: MenuEntry[] = [
  {
    key: 'system-settings',
    label: MESSAGES.systemSettings.title,
    path: ROUTES.systemSettings,
    roles: [ROLES.Admin],
  },
];

export const systemSettingsRoutes = toPageRoutes([
  {
    path: ROUTES.systemSettings,
    roles: [ROLES.Admin],
    page: async () => (await import('./SystemSettingsPage')).SystemSettingsPage,
  },
]);
