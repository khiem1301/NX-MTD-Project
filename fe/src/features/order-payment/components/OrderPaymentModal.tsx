import { useState } from 'react';
import { Button, Descriptions, Divider, Result, Space, Spin, Typography } from 'antd';
import { useSearchParams } from 'react-router-dom';
import { AuditHistoryTable } from '@/components/common/AuditHistoryTable';
import { DataTable } from '@/components/common/DataTable';
import { DetailModal } from '@/components/common/DetailModal';
import { QueryError } from '@/components/common/QueryError';
import { StatusTag } from '@/components/common/StatusTag';
import { ERROR_CODES } from '@/constants/errorCodes';
import { MESSAGES } from '@/constants/messages';
import type { ApiError } from '@/types/api';
import { formatCurrency } from '@/utils/format';
import { ORDER_PAYMENT_STATE_LABEL, ORDER_PAYMENT_TEXT } from '../constants';
import { useOrderPaymentDetail } from '../hooks/useOrderPayment';
import type { OrderPaymentLine } from '../types';
import { remainingLabel } from '../utils/remaining';
import { FinalAmountModal } from './FinalAmountModal';
import { paymentColumns } from './paymentColumns';
import { PaymentFormModal } from './PaymentFormModal';
import { PaymentPhotosModal } from './PaymentPhotosModal';

const text = ORDER_PAYMENT_TEXT.detail;

type Dialog =
  | { kind: 'final' }
  | { kind: 'payment'; editing: OrderPaymentLine | null }
  | { kind: 'photos'; payment: OrderPaymentLine }
  | null;

/**
 * Chi tiết thanh toán một đơn hàng, mở theo ?id=<orderId>: giá trị chốt, tổng đã thanh toán, số còn lại (có dấu) và các lần
 * thanh toán. Không xóa được lần thanh toán; sửa trong 24 giờ kèm lý do.
 */
export function OrderPaymentModal() {
  const [searchParams, setSearchParams] = useSearchParams();
  const idParam = Number(searchParams.get('id'));
  const id = Number.isInteger(idParam) && idParam > 0 ? idParam : null;
  const { data, isLoading, error, refetch } = useOrderPaymentDetail(id);
  const [dialog, setDialog] = useState<Dialog>(null);
  const closeDialog = () => setDialog(null);
  const notFound = (error as ApiError | null)?.errorCode === ERROR_CODES.CommonNotFound;

  const columns = paymentColumns(
    (p) => setDialog({ kind: 'payment', editing: p }),
    (p) => setDialog({ kind: 'photos', payment: p }),
  );

  const actions = data && (
    <Space wrap>
      {data.canEditFinalAmount && (
        <Button onClick={() => setDialog({ kind: 'final' })}>
          {data.finalAmountSetAt === null
            ? ORDER_PAYMENT_TEXT.actions.setFinal
            : ORDER_PAYMENT_TEXT.actions.editFinal}
        </Button>
      )}
      <Button
        type="primary"
        disabled={data.finalAmount === null}
        onClick={() => setDialog({ kind: 'payment', editing: null })}
      >
        {ORDER_PAYMENT_TEXT.actions.addPayment}
      </Button>
    </Space>
  );

  return (
    <DetailModal
      open={id !== null}
      onClose={() => setSearchParams({})}
      title={data?.orderCode}
      extra={actions}
    >
      {isLoading && <Spin />}
      {notFound && <Result status="404" subTitle={MESSAGES.common.notFound} />}
      {!notFound && <QueryError error={error} onRetry={() => void refetch()} />}
      {data && (
        <>
          <Descriptions bordered size="small" column={{ xs: 1, sm: 2 }}>
            <Descriptions.Item label={ORDER_PAYMENT_TEXT.columns.customer}>
              {data.customerName}
            </Descriptions.Item>
            <Descriptions.Item label={ORDER_PAYMENT_TEXT.columns.state}>
              <StatusTag status={data.state} labels={ORDER_PAYMENT_STATE_LABEL} />
            </Descriptions.Item>
            <Descriptions.Item label={ORDER_PAYMENT_TEXT.columns.orderAmount}>
              {formatCurrency(data.orderAmount)}
            </Descriptions.Item>
            <Descriptions.Item label={text.finalAmount}>
              {data.finalAmount === null ? text.notSet : formatCurrency(data.finalAmount)}
            </Descriptions.Item>
            <Descriptions.Item label={text.paid}>
              {formatCurrency(data.paidAmount)}
            </Descriptions.Item>
            <Descriptions.Item label={text.remaining} span={2}>
              <Typography.Text strong>{remainingLabel(data.remaining)}</Typography.Text>
            </Descriptions.Item>
            {data.finalAmountReason && (
              <Descriptions.Item label={text.finalReason} span={2}>
                {data.finalAmountReason}
              </Descriptions.Item>
            )}
          </Descriptions>

          <Divider orientation="left">{text.payments}</Divider>
          {data.finalAmount === null && (
            <Typography.Paragraph type="secondary">{text.needFinal}</Typography.Paragraph>
          )}
          <DataTable<OrderPaymentLine>
            rowKey="orderPaymentId"
            size="small"
            columns={columns}
            dataSource={data.payments}
            pagination={false}
            locale={{ emptyText: text.noPayments }}
            scroll={{ x: 'max-content' }}
          />

          <Divider orientation="left">{text.history}</Divider>
          <AuditHistoryTable history={data.history} />

          <FinalAmountModal order={data} open={dialog?.kind === 'final'} onClose={closeDialog} />
          <PaymentFormModal
            order={data}
            open={dialog?.kind === 'payment'}
            editing={dialog?.kind === 'payment' ? dialog.editing : null}
            onClose={closeDialog}
          />
          {dialog?.kind === 'photos' && (
            <PaymentPhotosModal payment={dialog.payment} onClose={closeDialog} />
          )}
        </>
      )}
    </DetailModal>
  );
}
