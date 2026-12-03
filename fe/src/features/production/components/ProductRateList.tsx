import { useState } from 'react';
import { DataTable } from '@/components/common/DataTable';
import { FilterSelect } from '@/components/common/FilterSelect';
import { QueryError } from '@/components/common/QueryError';
import { TableToolbar } from '@/components/common/TableToolbar';
import { DEFAULT_PAGE_SIZE } from '@/constants/pagination';
import { PRODUCTION_TEXT } from '../constants';
import { useProductRates, useSubmitProductRate } from '../hooks/useProductRates';
import type { OperationRole, PieceRateStatus, ProductRate, ProductRateQuery } from '../types';
import { productRateColumns } from './productRateColumns';
import { ProductRateReviewModals } from './ProductRateReviewModals';
import { ProductSelect } from './ProductSelect';

const text = PRODUCTION_TEXT.productRates;
const rateText = PRODUCTION_TEXT.pieceRates;

/** DEV-ALL-223: danh sách không hiện bảng bị từ chối (BE cũng loại). */
const LIST_STATUSES: PieceRateStatus[] = ['Draft', 'PendingApproval', 'Approved'];
/** Admin không thấy bảng Nháp (chưa gửi duyệt). */
const ADMIN_STATUSES = LIST_STATUSES.filter((s) => s !== 'Draft');

const statusOptions = (statuses: PieceRateStatus[]) =>
  statuses.map((value) => ({ value, label: rateText.status[value].text }));

type ProductRateListProps = {
  role: OperationRole;
  /** Mở màn công đoạn và đơn giá của mã hàng. */
  onOpenProduct: (productId: number) => void;
};

/**
 * Màn đầu của "Công đoạn và đơn giá": bảng giá của mọi mã hàng. Admin duyệt / từ chối ngay trên dòng; Kế toán gửi duyệt bảng Nháp.
 * Bấm con mắt (hoặc chọn mã hàng ở ô lọc) để vào công đoạn và đơn giá chi tiết của mã hàng.
 */
export function ProductRateList({ role, onOpenProduct }: ProductRateListProps) {
  const isAdmin = role === 'admin';
  const [query, setQuery] = useState<ProductRateQuery>({ page: 1, pageSize: DEFAULT_PAGE_SIZE });
  const [approving, setApproving] = useState<ProductRate | null>(null);
  const [rejecting, setRejecting] = useState<ProductRate | null>(null);
  const rates = useProductRates(role, query);
  const submit = useSubmitProductRate();

  const columns = productRateColumns({
    onView: (batch) => onOpenProduct(batch.productId),
    ...(isAdmin
      ? { onApprove: setApproving, onReject: setRejecting }
      : {
          onSubmit: (batch: ProductRate) =>
            submit.mutate({ productId: batch.productId, effectiveDate: batch.effectiveDate }),
        }),
  });

  return (
    <>
      <TableToolbar
        filters={
          <>
            <ProductSelect
              allowClear
              value={undefined}
              placeholder={PRODUCTION_TEXT.selectProduct}
              onChange={(productId) => productId !== undefined && onOpenProduct(productId)}
            />
            <FilterSelect<PieceRateStatus>
              value={query.status}
              placeholder={text.columns.status}
              style={{ width: 200 }}
              options={statusOptions(isAdmin ? ADMIN_STATUSES : LIST_STATUSES)}
              onChange={(status) => setQuery({ ...query, page: 1, status })}
            />
          </>
        }
      />

      <QueryError error={rates.error} onRetry={() => void rates.refetch()} />

      <DataTable<ProductRate>
        rowKey={(r) => `${r.productId}-${r.effectiveDate}-${r.status}`}
        size="small"
        columns={columns}
        dataSource={rates.data?.items}
        loading={rates.isFetching}
        locale={{ emptyText: text.empty }}
        scroll={{ x: 'max-content' }}
        pagination={{
          current: rates.data?.page ?? query.page,
          pageSize: rates.data?.pageSize ?? query.pageSize,
          total: rates.data?.totalItems ?? 0,
          showSizeChanger: true,
          onChange: (page, pageSize) => setQuery({ ...query, page, pageSize }),
        }}
      />

      {isAdmin && (
        <ProductRateReviewModals
          approving={approving}
          rejecting={rejecting}
          onCloseApprove={() => setApproving(null)}
          onCloseReject={() => setRejecting(null)}
        />
      )}
    </>
  );
}
