import type { ColumnsType } from 'antd/es/table';
import { DataTable } from '@/components/common/DataTable';
import { DetailModal } from '@/components/common/DetailModal';
import { QueryError } from '@/components/common/QueryError';
import { fill, formatCurrency, formatDate } from '@/utils/format';
import { PRODUCTION_TEXT } from '../constants';
import { useProductRateItems } from '../hooks/useProductRates';
import type { PieceRate, PieceRateRole, ProductRate } from '../types';

const text = PRODUCTION_TEXT.productRates;

const columns: ColumnsType<PieceRate> = [
  {
    title: text.columns.operation,
    key: 'operation',
    render: (_, r) => `${r.operationCode} - ${r.operationName}`,
  },
  {
    title: text.columns.rate,
    dataIndex: 'rate',
    align: 'right',
    render: (v: number) => formatCurrency(v),
  },
];

type ProductRateDetailModalProps = {
  role: PieceRateRole;
  batch: ProductRate | null;
  onClose: () => void;
};

/** Đơn giá từng công đoạn trong một bảng giá của mã hàng (chỉ xem). */
export function ProductRateDetailModal({ role, batch, onClose }: ProductRateDetailModalProps) {
  const items = useProductRateItems(role, batch);
  return (
    <DetailModal
      open={batch !== null}
      onClose={onClose}
      title={
        batch
          ? fill(text.detailTitle, batch.productCode, formatDate(batch.effectiveDate))
          : undefined
      }
      size="md"
    >
      <QueryError error={items.error} onRetry={() => void items.refetch()} />
      <DataTable<PieceRate>
        rowKey="pieceRateId"
        size="small"
        columns={columns}
        dataSource={items.data}
        loading={items.isFetching}
        pagination={false}
        scroll={{ y: 420 }}
      />
    </DetailModal>
  );
}
