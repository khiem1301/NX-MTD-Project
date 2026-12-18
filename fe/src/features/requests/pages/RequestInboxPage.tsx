import { Card, Space, Typography } from 'antd';
import { useSearchParams } from 'react-router-dom';
import { QueryError } from '@/components/common/QueryError';
import { MESSAGES } from '@/constants/messages';
import { useTableQuery } from '@/hooks/useTableQuery';
import { RequestDetailModal } from '../components/RequestDetailModal';
import { RequestFilters, type RequestFilterValue } from '../components/RequestFilters';
import { RequestTable } from '../components/RequestTable';
import { useRequestStatusCounts } from '../hooks/useRequestStatusCounts';
import { useRequestInbox } from '@/hooks/useRequests';
import { ROLES } from '@/constants/roles';
import { useAuthStore } from '@/store/authStore';

/**
 * UC08: đơn thuộc loại mình xử lý. Không chọn trạng thái = đang mở (BE mặc định).
 * Admin thấy mọi đơn; nút xử lý chỉ hiện ở đơn Admin được xử lý (đơn gửi Quản đốc).
 */
export function RequestInboxPage() {
  const isAdmin = useAuthStore((s) => s.user?.role === ROLES.Admin);
  const [, setSearchParams] = useSearchParams();
  const table = useTableQuery<RequestFilterValue>({});
  const requests = useRequestInbox(table.params);
  const counts = useRequestStatusCounts('inbox', table.filters);

  return (
    <Card title={MESSAGES.requests.inboxTitle}>
      <Space direction="vertical" style={{ width: '100%' }}>
        {isAdmin && (
          <Typography.Text type="secondary">{MESSAGES.requests.adminViewHint}</Typography.Text>
        )}
        <RequestFilters
          inbox
          adminHandledBy={isAdmin}
          value={table.filters}
          onChange={table.setFilters}
          counts={counts}
        />
        <QueryError error={requests.error} onRetry={() => void requests.refetch()} />
        <RequestTable
          data={requests.data}
          loading={requests.isFetching}
          pagination={table.pagination(requests.data?.totalItems)}
          showTeam
          onOpen={(id) => setSearchParams({ id: String(id) })}
        />
      </Space>
      <RequestDetailModal />
    </Card>
  );
}
