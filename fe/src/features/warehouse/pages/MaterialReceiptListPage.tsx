import { IconAction } from '@/components/common/IconAction';
import { useState } from 'react';
import { PlusOutlined, EyeOutlined } from '@ant-design/icons';
import { Button, Card, type TableColumnsType } from 'antd';
import { Can } from '@/components/guards/Can';
import { QueryError } from '@/components/common/QueryError';
import { StatusTag } from '@/components/common/StatusTag';
import { MESSAGES } from '@/constants/messages';
import { ROLES } from '@/constants/roles';
import { useTableQuery } from '@/hooks/useTableQuery';
import { fill, formatDate, formatDateTime } from '@/utils/format';
import { ReceiptDetailModal } from '../components/ReceiptDetailModal';
import { PurchaseOrderFormModal } from '../components/PurchaseOrderFormModal';
import { ReceiptFormModal } from '../components/ReceiptFormModal';
import { LABELS, RECEIPT_STATUS_LABEL } from '../constants';
import { useReceipts } from '../hooks/useReceipts';
import type { MaterialReceipt, MaterialReceiptListItem } from '../types';
import { DebouncedSearch } from '@/components/common/DebouncedSearch';
import { FilterSelect } from '@/components/common/FilterSelect';
import { DataTable } from '@/components/common/DataTable';
import { TableToolbar } from '@/components/common/TableToolbar';
import { OrderCodeLink } from '@/components/common/OrderCodeLink';

type Filters = { keyword?: string; status?: string };

const STATUS_OPTIONS = Object.entries(RECEIPT_STATUS_LABEL).map(([value, l]) => ({
  value,
  label: l.text,
}));

/** UC37 / UC39: danh sách phiếu nhập NVL (Thủ kho lập, Quản đốc xác nhận). Quản đốc, Admin tạo đơn mua NVL ngay tại đây. */
export function MaterialReceiptListPage() {
  const table = useTableQuery<Filters>({});
  const receipts = useReceipts(table.params);
  const [viewingId, setViewingId] = useState<number>();
  const [editing, setEditing] = useState<MaterialReceipt | null>(null);
  const [formOpen, setFormOpen] = useState(false);
  const [purchaseFormOpen, setPurchaseFormOpen] = useState(false);

  const openForm = (receipt: MaterialReceipt | null) => {
    setViewingId(undefined);
    setEditing(receipt);
    setFormOpen(true);
  };

  const columns: TableColumnsType<MaterialReceiptListItem> = [
    {
      title: LABELS.receiptCode,
      dataIndex: 'receiptCode',
    },
    {
      title: LABELS.order,
      dataIndex: 'orderCode',
      render: (v: string | null, r) => <OrderCodeLink orderId={r.orderId} code={v} />,
    },
    { title: LABELS.receiptDate, dataIndex: 'receiptDate', render: formatDate },
    { title: LABELS.lineCount, dataIndex: 'lineCount', align: 'right' },
    { title: LABELS.submittedAt, dataIndex: 'submittedAt', render: formatDateTime },
    {
      title: LABELS.status,
      dataIndex: 'status',
      render: (v: string, r) => (
        <StatusTag
          status={v}
          labels={RECEIPT_STATUS_LABEL}
          title={
            r.confirmedByName
              ? fill(
                  MESSAGES.common.confirmedByAt,
                  r.confirmedByName,
                  formatDateTime(r.confirmedAt),
                )
              : undefined
          }
        />
      ),
    },
    {
      title: MESSAGES.common.actions,
      key: 'action',
      render: (_, r) => (
        <IconAction
          title={MESSAGES.common.view}
          icon={<EyeOutlined />}
          onClick={() => setViewingId(r.materialReceiptId)}
        />
      ),
    },
  ];

  return (
    <Card
      title={LABELS.receiptsTitle}
      extra={
        <>
          <Can roles={[ROLES.WarehouseKeeper]}>
            <Button type="primary" icon={<PlusOutlined />} onClick={() => openForm(null)}>
              {MESSAGES.common.create}
            </Button>
          </Can>
          <Can roles={[ROLES.Admin, ROLES.Manager]}>
            <Button
              type="primary"
              icon={<PlusOutlined />}
              onClick={() => setPurchaseFormOpen(true)}
            >
              {LABELS.createStockPurchase}
            </Button>
          </Can>
        </>
      }
    >
      <TableToolbar
        filters={
          <>
            <DebouncedSearch
              allowClear
              placeholder={MESSAGES.common.search}
              onSearch={(keyword) => table.setFilters({ keyword: keyword || undefined })}
              style={{ width: 280 }}
            />
            <FilterSelect
              value={table.filters.status}
              placeholder={LABELS.status}
              options={STATUS_OPTIONS}
              onChange={(status?: string) => table.setFilters({ status })}
              style={{ width: 180 }}
            />
          </>
        }
      />
      <QueryError error={receipts.error} onRetry={() => void receipts.refetch()} />
      <DataTable
        rowKey="materialReceiptId"
        columns={columns}
        dataSource={receipts.data?.items}
        loading={receipts.isFetching}
        pagination={table.pagination(receipts.data?.totalItems)}
      />
      <ReceiptDetailModal
        receiptId={viewingId}
        onClose={() => setViewingId(undefined)}
        onEdit={openForm}
      />
      <ReceiptFormModal open={formOpen} receipt={editing} onClose={() => setFormOpen(false)} />
      <PurchaseOrderFormModal open={purchaseFormOpen} onClose={() => setPurchaseFormOpen(false)} />
    </Card>
  );
}
