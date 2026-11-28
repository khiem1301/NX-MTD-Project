import { REASON_MAX_LENGTH } from '@/constants/limits';
import { useFormErrors } from '@/hooks/useFormErrors';
import { useEffect } from 'react';
import { Form, Input, Modal } from 'antd';
import { MESSAGES } from '@/constants/messages';
import { QtyInput } from '@/components/common/QtyInput';
import { useUpdateQcBatch } from '../hooks/useQcBatches';
import type { QcBatch, QcRole } from '../types';
import { OUTPUT_MAX_QTY, PRODUCTION_TEXT } from '../constants';

const text = PRODUCTION_TEXT.qc;
const required = [{ required: true, message: PRODUCTION_TEXT.required }];

type EditValues = { finishedQty: number; reason?: string };

/** Sửa số hàng đạt của một đợt. Sau hết ca chỉ Quản đốc sửa và phải ghi lý do (BE kiểm). */
export function QcEditModal({
  role,
  batch,
  onClose,
}: {
  role: QcRole;
  batch: QcBatch | null;
  onClose: () => void;
}) {
  const [form] = Form.useForm<EditValues>();
  const formErrors = useFormErrors(form);
  const update = useUpdateQcBatch(role);
  const needReason = role === 'manager' || (batch !== null && !batch.canEdit);

  useEffect(() => {
    if (batch) form.setFieldsValue({ finishedQty: batch.finishedQty, reason: undefined });
  }, [batch, form]);

  return (
    <Modal
      open={batch !== null}
      title={text.editTitle}
      okText={MESSAGES.common.save}
      cancelText={MESSAGES.common.cancel}
      confirmLoading={update.isPending}
      onOk={() => form.submit()}
      okButtonProps={{ disabled: formErrors.hasError }}
      onCancel={onClose}
      destroyOnHidden
    >
      <Form
        onFieldsChange={formErrors.onFieldsChange}
        form={form}
        layout="vertical"
        preserve={false}
        onFinish={(values) =>
          batch &&
          update.mutate(
            {
              id: batch.qcBatchId,
              body: {
                finishedQty: values.finishedQty,
                reason: values.reason?.trim() || undefined,
                rowVer: batch.rowVer,
              },
            },
            { onSuccess: onClose },
          )
        }
      >
        <Form.Item
          name="finishedQty"
          label={text.form.qty}
          rules={[
            ...required,
            { type: 'number', min: 1, message: text.form.qtyMin },
            { type: 'number', max: OUTPUT_MAX_QTY, message: text.form.qtyMax },
          ]}
        >
          <QtyInput min={1} max={OUTPUT_MAX_QTY} style={{ width: 180 }} />
        </Form.Item>
        {needReason && (
          <Form.Item
            name="reason"
            label={text.form.reason}
            rules={[{ required: true, whitespace: true, message: MESSAGES.common.reasonRequired }]}
          >
            <Input.TextArea rows={2} maxLength={REASON_MAX_LENGTH} showCount />
          </Form.Item>
        )}
      </Form>
    </Modal>
  );
}
