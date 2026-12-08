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
import { fill, formatDateTime } from '@/utils/format';
import { FgHandoverAllModal } from '../components/FgHandoverAllModal';
import { FgHandoverModal } from '../components/FgHandoverModal';
import { FG_LABELS, FG_STATUS_LABEL } from '../constants';
import { useFgHandovers } from '../hooks/useFgHandover';
import type { FgHandoverListItem } from '../types';
import { DebouncedSearch } from '@/components/common/DebouncedSearch';
import { FilterSelect } from '@/components/common/FilterSelect';
import { DataTable } from '@/components/common/DataTable';
import { TableToolbar } from '@/components/common/TableToolbar';
import { OrderCodeLink } from '@/components/common/OrderCodeLink';

type Filters = { keyword?: string; status?: string };

const STATUS_OPTIONS = Object.entries(FG_STATUS_LABEL).map(([value, l]) => ({
  value,
  label: l.text,
}));

/** UC44: QA/QC bàn giao thành phẩm (số QC đạt) vào kho; Thủ kho đếm và nhận vào kho thành phẩm. */
export function FgHandoverPage() {
  const table = useTableQuery<Filters>({});
  const handovers = useFgHandovers(table.params);
  const [viewingId, setViewingId, closeViewing] = useViewingId();
  const [createOpen, setCreateOpen] = useState(false);

  const columns: TableColumnsType<FgHandoverListItem> = [
    {
      title: FG_LABELS.code,
      dataIndex: 'handoverCode',
    },
    {
      title: FG_LABELS.order,
      dataIndex: 'orderCode',
      render: (v: string, r) => <OrderCodeLink orderId={r.orderId} code={v} />,
    },
    { title: FG_LABELS.product, dataIndex: 'productCode' },
    { title: FG_LABELS.inspector, dataIndex: 'inspectorName' },
    { title: FG_LABELS.totalHandedQty, dataIndex: 'totalHandedQty', align: 'right' },
    { title: FG_LABELS.handedAt, dataIndex: 'handedAt', render: formatDateTime },
    {
      title: FG_LABELS.status,
      dataIndex: 'status',
      render: (v: string, h) => (
        <StatusTag
          status={v}
          labels={FG_STATUS_LABEL}
          title={
            h.confirmedByName
              ? fill(
                  MESSAGES.common.confirmedByAt,
                  h.confirmedByName,
                  formatDateTime(h.confirmedAt),
                )
              : undefined
          }
        />
      ),
    },
    {
      title: MESSAGES.common.actions,
      key: 'action',
      render: (_, h) => (
        <IconAction
          title={MESSAGES.common.view}
          icon={<EyeOutlined />}
          onClick={() => setViewingId(h.fgHandoverId)}
        />
      ),
    },
  ];

  return (
    <Card
      title={FG_LABELS.title}
      extra={
        <Can roles={[ROLES.QaQc]}>
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreateOpen(true)}>
            {FG_LABELS.create}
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
              placeholder={FG_LABELS.status}
              options={STATUS_OPTIONS}
              onChange={(status?: string) => table.setFilters({ status })}
              style={{ width: 170 }}
            />
          </>
        }
      />
      <QueryError error={handovers.error} onRetry={() => void handovers.refetch()} />
      <DataTable
        rowKey="fgHandoverId"
        columns={columns}
        dataSource={handovers.data?.items}
        loading={handovers.isFetching}
        pagination={table.pagination(handovers.data?.totalItems)}
      />
      <FgHandoverModal handoverId={viewingId} onClose={closeViewing} />
      <FgHandoverAllModal open={createOpen} onClose={() => setCreateOpen(false)} />
    </Card>
  );
}
