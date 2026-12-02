import { NoteModal } from '@/components/common/NoteModal';
import { ReasonModal } from '@/components/common/ReasonModal';
import { PRODUCTION_TEXT } from '../constants';
import { useApproveProductRate, useRejectProductRate } from '../hooks/useProductRates';
import type { ProductRate } from '../types';

const text = PRODUCTION_TEXT.productRates;
const rateText = PRODUCTION_TEXT.pieceRates;

type ProductRateReviewModalsProps = {
  approving: ProductRate | null;
  rejecting: ProductRate | null;
  onCloseApprove: () => void;
  onCloseReject: () => void;
};

/** Hộp thoại Admin duyệt (ghi chú không bắt buộc) hoặc từ chối (bắt buộc lý do) cả bảng giá của mã hàng. */
export function ProductRateReviewModals({
  approving,
  rejecting,
  onCloseApprove,
  onCloseReject,
}: ProductRateReviewModalsProps) {
  const approve = useApproveProductRate();
  const reject = useRejectProductRate();
  return (
    <>
      <NoteModal
        open={approving !== null}
        title={text.approveTitle}
        label={rateText.note}
        required={false}
        loading={approve.isPending}
        onCancel={onCloseApprove}
        onSubmit={(note) =>
          approving &&
          approve.mutate(
            {
              productId: approving.productId,
              effectiveDate: approving.effectiveDate,
              note: note ?? undefined,
            },
            { onSuccess: onCloseApprove },
          )
        }
      />
      <ReasonModal
        open={rejecting !== null}
        title={text.rejectTitle}
        loading={reject.isPending}
        onCancel={onCloseReject}
        onSubmit={(reason) =>
          rejecting &&
          reject.mutate(
            {
              productId: rejecting.productId,
              effectiveDate: rejecting.effectiveDate,
              reason,
            },
            { onSuccess: onCloseReject },
          )
        }
      />
    </>
  );
}
