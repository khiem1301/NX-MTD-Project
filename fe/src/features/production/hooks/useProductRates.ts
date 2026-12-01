import { useQuery } from '@tanstack/react-query';
import { useApiMutation } from '@/hooks/useApiMutation';
import { productionApi } from '../api/productionApi';
import { PRODUCTION_TEXT } from '../constants';
import { operationsKey, pieceRatesKey } from './productionKeys';
import type {
  ApproveProductRatePayload,
  PieceRateRole,
  ProductRate,
  ProductRateKey,
  ProductRateQuery,
  RejectProductRatePayload,
  SetProductRatePayload,
} from '../types';

// ---------- DEV-ALL-215: bảng giá của mã hàng (nằm dưới khóa đơn giá để làm mới cùng lịch sử) ----------

const text = PRODUCTION_TEXT.productRates;
const invalidate = [pieceRatesKey, operationsKey];

export const useProductRates = (role: PieceRateRole, query: ProductRateQuery) =>
  useQuery({
    queryKey: [...pieceRatesKey, 'product', role, query],
    queryFn: () => productionApi.listProductRates(role, query),
  });

/** Đơn giá từng công đoạn của bảng đang xem; chưa chọn bảng thì không gọi. */
export const useProductRateItems = (role: PieceRateRole, batch: ProductRate | null) =>
  useQuery({
    queryKey: [...pieceRatesKey, 'product-items', role, batch],
    queryFn: () =>
      productionApi.listProductRateItems(role, {
        productId: batch!.productId,
        effectiveDate: batch!.effectiveDate,
        status: batch!.status,
      }),
    enabled: batch !== null,
  });

export const useSetProductRate = () =>
  useApiMutation(
    ({ body }: { body: SetProductRatePayload }) => productionApi.setProductRate(body),
    {
      invalidate,
      successMessage: PRODUCTION_TEXT.saved,
    },
  );

export const useSubmitProductRate = () =>
  useApiMutation((body: ProductRateKey) => productionApi.submitProductRate(body), {
    invalidate,
    successMessage: text.done.submitted,
  });

export const useApproveProductRate = () =>
  useApiMutation((body: ApproveProductRatePayload) => productionApi.approveProductRate(body), {
    invalidate,
    successMessage: text.done.approved,
  });

export const useRejectProductRate = () =>
  useApiMutation((body: RejectProductRatePayload) => productionApi.rejectProductRate(body), {
    invalidate,
    successMessage: text.done.rejected,
  });
