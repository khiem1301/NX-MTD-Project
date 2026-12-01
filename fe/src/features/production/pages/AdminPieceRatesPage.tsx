import { useState } from 'react';
import { DataTable } from '@/components/common/DataTable';
import { FilterSelect } from '@/components/common/FilterSelect';
import { NoteModal } from '@/components/common/NoteModal';
import { PageCard } from '@/components/common/PageCard';
import { QueryError } from '@/components/common/QueryError';
import { ReasonModal } from '@/components/common/ReasonModal';
import { TableToolbar } from '@/components/common/TableToolbar';
import { DEFAULT_PAGE_SIZE } from '@/constants/pagination';
import { ProductSelect } from '../components/ProductSelect';
import { productRateColumns } from '../components/productRateColumns';
import { ProductRateDetailModal } from '../components/ProductRateDetailModal';
import { PRODUCTION_TEXT } from '../constants';
import {
  useApproveProductRate,
  useProductRates,
  useRejectProductRate,
} from '../hooks/useProductRates';
import type { PieceRateStatus, ProductRate, ProductRateQuery } from '../types';

const text = PRODUCTION_TEXT.productRates;
const rateText = PRODUCTION_TEXT.pieceRates;

/** Admin không thấy bảng Nháp (chưa gửi duyệt): tab "Tất cả" gồm các trạng thái còn lại. */
const STATUS_OPTIONS = (['PendingApproval', 'Approved', 'Rejected'] as PieceRateStatus[]).map(
  (value) => ({ value, label: rateText.status[value].text }),
);

/**
 * UC26, DEV-ALL-215 — Admin duyệt hoặc từ chối đơn giá theo cả mã hàng (từ chối bắt buộc lý do); mở từng dòng để xem đơn giá
 * của mỗi công đoạn. Kế toán đặt và gửi duyệt giá ở màn "Công đoạn và đơn giá".
 */
export function AdminPieceRatesPage() {
  const [query, setQuery] = useState<ProductRateQuery>({ page: 1, pageSize: DEFAULT_PAGE_SIZE });
  const [viewing, setViewing] = useState<ProductRate | null>(null);
  const [approving, setApproving] = useState<ProductRate | null>(null);
  const [rejecting, setRejecting] = useState<ProductRate | null>(null);
  const rates = useProductRates('admin', query);
  const approve = useApproveProductRate();
  const reject = useRejectProductRate();

  const columns = productRateColumns({
    onView: setViewing,
    onApprove: setApproving,
    onReject: setRejecting,
  });

  return (
    <PageCard title={rateText.adminTitle}>
      <TableToolbar
        filters={
          <>
            <ProductSelect
              allowClear
              value={query.productId}
              placeholder={PRODUCTION_TEXT.selectProduct}
              onChange={(productId) => setQuery({ ...query, page: 1, productId })}
            />
            <FilterSelect<PieceRateStatus>
              value={query.status}
              placeholder={text.columns.status}
              style={{ width: 200 }}
              options={STATUS_OPTIONS}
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
        scroll={{ x: 'max-content' }}
        pagination={{
          current: rates.data?.page ?? query.page,
          pageSize: rates.data?.pageSize ?? query.pageSize,
          total: rates.data?.totalItems ?? 0,
          showSizeChanger: true,
          onChange: (page, pageSize) => setQuery({ ...query, page, pageSize }),
        }}
      />

      <ProductRateDetailModal role="admin" batch={viewing} onClose={() => setViewing(null)} />
      <NoteModal
        open={approving !== null}
        title={text.approveTitle}
        label={rateText.note}
        required={false}
        loading={approve.isPending}
        onCancel={() => setApproving(null)}
        onSubmit={(note) =>
          approving &&
          approve.mutate(
            {
              productId: approving.productId,
              effectiveDate: approving.effectiveDate,
              note: note ?? undefined,
            },
            { onSuccess: () => setApproving(null) },
          )
        }
      />
      <ReasonModal
        open={rejecting !== null}
        title={text.rejectTitle}
        loading={reject.isPending}
        onCancel={() => setRejecting(null)}
        onSubmit={(reason) =>
          rejecting &&
          reject.mutate(
            {
              productId: rejecting.productId,
              effectiveDate: rejecting.effectiveDate,
              reason,
            },
            { onSuccess: () => setRejecting(null) },
          )
        }
      />
    </PageCard>
  );
}
