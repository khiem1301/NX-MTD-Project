import { useState } from 'react';
import { useFormErrors } from '@/hooks/useFormErrors';
import { Form, Input, Modal, Space } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { OrderSelect } from '@/components/common/OrderSelect';
import { MESSAGES } from '@/constants/messages';
import { API_DATE, formatQty } from '@/utils/format';
import {
  DISPATCH_LABELS,
  DISPATCH_MAX_DAYS_AHEAD,
  DISPATCH_MAX_QTY,
  DISPATCH_MESSAGES,
} from '../constants';
import { useCreateDispatch, useDispatchable } from '../hooks/useDispatch';
import type { DispatchableLine } from '../types';
import { MODAL_WIDTH } from '@/components/common/modalSize';
import { DataTable } from '@/components/common/DataTable';
import { AppDatePicker } from '@/components/common/DateInputs';
import { QtyInput } from '@/components/common/QtyInput';
import { maxQtyRule } from '@/utils/qtyLimit';
import { optionalLabel } from '@/utils/optionalLabel';

type DispatchCreateModalProps = { open: boolean; onClose: () => void };
type FormValues = {
  deliveryDate: Dayjs;
  deliveryAddress: string;
  note?: string;
  qty: Record<string, number | null>;
};

/** UC45: Quản đốc lập phiếu xuất hàng kiêm lệnh giao; thành phẩm được giữ chỗ ngay khi lập. */
export function DispatchCreateModal({ open, onClose }: DispatchCreateModalProps) {
  const [form] = Form.useForm<FormValues>();
  const formErrors = useFormErrors(form);
  const [orderId, setOrderId] = useState<number>();
  const lines = useDispatchable(orderId);
  const create = useCreateDispatch();
  const required = [{ required: true, message: MESSAGES.common.required }];
  // whitespace chỉ dùng cho ô chữ: gắn vào ô ngày (Dayjs) thì validator luôn báo thiếu.
  const requiredText = [{ required: true, whitespace: true, message: MESSAGES.common.required }];

  const handleFinish = (values: FormValues) => {
    if (orderId === undefined) return;
    const payload = Object.entries(values.qty ?? {})
      .filter(([, q]) => (q ?? 0) > 0)
      .map(([id, q]) => ({ orderLineId: Number(id), issueQty: q ?? 0 }));
    create.mutate(
      {
        orderId,
        deliveryDate: values.deliveryDate.format(API_DATE),
        deliveryAddress: values.deliveryAddress.trim(),
        note: values.note,
        lines: payload,
      },
      { onSuccess: onClose },
    );
  };

  return (
    <Modal
      open={open}
      width={MODAL_WIDTH.md}
      title={DISPATCH_LABELS.create}
      okText={MESSAGES.common.confirm}
      cancelText={MESSAGES.common.cancel}
      confirmLoading={create.isPending}
      okButtonProps={{
        disabled: orderId === undefined || (lines.data ?? []).length === 0 || formErrors.hasError,
      }}
      onOk={() =>
        Modal.confirm({ title: DISPATCH_MESSAGES.confirmCreate, onOk: () => form.submit() })
      }
      onCancel={onClose}
      destroyOnHidden
    >
      <Form
        onFieldsChange={formErrors.onFieldsChange}
        form={form}
        layout="vertical"
        onFinish={handleFinish}
        disabled={create.isPending}
        initialValues={{ deliveryDate: dayjs().add(1, 'day') }}
      >
        <Space wrap align="start">
          <Form.Item label={DISPATCH_LABELS.order} required>
            <OrderSelect
              value={orderId}
              placeholder={DISPATCH_LABELS.selectOrder}
              onChange={(id, address) => {
                setOrderId(id);
                form.setFieldValue('qty', {});
                // Địa chỉ giao khai ở đơn hàng được điền sẵn, người lập phiếu vẫn sửa được (vd giao về địa chỉ khác).
                if (address) form.setFieldValue('deliveryAddress', address);
              }}
            />
          </Form.Item>
          <Form.Item name="deliveryDate" label={DISPATCH_LABELS.deliveryDate} rules={required}>
            <AppDatePicker
              disabledDate={(d) =>
                d.isBefore(dayjs(), 'day') ||
                d.isAfter(dayjs().add(DISPATCH_MAX_DAYS_AHEAD, 'day'), 'day')
              }
            />
          </Form.Item>
        </Space>
        <Form.Item
          name="deliveryAddress"
          label={DISPATCH_LABELS.deliveryAddress}
          rules={requiredText}
        >
          <Input maxLength={500} />
        </Form.Item>
        <Form.Item name="note" label={optionalLabel(DISPATCH_LABELS.note)}>
          <Input.TextArea rows={2} maxLength={1000} showCount />
        </Form.Item>
        <DataTable<DispatchableLine>
          rowKey="orderLineId"
          size="small"
          pagination={false}
          loading={lines.isFetching}
          dataSource={lines.data}
          columns={[
            {
              title: DISPATCH_LABELS.orderLine,
              key: 'line',
              render: (_, l) => `${l.productCode} - ${l.color} - ${l.sizeCode}`,
            },
            { title: DISPATCH_LABELS.orderedQty, dataIndex: 'orderedQty', align: 'right' },
            { title: DISPATCH_LABELS.issuedQty, dataIndex: 'issuedQty', align: 'right' },
            { title: DISPATCH_LABELS.remainingQty, dataIndex: 'remainingQty', align: 'right' },
            {
              title: DISPATCH_LABELS.availableQty,
              dataIndex: 'availableQty',
              align: 'right',
              render: formatQty,
            },
            {
              title: DISPATCH_LABELS.exportQty,
              key: 'qty',
              render: (_, l) => {
                // Số còn phải xuất và tồn thành phẩm là trần nghiệp vụ: vượt thì báo lỗi, không tự cắt số.
                const limit = Math.min(l.remainingQty, Math.floor(l.availableQty));
                return (
                  <Form.Item
                    name={['qty', String(l.orderLineId)]}
                    rules={[maxQtyRule(limit)]}
                    style={{ marginBottom: 0 }}
                  >
                    <QtyInput min={0} max={DISPATCH_MAX_QTY} disabled={limit <= 0} />
                  </Form.Item>
                );
              },
            },
          ]}
        />
      </Form>
    </Modal>
  );
}
