import { Alert, Flex, Progress, Tag, Typography } from 'antd';
import { fill, formatQty } from '@/utils/format';
import { PM_LABELS } from '../constants';
import type { OperationProgress } from '../types';

type BtpHandoutProgressProps = {
  /** Mọi công đoạn may của dòng đơn đang chọn, kèm số BTP còn giao được. */
  operations: OperationProgress[];
  isToday: boolean;
};

/**
 * Tiến độ giao BTP của dòng đơn cho công nhân: bao nhiêu công đoạn đã giao hết số BTP tổ nhận, công đoạn nào còn.
 * Số đang chờ công nhân xác nhận tính là đã giao (BE trừ sẵn trong unallocatedQty).
 */
export function BtpHandoutProgress({ operations, isToday }: BtpHandoutProgressProps) {
  const required = operations.reduce((sum, o) => sum + o.requiredQty, 0);
  if (required <= 0) return <Alert type="info" showIcon message={PM_LABELS.btpNone} />;

  const remaining = operations.filter((o) => o.unallocatedQty > 0);
  const left = remaining.reduce((sum, o) => sum + o.unallocatedQty, 0);
  const total = operations.length;
  const done = total - remaining.length;
  const isDone = remaining.length === 0;

  return (
    <div data-testid="btp-handout-progress">
      <Typography.Text type={isDone ? 'success' : 'warning'} strong>
        {isDone ? fill(PM_LABELS.btpDone, total) : fill(PM_LABELS.btpProgress, done, total)}
      </Typography.Text>
      {!isToday && <Typography.Text type="secondary"> {PM_LABELS.btpAsOfNow}</Typography.Text>}
      <Progress
        percent={Math.floor(((required - left) / required) * 100)}
        status={isDone ? 'success' : 'active'}
      />
      {!isDone && (
        <Flex wrap gap={4} align="center">
          <Typography.Text type="secondary">{PM_LABELS.btpRemaining}</Typography.Text>
          {remaining.map((o) => (
            <Tag key={o.operationId} color="warning" title={o.operationName}>
              {fill(PM_LABELS.btpRemainingItem, o.operationCode, formatQty(o.unallocatedQty))}
            </Tag>
          ))}
        </Flex>
      )}
    </div>
  );
}
