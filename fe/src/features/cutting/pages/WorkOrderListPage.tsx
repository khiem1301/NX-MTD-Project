import { IconAction } from '@/components/common/IconAction';
import { useState } from 'react';
import { PlusOutlined, EyeOutlined } from '@ant-design/icons';
import { Button, Card, Space, type TableColumnsType } from 'antd';
import { Can } from '@/components/guards/Can';
import { QueryError } from '@/components/common/QueryError';
import { StatusTag } from '@/components/common/StatusTag';
import { MESSAGES } from '@/constants/messages';
import { ROLES } from '@/constants/roles';
import { useFromRequest } from '@/hooks/useFromRequest';
import { useTableQuery } from '@/hooks/useTableQuery';
import type { WorkOrderListItem } from '@/types/workOrder';
import { formatDate } from '@/utils/format';
import { WorkOrderDetailModal } from '../components/WorkOrderDetailModal';
import { ReplacementWorkOrderModal } from '../components/ReplacementWorkOrderModal';
import { WorkOrderFormModal } from '../components/WorkOrderFormModal';
import { LABELS, WORK_ORDER_STATUS_LABEL } from '../constants';
import { useWorkOrders } from '../hooks/useCutting';
import type { WorkOrder } from '../types';
import { DebouncedSearch } from '@/components/common/DebouncedSearch';
import { FilterSelect } from '@/components/common/FilterSelect';
import { DataTable } from '@/components/common/DataTable';
import { TableToolbar } from '@/components/common/TableToolbar';
import { OrderCodeLink } from '@/components/common/OrderCodeLink';

type Filters = { keyword?: string; status?: string };

const STATUS_OPTIONS = Object.entries(WORK_ORDER_STATUS_LABEL).map(([value, l]) => ({
  value,
  label: l.text,
}));

/** UC19 (tổ cắt): Quản đốc lập lệnh cắt; Thủ kho và tổ cắt xem để cấp vải / cắt. */
export function WorkOrderListPage() {
  const table = useTableQuery<Filters>({});
  const workOrders = useWorkOrders(table.params);
  const [viewingId, setViewingId] = useState<number>();
  const [editing, setEditing] = useState<WorkOrder | null>(null);
  const [formOpen, setFormOpen] = useState(false);
  const { requestId: presetRequestId } = useFromRequest();
  const [replacementOpen, setReplacementOpen] = useState(presetRequestId !== null);

  const openForm = (workOrder: WorkOrder | null) => {
    setViewingId(undefined);
    setEditing(workOrder);
    setFormOpen(true);
  };

  const columns: TableColumnsType<WorkOrderListItem> = [
    {
      title: LABELS.workOrderCode,
      dataIndex: 'workOrderCode',
    },
    {
      title: LABELS.order,
      dataIndex: 'orderCode',
      render: (v: string, r) => <OrderCodeLink orderId={r.orderId} code={v} />,
    },
    { title: LABELS.product, dataIndex: 'productCode' },
    { title: LABELS.cuttingTeam, dataIndex: 'cuttingTeamCode' },
    { title: LABELS.totalPlannedQty, dataIndex: 'totalPlannedQty', align: 'right' },
    { title: LABELS.dueDate, dataIndex: 'dueDate', render: formatDate },
    {
      title: LABELS.status,
      dataIndex: 'status',
      render: (v: string) => <StatusTag status={v} labels={WORK_ORDER_STATUS_LABEL} />,
    },
    {
      title: MESSAGES.common.actions,
      key: 'action',
      render: (_, w) => (
        <IconAction
          title={MESSAGES.common.view}
          icon={<EyeOutlined />}
          onClick={() => setViewingId(w.workOrderId)}
        />
      ),
    },
  ];

  return (
    <Card
      title={LABELS.workOrdersTitle}
      extra={
        <Can roles={[ROLES.Admin, ROLES.Manager]}>
          <Space>
            <Button onClick={() => setReplacementOpen(true)}>{LABELS.createReplacement}</Button>
            <Button type="primary" icon={<PlusOutlined />} onClick={() => openForm(null)}>
              {MESSAGES.common.create}
            </Button>
          </Space>
        </Can>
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
              style={{ width: 160 }}
            />
          </>
        }
      />
      <QueryError error={workOrders.error} onRetry={() => void workOrders.refetch()} />
      <DataTable
        rowKey="workOrderId"
        columns={columns}
        dataSource={workOrders.data?.items}
        loading={workOrders.isFetching}
        pagination={table.pagination(workOrders.data?.totalItems)}
      />
      <WorkOrderDetailModal
        workOrderId={viewingId}
        onClose={() => setViewingId(undefined)}
        onEdit={openForm}
      />
      <ReplacementWorkOrderModal
        open={replacementOpen}
        presetRequestId={presetRequestId}
        onClose={() => setReplacementOpen(false)}
      />
      <WorkOrderFormModal open={formOpen} workOrder={editing} onClose={() => setFormOpen(false)} />
    </Card>
  );
}
