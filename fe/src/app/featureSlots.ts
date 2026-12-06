import { lazy } from 'react';

/**
 * Điểm mở rộng: component của một feature được feature khác dùng (Coding Rules 4.3 cấm feature import chéo nhau).
 * Gom ở tầng app như ORDER_DETAIL_TABS; nạp lười để màn dùng không kéo cả feature kia vào gói.
 */

/** Định mức mã hàng (orders) — thêm NVL mới ngay trên dòng định mức (DEV-ALL-61). */
export const MaterialFormModalSlot = lazy(() =>
  import('@/features/warehouse').then((m) => ({ default: m.MaterialFormModal })),
);

/** Đơn mua (purchase) — Quản đốc lập đơn mua NVL bằng form của feature kho. */
export const PurchaseOrderFormModalSlot = lazy(() =>
  import('@/features/warehouse').then((m) => ({ default: m.PurchaseOrderFormModal })),
);

/** Thông báo (notification) — bấm thông báo lệch kiểm cuối đơn mở ngay cửa sổ chi tiết của feature KPI, không chuyển trang. */
export const KpiMismatchModalSlot = lazy(() =>
  import('@/features/kpi').then((m) => ({ default: m.MismatchDetailModal })),
);

/** Thông số hệ thống (DEV-ALL-230) — mỗi khối cấu hình là màn của một feature. */
export const OrderLimitsSlot = lazy(() =>
  import('@/features/orders').then((m) => ({ default: m.OrderLimitsPage })),
);

export const MealSettingsSlot = lazy(() =>
  import('@/features/meal').then((m) => ({ default: m.MealSettingsPage })),
);

export const SkillFactorsSlot = lazy(() =>
  import('@/features/production').then((m) => ({ default: m.SkillFactorsPage })),
);

/** Mã đơn bấm được (OrderCodeLink) — mở nhanh chi tiết đơn của feature đơn hàng ngay trên màn đang xem. */
export const OrderDetailModalSlot = lazy(() =>
  import('@/features/orders').then((m) => ({ default: m.OrderDetailModal })),
);
