import { Suspense } from 'react';
import { Space, Spin, Tabs, Tag } from 'antd';
import { ORDER_DETAIL_TABS } from '@/app/orderDetailTabs';
import { DetailModal } from '@/components/common/DetailModal';
import { StatusTag } from '@/components/common/StatusTag';
import { MESSAGES } from '@/constants/messages';
import { ORDER_STATUS_TAG } from '@/constants/orderStatus';
import { ROLES } from '@/constants/roles';
import { usePermission } from '@/hooks/usePermission';
import { useOrder, useOrderOverview } from '../hooks/useOrders';
import { OrderMarkersTab } from './OrderMarkersTab';
import { OrderProgressBar } from './OrderProgressBar';
import { OrderReadOnlyGrid } from './OrderReadOnlyGrid';
import { OrderSummary } from './OrderSummary';

type OrderDetailModalProps = { orderId: number; onClose: () => void };

/**
 * Xem nhanh chi tiết đơn từ mã đơn ở các màn khác (Admin, Quản đốc): thông tin chung, tiến độ, lưới số lượng, NVL của đơn và bìa cắt.
 * Chỉ xem (các tab dùng chế độ đã đóng); muốn sửa hoặc xem lịch sử thì vào trang chi tiết đơn. Admin đọc qua API của Admin (có thành tiền), Quản đốc qua API xem đơn.
 */
export function OrderDetailModal({ orderId, onClose }: OrderDetailModalProps) {
  const { hasRole } = usePermission();
  const isAdmin = hasRole(ROLES.Admin);
  const admin = useOrder(isAdmin ? orderId : null);
  // Số không nguyên làm hook này không gọi API (Quản đốc mới cần).
  const manager = useOrderOverview(isAdmin ? Number.NaN : orderId);
  const { data, isLoading, error } = isAdmin ? admin : manager;

  return (
    <DetailModal
      open
      onClose={onClose}
      size="xl"
      loading={isLoading}
      error={error}
      title={
        data && (
          <Space size={8} wrap>
            {data.orderCode}
            <StatusTag status={data.status} labels={ORDER_STATUS_TAG} />
            {data.isDelayRisk && <Tag color="red">{MESSAGES.orders.delayRisk}</Tag>}
            {data.customerName}
          </Space>
        )
      }
    >
      {data && (
        <Tabs
          size="small"
          items={[
            {
              key: 'overview',
              label: MESSAGES.orders.gridTab,
              children: (
                <>
                  <OrderSummary order={data} showAmount={isAdmin} />
                  <OrderProgressBar orderId={data.orderId} />
                  <OrderReadOnlyGrid
                    lines={data.lines}
                    productOperations={data.productOperations}
                  />
                </>
              ),
            },
            ...ORDER_DETAIL_TABS.map((t) => ({
              key: t.key,
              label: t.label,
              children: (
                <Suspense fallback={<Spin />}>
                  <t.Component orderId={data.orderId} isClosed />
                </Suspense>
              ),
            })),
            {
              key: 'markers',
              label: MESSAGES.orders.markersTab,
              children: (
                <OrderMarkersTab orderId={data.orderId} orderCode={data.orderCode} isClosed />
              ),
            },
          ]}
        />
      )}
    </DetailModal>
  );
}
