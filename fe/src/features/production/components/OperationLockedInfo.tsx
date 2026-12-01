import { Descriptions, Typography } from 'antd';
import { formatQty } from '@/utils/format';
import { PRODUCTION_TEXT } from '../constants';
import type { Operation } from '../types';

const text = PRODUCTION_TEXT.operations.form;

/** DEV-ALL-216: mã, thứ tự, bậc, thời gian chuẩn của công đoạn đã có chỉ xem; đổi bằng nhập Excel. */
export function OperationLockedInfo({ operation }: { operation: Operation }) {
  return (
    <div style={{ marginBottom: 16 }}>
      <Descriptions size="small" column={{ xs: 2, sm: 4 }} layout="vertical" bordered>
        <Descriptions.Item label={text.code}>{operation.operationCode}</Descriptions.Item>
        <Descriptions.Item label={text.sequence}>{operation.stationSequence}</Descriptions.Item>
        <Descriptions.Item label={text.skill}>{operation.skillLevel ?? '—'}</Descriptions.Item>
        <Descriptions.Item label={text.standardTime}>
          {operation.standardTimeSec === null ? '—' : formatQty(operation.standardTimeSec)}
        </Descriptions.Item>
      </Descriptions>
      <Typography.Text type="secondary">{text.lockedHint}</Typography.Text>
    </div>
  );
}
