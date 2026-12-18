import { EditOutlined, PictureOutlined } from '@ant-design/icons';
import { Space, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { IconAction } from '@/components/common/IconAction';
import { MESSAGES } from '@/constants/messages';
import { formatCurrency, formatDate, formatDateTime } from '@/utils/format';
import { ORDER_PAYMENT_METHOD_LABEL, ORDER_PAYMENT_TEXT } from '../constants';
import type { OrderPaymentLine } from '../types';

const text = ORDER_PAYMENT_TEXT.detail;

/** Cột bảng các lần thanh toán: xem ảnh chứng từ ở mọi dòng, sửa khi còn trong hạn. */
export const paymentColumns = (
  onEdit: (payment: OrderPaymentLine) => void,
  onPhotos: (payment: OrderPaymentLine) => void,
): ColumnsType<OrderPaymentLine> => [
  {
    title: ORDER_PAYMENT_TEXT.pay.date,
    dataIndex: 'paymentDate',
    render: (v: string) => formatDate(v),
  },
  {
    title: ORDER_PAYMENT_TEXT.pay.amount,
    dataIndex: 'amount',
    align: 'right',
    render: (v: number) => (
      <Typography.Text type={v < 0 ? 'danger' : undefined}>{formatCurrency(v)}</Typography.Text>
    ),
  },
  {
    title: ORDER_PAYMENT_TEXT.pay.method,
    dataIndex: 'paymentMethod',
    render: (v: OrderPaymentLine['paymentMethod']) => ORDER_PAYMENT_METHOD_LABEL[v],
  },
  {
    title: ORDER_PAYMENT_TEXT.pay.note,
    dataIndex: 'paymentNote',
    render: (v: string | null) => v ?? '—',
  },
  { title: text.enteredAt, dataIndex: 'createdAt', render: (v: string) => formatDateTime(v) },
  {
    title: text.edited,
    key: 'edited',
    render: (_, p) => (p.updatedAt ? `${formatDateTime(p.updatedAt)}: ${p.editReason ?? ''}` : '—'),
  },
  {
    title: MESSAGES.common.actions,
    key: 'action',
    render: (_, p) => (
      <Space size={4}>
        <IconAction
          title={ORDER_PAYMENT_TEXT.pay.viewPhotos}
          icon={<PictureOutlined />}
          onClick={() => onPhotos(p)}
        />
        {p.canEdit && (
          <IconAction
            title={ORDER_PAYMENT_TEXT.actions.editPayment}
            icon={<EditOutlined />}
            onClick={() => onEdit(p)}
          />
        )}
      </Space>
    ),
  },
];
