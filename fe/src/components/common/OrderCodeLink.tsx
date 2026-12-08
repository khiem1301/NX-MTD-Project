import { Suspense, useState } from 'react';
import { Button } from 'antd';
import { OrderDetailModalSlot } from '@/app/featureSlots';
import { ROLES } from '@/constants/roles';
import { usePermission } from '@/hooks/usePermission';

type OrderCodeLinkProps = { orderId: number | null | undefined; code: string | null | undefined };

/**
 * Mã đơn hàng bấm được để xem nhanh chi tiết đơn (Admin, Quản đốc). Role khác, hoặc dòng không có đơn, thì chỉ hiện chữ
 * vì API chi tiết đơn không mở cho họ.
 */
export function OrderCodeLink({ orderId, code }: OrderCodeLinkProps) {
  const { hasRole } = usePermission();
  const [open, setOpen] = useState(false);
  if (!code) return <>—</>;
  if (!orderId || !hasRole(ROLES.Admin, ROLES.Manager)) return <>{code}</>;

  return (
    <>
      <Button
        type="link"
        size="small"
        style={{ padding: 0, height: 'auto' }}
        onClick={() => setOpen(true)}
      >
        {code}
      </Button>
      {open && (
        <Suspense fallback={null}>
          <OrderDetailModalSlot orderId={orderId} onClose={() => setOpen(false)} />
        </Suspense>
      )}
    </>
  );
}
