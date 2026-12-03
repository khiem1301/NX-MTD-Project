import { useQuery } from '@tanstack/react-query';
import { useApiMutation } from '@/hooks/useApiMutation';
import { PURCHASE_TEXT } from '../constants';
import { purchaseApi } from '../api/purchaseApi';
import { useManagerRolePath } from '@/hooks/useRolePath';
import type {
  EditOrderPayload,
  ConfirmPaymentPayload,
  SetActualAmountPayload,
  PlacePayload,
  PurchaseOrderQuery,
  PurchaseRole,
  ReasonPayload,
  RepricePayload,
  SaveSupplierPayload,
  SupplierQuery,
  UpdatePaymentPayload,
} from '../types';

export const PURCHASE_KEY = ['purchase'] as const;
const suppliersKey = [...PURCHASE_KEY, 'suppliers'] as const;
const ordersKey = [...PURCHASE_KEY, 'orders'] as const;

// ---------- Nhà cung cấp ----------

export const useSuppliers = (query: SupplierQuery) =>
  useQuery({
    queryKey: [...suppliersKey, 'list', query],
    queryFn: () => purchaseApi.listSuppliers(query),
  });

/** Nhà cung cấp đang hợp tác cho ô chọn của Quản đốc. */
/** DEV-ALL-227: đơn mua đã đặt với một nhà cung cấp. */
export const useSupplierOrders = (
  supplierId: number | undefined,
  query: { page?: number; pageSize?: number },
) =>
  useQuery({
    queryKey: [...suppliersKey, 'orders', supplierId, query],
    queryFn: () => purchaseApi.listSupplierOrders(supplierId as number, query),
    enabled: supplierId !== undefined,
  });

export const useSupplierOptions = (enabled: boolean) =>
  useQuery({
    queryKey: [...suppliersKey, 'options'],
    queryFn: purchaseApi.supplierOptions,
    enabled,
  });

export const useSaveSupplier = (id: number | null) =>
  useApiMutation(
    async (body: SaveSupplierPayload): Promise<void> => {
      if (id === null) await purchaseApi.createSupplier(body);
      else await purchaseApi.updateSupplier(id, body);
    },
    { invalidate: [suppliersKey], successMessage: PURCHASE_TEXT.saved },
  );

export const useToggleSupplier = () =>
  useApiMutation(
    ({ id, reason }: { id: number; reason?: string | null }) =>
      reason === undefined
        ? purchaseApi.reactivateSupplier(id)
        : purchaseApi.discontinueSupplier(id, reason),
    { invalidate: [suppliersKey], successMessage: PURCHASE_TEXT.saved },
  );

// ---------- Đơn mua ----------

export const usePurchaseOrders = (role: PurchaseRole, query: PurchaseOrderQuery) =>
  useQuery({
    queryKey: [...ordersKey, role, 'list', query],
    queryFn: () => purchaseApi.listOrders(role, query),
  });

export const usePurchaseOrderDetail = (role: PurchaseRole, id: number | null) =>
  useQuery({
    queryKey: [...ordersKey, role, 'detail', id],
    queryFn: () => purchaseApi.getOrder(role, id!),
    enabled: id !== null,
  });

const afterAction = (successMessage: string) => ({ invalidate: [ordersKey], successMessage });

export const usePlaceOrder = (id: number) =>
  useApiMutation(
    (body: PlacePayload) => purchaseApi.place(id, body),
    afterAction(PURCHASE_TEXT.done.placed),
  );

export const useCancelOrder = (id: number) =>
  useApiMutation(
    (body: ReasonPayload) => purchaseApi.cancel(id, body),
    afterAction(PURCHASE_TEXT.done.cancelled),
  );

export const useRepriceOrder = (id: number) =>
  useApiMutation(
    (body: RepricePayload) => purchaseApi.reprice(id, body),
    afterAction(PURCHASE_TEXT.done.repriced),
  );

export const useConfirmPayment = (id: number) =>
  useApiMutation(
    (body: ConfirmPaymentPayload) => purchaseApi.confirmPayment(id, body),
    afterAction(PURCHASE_TEXT.done.paid),
  );

export const useEditOrder = (id: number) => {
  const role = useManagerRolePath();
  return useApiMutation(
    (body: EditOrderPayload) => purchaseApi.editOrder(role, id, body),
    afterAction(PURCHASE_TEXT.done.edited),
  );
};

export const useSetActualAmount = (id: number) =>
  useApiMutation(
    (body: SetActualAmountPayload) => purchaseApi.setActualAmount(id, body),
    afterAction(PURCHASE_TEXT.done.actualSaved),
  );

export const useUpdatePayment = (id: number) =>
  useApiMutation(
    ({ paymentId, body }: { paymentId: number; body: UpdatePaymentPayload }) =>
      purchaseApi.updatePayment(id, paymentId, body),
    afterAction(PURCHASE_TEXT.done.paymentUpdated),
  );

export const useReturnPayment = (id: number) =>
  useApiMutation(
    (body: ReasonPayload) => purchaseApi.returnPayment(id, body),
    afterAction(PURCHASE_TEXT.done.returned),
  );
