import { IconAction } from '@/components/common/IconAction';
import { useState } from 'react';
import { useViewingId } from '@/hooks/useQueryId';
import { PlusOutlined, EyeOutlined } from '@ant-design/icons';
import { Button, Card, type TableColumnsType } from 'antd';
import { Can } from '@/components/guards/Can';
import { QueryError } from '@/components/common/QueryError';
import { StatusTag } from '@/components/common/StatusTag';
import { MESSAGES } from '@/constants/messages';
import { ROLES } from '@/constants/roles';
import { useTableQuery } from '@/hooks/useTableQuery';
import { fill, formatDateTime, formatQty } from '@/utils/format';
import { ReturnCreateModal } from '../components/ReturnCreateModal';
import { ReturnModal } from '../components/ReturnModal';
import { RETURN_KIND_LABEL, RETURN_LABELS, RETURN_STATUS_LABEL } from '../constants';
import { useMaterialReturns } from '../hooks/useMaterialReturn';
import type { MaterialReturnListItem } from '../types';
import { DebouncedSearch } from '@/components/common/DebouncedSearch';
import { FilterSelect } from '@/components/common/FilterSelect';
import { DataTable } from '@/components/common/DataTable';
import { TableToolbar } from '@/components/common/TableToolbar';
import { OrderCodeLink } from '@/components/common/OrderCodeLink';

type Filters = { keyword?: string; status?: string };

const STATUS_OPTIONS = Object.entries(RETURN_STATUS_LABEL).map(([value, l]) => ({
  value,
  label: l.text,
}));

/** UC42: tổ cắt, tổ may trả NVL / phế phẩm / BTP về kho; Thủ kho đếm và nhận vào kho. */
export function MaterialReturnPage() {
  const table = useTableQuery<Filters>({});
  const returns = useMaterialReturns(table.params);
  const [viewingId, setViewingId, closeViewing] = useViewingId();
  const [createOpen, setCreateOpen] = useState(false);

  const columns: TableColumnsType<MaterialReturnListItem> = [
    {
      title: RETURN_LABELS.code,
      dataIndex: 'returnCode',
    },
    {
      title: RETURN_LABELS.kind,
      dataIndex: 'warehouseType',
      render: (v: string) => RETURN_KIND_LABEL[v],
    },
    { title: RETURN_LABELS.team, dataIndex: 'teamCode' },
    {
      title: RETURN_LABELS.order,
      key: 'order',
      render: (_, r) => <OrderCodeLink orderId={r.orderId} code={r.orderCode} />,
    },
    {
      title: RETURN_LABELS.workOrder,
      key: 'workOrder',
      render: (_, r) => r.workOrderCode ?? '—',
    },
    {
      title: RETURN_LABELS.totalQty,
      dataIndex: 'totalReturnedQty',
      align: 'right',
      render: formatQty,
    },
    { title: RETURN_LABELS.createdAt, dataIndex: 'createdAt', render: formatDateTime },
    {
      title: RETURN_LABELS.status,
      dataIndex: 'status',
      render: (v: string, r) => (
        <StatusTag
          status={v}
          labels={RETURN_STATUS_LABEL}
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
          onClick={() => setViewingId(r.materialReturnId)}
        />
      ),
    },
  ];

  return (
    <Card
      title={RETURN_LABELS.title}
      extra={
        <Can roles={[ROLES.TeamLeader, ROLES.TeamDeputy]}>
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreateOpen(true)}>
            {RETURN_LABELS.create}
          </Button>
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
              placeholder={RETURN_LABELS.status}
              options={STATUS_OPTIONS}
              onChange={(status?: string) => table.setFilters({ status })}
              style={{ width: 170 }}
            />
          </>
        }
      />
      <QueryError error={returns.error} onRetry={() => void returns.refetch()} />
      <DataTable
        rowKey="materialReturnId"
        columns={columns}
        dataSource={returns.data?.items}
        loading={returns.isFetching}
        pagination={table.pagination(returns.data?.totalItems)}
      />
      <ReturnModal returnId={viewingId} onClose={closeViewing} />
      <ReturnCreateModal open={createOpen} onClose={() => setCreateOpen(false)} />
    </Card>
  );
}
