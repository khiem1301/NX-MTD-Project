import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { MESSAGES } from '@/constants/messages';
import { useApiMutation } from '@/hooks/useApiMutation';
import { customerApi, orderApi, orderMarkerApi, productApi } from '../api/orderApi';
import { useProductScope } from '@/hooks/useProductScope';
import type {
  CreateOrderPayload,
  CustomerQuery,
  OrderOverviewQuery,
  OrderQuery,
  ProductQuery,
  SaveCustomerPayload,
  SaveOrderMarkersPayload,
  SaveProductPayload,
  SaveProductSpecPayload,
  UpdateOrderPayload,
} from '../types';

export const ORDERS_KEY = ['orders'] as const;
const PRODUCTS_KEY = [...ORDERS_KEY, 'products'] as const;
const CUSTOMERS_KEY = [...ORDERS_KEY, 'customers'] as const;
/** Mã hàng / khách / đơn đổi thì dropdown tra cứu của luồng khác cũng phải tải lại. */
const LOOKUPS_KEY = ['order-lookups'] as const;

/** DEV-ALL-220: tiến độ của đơn; nằm dưới khóa đơn nên làm mới cùng lúc với đơn. */
export const useOrderProgress = (orderId: number) =>
  useQuery({
    queryKey: [...ORDERS_KEY, 'progress', orderId],
    queryFn: () => orderApi.progress(orderId),
  });

export const useCustomers = (query: CustomerQuery = {}) =>
  useQuery({
    queryKey: [...CUSTOMERS_KEY, 'list', query],
    queryFn: () => customerApi.list(query),
    placeholderData: keepPreviousData,
  });

/** Mọi khách hàng ở dạng rút gọn cho ô chọn (form đơn hàng, bộ lọc đơn hàng); không phân trang. */
export const useCustomerOptions = () =>
  useQuery({ queryKey: [...CUSTOMERS_KEY, 'options'], queryFn: () => customerApi.options() });

export const useToggleCustomer = () =>
  useApiMutation(
    ({ id, reason }: { id: number; reason?: string | null }) =>
      reason === undefined ? customerApi.reactivate(id) : customerApi.discontinue(id, reason),
    { invalidate: [CUSTOMERS_KEY], successMessage: MESSAGES.common.saved },
  );

export const useSaveCustomer = () =>
  useApiMutation(
    ({ id, body }: { id?: number; body: SaveCustomerPayload }) =>
      id === undefined ? customerApi.create(body) : customerApi.update(id, body).then(() => id),
    { invalidate: [CUSTOMERS_KEY], successMessage: MESSAGES.common.saved },
  );

export const useProducts = (query: ProductQuery) => {
  const scope = useProductScope();
  return useQuery({
    queryKey: [...PRODUCTS_KEY, scope, query],
    queryFn: () => productApi.list(query, scope),
    placeholderData: keepPreviousData,
  });
};

export const useSaveProduct = () =>
  useApiMutation(
    ({ id, body }: { id?: number; body: SaveProductPayload }) =>
      id === undefined ? productApi.create(body) : productApi.update(id, body).then(() => id),
    { invalidate: [PRODUCTS_KEY, LOOKUPS_KEY], successMessage: MESSAGES.common.saved },
  );

/** Chi tiết mã hàng (mô tả + lịch sử); chỉ vai trò được xem lịch sử mới gọi. */
export const useProduct = (productId: number | undefined, enabled: boolean) =>
  useQuery({
    queryKey: [...PRODUCTS_KEY, 'detail', productId],
    queryFn: () => productApi.get(productId ?? 0),
    enabled: enabled && productId !== undefined,
  });

export const useProductSpec = (productId: number | undefined) => {
  const scope = useProductScope();
  return useQuery({
    queryKey: [...PRODUCTS_KEY, 'spec', scope, productId],
    queryFn: () => productApi.getSpec(productId ?? 0, scope),
    enabled: productId !== undefined,
  });
};

/** Lưu định mức: đơn hàng cũng đọc biến thể và số cần theo định mức, nên làm mới cả nhóm đơn / NVL của đơn. */
export const useSaveProductSpec = () => {
  const scope = useProductScope();
  return useApiMutation(
    ({ id, body }: { id: number; body: SaveProductSpecPayload }) =>
      productApi.saveSpec(id, body, scope),
    {
      invalidate: [PRODUCTS_KEY, ORDERS_KEY, ['lookups'], ['warehouse']],
      successMessage: MESSAGES.common.saved,
    },
  );
};

export const useDiscontinueProduct = () =>
  useApiMutation((id: number) => productApi.discontinue(id), {
    invalidate: [PRODUCTS_KEY, LOOKUPS_KEY],
    successMessage: MESSAGES.common.saved,
  });

export const useReactivateProduct = () =>
  useApiMutation((id: number) => productApi.reactivate(id), {
    invalidate: [PRODUCTS_KEY, LOOKUPS_KEY],
    successMessage: MESSAGES.common.saved,
  });

export const useOrders = (query: OrderQuery) =>
  useQuery({
    queryKey: [...ORDERS_KEY, 'list', query],
    queryFn: () => orderApi.list(query),
    placeholderData: keepPreviousData,
  });

export const useOrder = (id: number | null) =>
  useQuery({
    queryKey: [...ORDERS_KEY, 'detail', id],
    queryFn: () => orderApi.get(id as number),
    enabled: id !== null,
  });

/** Quản đốc xem đơn: dữ liệu khác với của Admin nên dùng khóa riêng. */
export const useOrderOverviews = (query: OrderOverviewQuery) =>
  useQuery({
    queryKey: [...ORDERS_KEY, 'overview-list', query],
    queryFn: () => orderApi.overviews(query),
    placeholderData: keepPreviousData,
  });

export const useOrderOverview = (id: number) =>
  useQuery({
    queryKey: [...ORDERS_KEY, 'overview', id],
    queryFn: () => orderApi.overview(id),
    enabled: Number.isInteger(id),
  });

/** Mã gợi ý chỉ lấy khi mở form tạo đơn; không cache để mã luôn mới. */
export const useNextOrderCode = (enabled: boolean) =>
  useQuery({
    queryKey: [...ORDERS_KEY, 'next-code'],
    queryFn: orderApi.nextCode,
    enabled,
    gcTime: 0,
    staleTime: 0,
  });

export const useCreateOrder = () =>
  useApiMutation((body: CreateOrderPayload) => orderApi.create(body), {
    invalidate: [ORDERS_KEY, LOOKUPS_KEY],
    successMessage: MESSAGES.common.saved,
  });

export const useUpdateOrder = (id: number) =>
  useApiMutation((body: UpdateOrderPayload) => orderApi.update(id, body), {
    invalidate: [ORDERS_KEY, LOOKUPS_KEY],
    successMessage: MESSAGES.common.saved,
  });

export const useCancelOrder = (id: number) =>
  useApiMutation(
    ({ reason, rowVer }: { reason: string | null; rowVer: string }) =>
      orderApi.cancel(id, reason, rowVer),
    {
      invalidate: [ORDERS_KEY, LOOKUPS_KEY],
    },
  );

export const useStartProduction = (id: number) =>
  useApiMutation((rowVer: string) => orderApi.startProduction(id, rowVer), {
    invalidate: [ORDERS_KEY, LOOKUPS_KEY],
    successMessage: MESSAGES.orders.productionStarted,
  });

export const useStopOrder = (id: number) =>
  useApiMutation(
    ({ reason, rowVer }: { reason: string; rowVer: string }) => orderApi.stop(id, reason, rowVer),
    {
      invalidate: [ORDERS_KEY, LOOKUPS_KEY],
    },
  );

/** Bìa cắt của đơn (DEV-ALL-85): Admin, Quản đốc khai bìa theo từng mã hàng của đơn. */
export const useOrderMarkers = (orderId: number) =>
  useQuery({
    queryKey: [...ORDERS_KEY, 'markers', orderId],
    queryFn: () => orderMarkerApi.get(orderId),
  });

/** Lưu bìa: lệnh cắt ước vải theo bìa nên làm mới cả nhóm cắt. */
export const useSaveOrderMarkers = (orderId: number) =>
  useApiMutation(
    ({ productId, body }: { productId: number; body: SaveOrderMarkersPayload }) =>
      orderMarkerApi.save(orderId, productId, body),
    {
      invalidate: [[...ORDERS_KEY, 'markers', orderId], ['cutting']],
      successMessage: MESSAGES.common.saved,
    },
  );
