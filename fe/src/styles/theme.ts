import type { ThemeConfig } from 'antd';

/**
 * Giao diện chung: màn xưởng dùng trên điện thoại nên chữ và vùng bấm phải đủ lớn
 * (Rules FE: nút to, tối đa 3 thao tác).
 */
export const antdTheme: ThemeConfig = {
  token: {
    colorPrimary: '#4f46e5',
    colorInfo: '#4f46e5',
    colorLink: '#4f46e5',
    colorSuccess: '#16a34a',
    colorWarning: '#ea580c',
    colorError: '#dc2626',
    borderRadius: 6,
    borderRadiusLG: 8,
    colorTextBase: '#0f172a',
    colorBorderSecondary: '#e8ebf2',
    fontFamily: "'Be Vietnam Pro', 'Segoe UI', system-ui, -apple-system, Roboto, sans-serif",
    fontSize: 14,
    lineHeight: 1.5,
    controlHeight: 32,
  },
  components: {
    Table: {
      headerBg: '#f8fafc',
      headerColor: '#475569',
      rowHoverBg: '#f5f5ff',
      cellPaddingBlock: 8,
      cellPaddingInline: 12,
    },
    Layout: {
      siderBg: '#111827',
      bodyBg: '#f4f6fb',
      headerBg: '#ffffff',
      headerPadding: '0 16px',
      headerHeight: 56,
    },
    Menu: {
      darkItemBg: '#111827',
      darkSubMenuItemBg: '#0b1120',
      darkItemSelectedBg: '#4f46e5',
      darkItemHoverBg: 'rgba(255, 255, 255, 0.08)',
      itemBorderRadius: 6,
      itemMarginInline: 8,
      itemHeight: 36,
      iconSize: 16,
      collapsedIconSize: 18,
    },
    Card: {
      paddingLG: 16,
      headerHeight: 48,
      boxShadowTertiary: '0 1px 3px rgba(15, 23, 42, 0.06), 0 4px 14px rgba(15, 23, 42, 0.04)',
    },
    Button: {
      fontWeight: 500,
      primaryShadow: '0 2px 6px rgba(79, 70, 229, 0.28)',
    },
    Tabs: {
      titleFontSize: 14,
    },
    // Khung cảnh báo / lỗi / thông tin gọn: ít khoảng trắng, icon nhỏ (chữ tiêu đề chỉnh ở global.css).
    Alert: {
      defaultPadding: '5px 10px',
      withDescriptionPadding: '8px 12px',
      withDescriptionIconSize: 16,
    },
  },
};
