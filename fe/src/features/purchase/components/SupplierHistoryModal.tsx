import { Modal, Table } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { DataTable } from '@/components/common/DataTable';
import { MODAL_WIDTH } from '@/components/common/modalSize';
import { QueryError } from '@/components/common/QueryError';
import { StatusTag } from '@/components/common/StatusTag';
import { useTableQuery } from '@/hooks/useTableQuery';
import { fill, formatDate, formatQty } from '@/utils/format';
import { GOODS_STATUS_LABEL, PAYMENT_STATUS_LABEL, SUPPLIER_HISTORY_TEXT as text } from '../constants';
import { useSupplierOrders } from '../hooks/usePurchase';
import type { Supplier, SupplierPurchaseLine, SupplierPurchaseOrder } from '../types';
import { OrderCodeLink } from '@/components/common/OrderCodeLink';

const lineColumns: ColumnsType<SupplierPurchaseLine> = [
  { title: text.material, render: (_, l) => `${l.materialCode} — ${l.materialName}` },
  { title: text.color, dataIndex: 'color', render: (v: string | null) => v ?? '—' },
  { title: text.unit, dataIndex: 'unit' },
  { title: text.orderedQty, dataIndex: 'orderedQty', align: 'right', render: formatQty },
  { title: text.receivedQty, dataIndex: 'receivedQty', align: 'right', render: formatQty },
  { title: text.notReplenishedQty, dataIndex: 'notReplenishedQty', align: 'right', render: formatQty },
];

const orderColumns: ColumnsType<SupplierPurchaseOrder> = [
  { title: text.poCode, dataIndex: 'poCode' },
  { title: text.orderCode, dataIndex: 'orderCode', render: (v: string | null, r) => <OrderCodeLink orderId={r.orderId} code={v} />,
  },
  {
    title: text.orderDate,
    dataIndex: 'orderDate',
    render: (v: string | null) => (v ? formatDate(v) : '—'),
  },
  {
    title: text.goodsStatus,
    dataIndex: 'goodsStatus',
    render: (v: string) => <StatusTag status={v} labels={GOODS_STATUS_LABEL} />,
  },
  {
    title: text.paymentStatus,
    dataIndex: 'paymentStatus',
    render: (v: string) => <StatusTag status={v} labels={PAYMENT_STATUS_LABEL} />,
  },
];

type SupplierHistoryModalProps = {
  supplier: Supplier;
  onClose: () => void;
};

/** DEV-ALL-227: nhà cung cấp đã cung cấp NVL gì và trạng thái các đơn mua. Mở dòng để xem NVL. */
export function SupplierHistoryModal({ supplier, onClose }: SupplierHistoryModalProps) {
  const table = useTableQuery<Record<string, never>>({});
  const orders = useSupplierOrders(supplier.supplierId, table.params);

  return (
    <Modal
      open
      width={MODAL_WIDTH.xl}
      title={fill(text.title, supplier.supplierName)}
      footer={null}
      onCancel={onClose}
      destroyOnHidden
    >
      <QueryError error={orders.error} onRetry={() => void orders.refetch()} />
      <DataTable<SupplierPurchaseOrder>
        rowKey="purchaseOrderId"
        columns={orderColumns}
        dataSource={orders.data?.items ?? []}
        loading={orders.isFetching}
        pagination={table.pagination(orders.data?.totalItems)}
        locale={{ emptyText: text.empty }}
        expandable={{
          expandedRowRender: (order) => (
            <Table<SupplierPurchaseLine>
              rowKey="purchaseOrderLineId"
              size="small"
              columns={lineColumns}
              dataSource={order.lines}
              pagination={false}
            />
          ),
        }}
      />
    </Modal>
  );
}
