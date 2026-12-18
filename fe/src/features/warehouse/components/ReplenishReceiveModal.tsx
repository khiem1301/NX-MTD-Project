import { Alert, Button, Descriptions, Form, Input, Modal, Space, Spin } from 'antd';
import { useFormErrors } from '@/hooks/useFormErrors';
import dayjs from 'dayjs';
import { DataTable } from '@/components/common/DataTable';
import { DetailDescriptions } from '@/components/common/DetailModal';
import { AppDatePicker } from '@/components/common/DateInputs';
import { MODAL_WIDTH } from '@/components/common/modalSize';
import { MESSAGES } from '@/constants/messages';
import { fill } from '@/utils/format';
import { formatDeliveryDates } from '@/utils/expectedDelivery';
import { LABELS, MAX_RECEIPT_PHOTOS } from '../constants';
import { useCreateSupplementary, useShortDelivery } from '../hooks/useShortDeliveries';
import {
  remainingReplenish,
  toSupplementaryPayload,
  type SupplementaryValues,
} from '../utils/supplementaryPayload';
import { uploadReceiptPhotos } from '../utils/uploadReceiptPhotos';
import { PhotoPicker, photoRequiredRule } from '@/components/common/attachments';
import { shortDeliveryColumns } from './shortDeliveryColumns';
import { optionalLabel } from '@/utils/optionalLabel';
import { OrderCodeLink } from '@/components/common/OrderCodeLink';

type ReplenishReceiveModalProps = {
  requestId: number | undefined;
  onClose: () => void;
};

/**
 * Thủ kho nhận hàng bù cho đơn thiếu đã chọn giao bù: chỉ bảng NVL với ô số nhận, ngày nhập, ghi chú và nút Lập phiếu
 * bổ sung. Xem đầy đủ trạng thái, cách xử lý của đơn thiếu ở màn Thiếu NVL.
 */
export function ReplenishReceiveModal({ requestId, onClose }: ReplenishReceiveModalProps) {
  const detail = useShortDelivery(requestId);
  const supplementary = useCreateSupplementary();
  const [form] = Form.useForm<SupplementaryValues>();
  const formErrors = useFormErrors(form);
  const d = detail.data;

  const columns = shortDeliveryColumns({
    canEditReplenish: false,
    canReceive: true,
    replenishOf: () => 0,
    remaining: remainingReplenish,
    onReplenishChange: () => undefined,
  });

  return (
    <Modal
      open={requestId !== undefined}
      width={MODAL_WIDTH.lg}
      title={d ? `${LABELS.shortageReceiveTitle} — ${d.requestCode}` : LABELS.shortageReceiveTitle}
      onCancel={onClose}
      destroyOnHidden
      footer={
        d && (
          <Space>
            <Button onClick={onClose}>{MESSAGES.common.cancel}</Button>
            <Button
              type="primary"
              loading={supplementary.isPending}
              disabled={formErrors.hasError}
              onClick={() => form.submit()}
            >
              {LABELS.createSupplementary}
            </Button>
          </Space>
        )
      }
    >
      {detail.isLoading && <Spin />}
      {detail.error && <Alert type="error" message={detail.error.message} />}
      {d && (
        <Form
          form={form}
          onFieldsChange={formErrors.onFieldsChange}
          layout="vertical"
          initialValues={{ receiptDate: dayjs() }}
          onFinish={(values) =>
            supplementary.mutate(toSupplementaryPayload(d, values), {
              onSuccess: async (saved) => {
                await uploadReceiptPhotos(saved.materialReceiptId, values.photos);
                onClose();
              },
            })
          }
          disabled={supplementary.isPending}
        >
          <DetailDescriptions style={{ marginBottom: 16 }}>
            <Descriptions.Item label={LABELS.receiptCode}>{d.receiptCode}</Descriptions.Item>
            <Descriptions.Item label={LABELS.purchaseOrder}>{d.poCode ?? '—'}</Descriptions.Item>
            <Descriptions.Item label={LABELS.order}>
              <OrderCodeLink orderId={d.orderId} code={d.orderCode} />
            </Descriptions.Item>
            {!!d.expectedDeliveryCount && (
              <Descriptions.Item label={LABELS.replenishPlan}>
                {fill(
                  LABELS.replenishPlanValue,
                  d.replenishDeliveryCount ?? 0,
                  d.expectedDeliveryCount,
                  formatDeliveryDates(
                    d.expectedDeliveryDates,
                    d.expectedDeliveryDate,
                    d.expectedDeliveryDateTo,
                  ),
                )}
              </Descriptions.Item>
            )}
          </DetailDescriptions>
          <DataTable
            rowKey="requestLineId"
            columns={columns}
            dataSource={d.lines.filter((l) => remainingReplenish(l) > 0)}
            pagination={false}
          />
          <Space style={{ marginTop: 16 }} align="start" wrap>
            <Form.Item
              name="receiptDate"
              label={LABELS.receiptDate}
              rules={[{ required: true, message: MESSAGES.common.required }]}
            >
              <AppDatePicker />
            </Form.Item>
            <Form.Item name="note" label={optionalLabel(LABELS.note)}>
              <Input.TextArea rows={1} maxLength={1000} style={{ width: 420 }} />
            </Form.Item>
          </Space>
          <Form.Item
            name="photos"
            required
            label={LABELS.documentPhotos}
            extra={LABELS.documentPhotosHint}
            rules={[photoRequiredRule]}
          >
            <PhotoPicker maxFiles={MAX_RECEIPT_PHOTOS} />
          </Form.Item>
        </Form>
      )}
    </Modal>
  );
}
