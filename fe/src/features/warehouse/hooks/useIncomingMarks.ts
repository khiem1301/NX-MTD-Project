import { useMemo } from 'react';
import { MATERIAL_SOURCE, RECEIPT_STATUS } from '../constants';
import { useReceipts } from './useReceipts';
import { useShortDeliveries } from './useShortDeliveries';

/** Đơn hàng (NVL khách cấp) và đơn mua đang ở một trạng thái đặc biệt, để gắn nhãn ở các tab chờ nhận. */
export type IncomingMarks = {
  /** Có yêu cầu giao bù đang chờ hàng về. */
  replenishOrderIds: Set<number>;
  replenishPoCodes: Set<string>;
  /** Thủ kho đã lập phiếu nhập, đang chờ Quản đốc xác nhận. */
  pendingOrderIds: Set<number>;
  pendingPoCodes: Set<string>;
};

export const NO_MARKS: IncomingMarks = {
  replenishOrderIds: new Set(),
  replenishPoCodes: new Set(),
  pendingOrderIds: new Set(),
  pendingPoCodes: new Set(),
};

export const useIncomingMarks = (): IncomingMarks => {
  const shortages = useShortDeliveries({ page: 1, pageSize: 500, awaitingReplenish: true });
  const receipts = useReceipts({ page: 1, pageSize: 500, status: RECEIPT_STATUS.PENDING });
  const shortageItems = shortages.data?.items;
  const receiptItems = receipts.data?.items;
  return useMemo(() => {
    const marks: IncomingMarks = {
      replenishOrderIds: new Set(),
      replenishPoCodes: new Set(),
      pendingOrderIds: new Set(),
      pendingPoCodes: new Set(),
    };
    for (const i of shortageItems ?? []) {
      if (i.source === MATERIAL_SOURCE.CUSTOMER && i.orderId !== null)
        marks.replenishOrderIds.add(i.orderId);
      if (i.source === MATERIAL_SOURCE.SUPPLIER && i.poCode) marks.replenishPoCodes.add(i.poCode);
    }
    for (const i of receiptItems ?? []) {
      if (i.source === MATERIAL_SOURCE.CUSTOMER && i.orderId !== null)
        marks.pendingOrderIds.add(i.orderId);
      if (i.source === MATERIAL_SOURCE.SUPPLIER && i.poCode) marks.pendingPoCodes.add(i.poCode);
    }
    return marks;
  }, [shortageItems, receiptItems]);
};
