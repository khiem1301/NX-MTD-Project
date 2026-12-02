import { useState } from 'react';
import { Button, Flex, Typography } from 'antd';
import { DollarOutlined } from '@ant-design/icons';
import { DataTable } from '@/components/common/DataTable';
import { QueryError } from '@/components/common/QueryError';
import { PRODUCTION_TEXT } from '../constants';
import { useProductRates, useSubmitProductRate } from '../hooks/useProductRates';
import type { OperationRole, ProductRate } from '../types';
import { productRateColumns } from './productRateColumns';
import { ProductRateDetailModal } from './ProductRateDetailModal';
import { ProductRateModal } from './ProductRateModal';
import { ProductRateReviewModals } from './ProductRateReviewModals';

const text = PRODUCTION_TEXT.productRates;

/** Số bảng giá gần nhất hiện trên màn công đoạn. */
const RECENT_COUNT = 5;

type ProductRatePanelProps = { role: OperationRole; productId: number; productLabel: string };

/**
 * DEV-ALL-215: khung đơn giá của mã hàng trên màn công đoạn. Kế toán: đặt giá tổng, gửi duyệt, xem từng bảng giá.
 * Admin: xem từng bảng giá, duyệt hoặc từ chối bảng đang chờ.
 */
export function ProductRatePanel({ role, productId, productLabel }: ProductRatePanelProps) {
  const isAdmin = role === 'admin';
  const rates = useProductRates(role, { page: 1, pageSize: RECENT_COUNT, productId });
  const submit = useSubmitProductRate();
  const [isSetting, setSetting] = useState(false);
  const [viewing, setViewing] = useState<ProductRate | null>(null);
  const [approving, setApproving] = useState<ProductRate | null>(null);
  const [rejecting, setRejecting] = useState<ProductRate | null>(null);

  const columns = productRateColumns({
    onView: setViewing,
    ...(isAdmin
      ? { onApprove: setApproving, onReject: setRejecting }
      : {
          onSubmit: (batch: ProductRate) =>
            submit.mutate({ productId: batch.productId, effectiveDate: batch.effectiveDate }),
        }),
  });

  return (
    <>
      <Flex justify="space-between" align="center" wrap gap={12}>
        <Typography.Text strong>{text.panelTitle}</Typography.Text>
        {!isAdmin && (
          <Button type="primary" icon={<DollarOutlined />} onClick={() => setSetting(true)}>
            {text.set}
          </Button>
        )}
      </Flex>
      <QueryError error={rates.error} onRetry={() => void rates.refetch()} />
      <DataTable<ProductRate>
        rowKey={(r) => `${r.effectiveDate}-${r.status}`}
        size="small"
        columns={columns}
        dataSource={rates.data?.items}
        loading={rates.isFetching}
        locale={{ emptyText: text.empty }}
        scroll={{ x: 'max-content' }}
        pagination={false}
      />
      <ProductRateDetailModal role={role} batch={viewing} onClose={() => setViewing(null)} />
      {isAdmin && (
        <ProductRateReviewModals
          approving={approving}
          rejecting={rejecting}
          onCloseApprove={() => setApproving(null)}
          onCloseReject={() => setRejecting(null)}
        />
      )}
      {isSetting && !isAdmin && (
        <ProductRateModal
          productId={productId}
          productLabel={productLabel}
          onClose={() => setSetting(false)}
        />
      )}
    </>
  );
}
