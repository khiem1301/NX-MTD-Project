import { useEffect, useMemo, useState } from 'react';
import { HomeOutlined } from '@ant-design/icons';
import { Drawer, Layout } from 'antd';
import { Outlet, useLocation, useNavigate } from 'react-router-dom';
import { HOME_ENTRY_KEY, MENU_GROUPS, SIDEBAR_HIDDEN } from '@/app/menuGroups';
import { MENU_ENTRIES } from '@/app/menu';
import { ROUTES } from '@/constants/routes';
import { useAuth } from '@/hooks/useAuth';
import { useRealtimeSync } from '@/features/notification';
import { AppHeader } from './AppHeader';
import { buildNavigation, findActiveLeaf } from './menuModel';
import { SideMenu } from './SideMenu';
import { useMediaQuery } from '@/hooks/useMediaQuery';
import { Brand } from './Brand';
import { isWorkshopRole, MOBILE_QUERY, mobileShortcuts } from './mobileNav';
import { MobileTabBar } from './MobileTabBar';
import { useWorkshopMobile } from '@/hooks/useWorkshopMobile';
import './layout.css';

const COLLAPSED_KEY = 'nxmtd.sider.collapsed';
const SIDER_WIDTH = 240;
const SIDER_COLLAPSED_WIDTH = 72;
const SIDER_BG = '#111827';

function readCollapsed(): boolean {
  try {
    return localStorage.getItem(COLLAPSED_KEY) === '1';
  } catch {
    return false;
  }
}

function writeCollapsed(value: boolean) {
  try {
    localStorage.setItem(COLLAPSED_KEY, value ? '1' : '0');
  } catch {
    // Trình duyệt chặn lưu trữ: chỉ mất việc nhớ trạng thái, không ảnh hưởng chức năng.
  }
}

export function MainLayout() {
  const { user } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const isDesktop = useMediaQuery('(min-width: 992px)');
  const showSearch = useMediaQuery('(min-width: 768px)');
  const [collapsed, setCollapsed] = useState(readCollapsed);
  const [drawerOpen, setDrawerOpen] = useState(false);

  const role = user?.role;
  const teamType = user?.teamType;
  const nav = useMemo(
    () =>
      buildNavigation(
        MENU_ENTRIES,
        MENU_GROUPS,
        role,
        SIDEBAR_HIDDEN,
        { key: HOME_ENTRY_KEY, icon: <HomeOutlined /> },
        teamType,
      ),
    [role, teamType],
  );
  const active = findActiveLeaf(location.pathname, nav.leaves);
  const isWorkshopMobile = useWorkshopMobile(isWorkshopRole(role), MOBILE_QUERY);
  useRealtimeSync();

  useEffect(() => {
    document.title = active ? `${active.label} · NX-MTD` : 'NX-MTD';
  }, [active]);

  if (!user) return null;

  const go = (path: string) => {
    setDrawerOpen(false);
    navigate(path);
  };
  const toggleMenu = () => {
    if (!isDesktop) {
      setDrawerOpen(true);
      return;
    }
    const next = !collapsed;
    setCollapsed(next);
    writeCollapsed(next);
  };
  const menu = (inDrawer: boolean) => (
    <>
      <Brand collapsed={!inDrawer && collapsed} onClick={() => go(ROUTES.home)} />
      <div className="app-sider__scroll">
        <SideMenu
          items={nav.items}
          selectedPath={active?.path}
          activeGroupKey={active?.groupKey}
          collapsed={!inDrawer && collapsed}
          onNavigate={go}
        />
      </div>
    </>
  );

  return (
    <Layout style={{ minHeight: '100vh' }}>
      {isDesktop && (
        <Layout.Sider
          className="app-sider"
          width={SIDER_WIDTH}
          collapsedWidth={SIDER_COLLAPSED_WIDTH}
          collapsed={collapsed}
          trigger={null}
          collapsible
          theme="dark"
        >
          {menu(false)}
        </Layout.Sider>
      )}
      {!isDesktop && (
        <Drawer
          placement="left"
          width={SIDER_WIDTH + 20}
          open={drawerOpen}
          onClose={() => setDrawerOpen(false)}
          closable={false}
          styles={{
            header: { display: 'none' },
            body: { padding: 0, background: SIDER_BG, display: 'flex', flexDirection: 'column' },
          }}
        >
          {menu(true)}
        </Drawer>
      )}
      <Layout style={{ minWidth: 0 }}>
        <AppHeader
          user={user}
          leaves={nav.leaves}
          active={active}
          isDesktop={isDesktop}
          showSearch={showSearch}
          collapsed={collapsed}
          onToggleMenu={toggleMenu}
        />
        <Layout.Content className="app-content">
          {/* Khoá theo mục menu: chỉ hiện dần khi đổi màn, không dựng lại khi đi giữa các trang con. */}
          <div key={active?.path ?? location.pathname} className="app-page">
            <Outlet />
          </div>
        </Layout.Content>
        {isWorkshopMobile && (
          <MobileTabBar
            shortcuts={mobileShortcuts(role, nav.leaves)}
            activePath={active?.path}
            onNavigate={go}
            onOpenMenu={() => setDrawerOpen(true)}
          />
        )}
      </Layout>
    </Layout>
  );
}
