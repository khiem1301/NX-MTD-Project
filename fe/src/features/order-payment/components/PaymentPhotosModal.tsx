import { Modal } from 'antd';
import { AttachmentGallery } from '@/components/common/attachments';
import { ATTACHMENT_OWNER, ATTACHMENT_PURPOSE } from '@/types/attachment';
import { formatDate } from '@/utils/format';
import { MAX_PAYMENT_PHOTOS, ORDER_PAYMENT_TEXT } from '../constants';
import type { OrderPaymentLine } from '../types';

type PaymentPhotosModalProps = { payment: OrderPaymentLine; onClose: () => void };

/** Ảnh chứng từ của một lần thanh toán; còn trong hạn sửa thì thêm / gỡ được (vd ảnh tải lỗi lúc ghi nhận). */
export function PaymentPhotosModal({ payment, onClose }: PaymentPhotosModalProps) {
  return (
    <Modal
      open
      title={`${ORDER_PAYMENT_TEXT.pay.viewPhotos} · ${formatDate(payment.paymentDate)}`}
      footer={null}
      onCancel={onClose}
    >
      <AttachmentGallery
        ownerType={ATTACHMENT_OWNER.OrderPayment}
        ownerId={payment.orderPaymentId}
        purpose={ATTACHMENT_PURPOSE.PaymentProof}
        canEdit={payment.canEdit}
        maxFiles={MAX_PAYMENT_PHOTOS}
      />
    </Modal>
  );
}
