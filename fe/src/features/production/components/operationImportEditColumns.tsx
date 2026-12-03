import { Button, Input, InputNumber, Select, Typography } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { DeleteOutlined } from '@ant-design/icons';
import { ReasonHover } from '@/components/common/ReasonHover';
import { StatusTag } from '@/components/common/StatusTag';
import { MESSAGES } from '@/constants/messages';
import { formatCurrency, formatQty } from '@/utils/format';
import { PRODUCTION_TEXT } from '../constants';
import type { OperationImportPreview } from '../types';
import type { OperationDraftRow } from '../utils/operationImportDraft';

const text = PRODUCTION_TEXT.operations.import;

type Ctx = {
  /** Kết quả kiểm gần nhất (hành động, lỗi, đơn giá, ghi chú đổi của từng dòng, theo rowNumber). */
  data: OperationImportPreview;
  update: (rowNumber: number, patch: Partial<OperationDraftRow>) => void;
  remove: (rowNumber: number) => void;
  /** Chi tiết vải (PANEL) của mã hàng trong DB để chọn; chưa tải xong thì rỗng. */
  componentOptions: { value: string; label: string }[];
};

const textOf = (v: string | null | undefined) => v ?? '';
const orNull = (v: string) => (v.trim() === '' ? null : v);

/** DEV-ALL-179: cột sửa được của bảng công đoạn trên popup nhập Excel; kết quả kiểm lấy từ máy chủ theo rowNumber. */
export const operationImportEditColumns = ({
  data,
  update,
  remove,
  componentOptions,
}: Ctx): ColumnsType<OperationDraftRow> => {
  const statusOf = (rowNumber: number) => data.rows.find((r) => r.rowNumber === rowNumber);
  return [
    {
      title: text.columns.stt,
      key: 'stt',
      width: 72,
      render: (_, r) => (
        <InputNumber
          style={{ width: '100%' }}
          min={1}
          max={32767}
          precision={0}
          value={r.stt}
          onChange={(v) => update(r.rowNumber, { stt: v ?? 0 })}
        />
      ),
    },
    {
      title: text.columns.name,
      key: 'name',
      width: 220,
      render: (_, r) => (
        <Input
          value={textOf(r.name)}
          onChange={(e) => update(r.rowNumber, { name: e.target.value })}
        />
      ),
    },
    {
      title: text.columns.skill,
      key: 'skill',
      width: 72,
      render: (_, r) => (
        <InputNumber
          style={{ width: '100%' }}
          min={1}
          max={9}
          precision={0}
          value={r.skillLevel}
          onChange={(v) => update(r.rowNumber, { skillLevel: v })}
        />
      ),
    },
    {
      title: text.columns.time,
      key: 'time',
      width: 100,
      render: (_, r) => (
        <InputNumber
          style={{ width: '100%' }}
          min={0}
          precision={2}
          value={r.standardTimeSec}
          onChange={(v) => update(r.rowNumber, { standardTimeSec: v })}
        />
      ),
    },
    ...(data.hasGroupColumn
      ? [
          {
            title: text.columns.group,
            key: 'group',
            width: 150,
            render: (_: unknown, r: OperationDraftRow) => (
              <Input
                value={textOf(r.groupName)}
                onChange={(e) => update(r.rowNumber, { groupName: orNull(e.target.value) })}
              />
            ),
          },
        ]
      : []),
    ...(data.hasComponentColumn
      ? [
          {
            title: text.columns.components,
            key: 'components',
            width: 220,
            render: (_: unknown, r: OperationDraftRow) => (
              <Select
                mode="multiple"
                style={{ width: '100%' }}
                showSearch
                optionFilterProp="label"
                options={componentOptions}
                notFoundContent={text.noComponentOptions}
                placeholder={text.pickComponents}
                value={r.componentNames ?? []}
                onChange={(names: string[]) =>
                  update(r.rowNumber, { componentNames: names.length > 0 ? names : null })
                }
              />
            ),
          },
        ]
      : []),
    {
      title: text.columns.convertedTime,
      key: 'convertedTime',
      width: 80,
      align: 'right',
      render: (_, r) => {
        const value = statusOf(r.rowNumber)?.convertedTime;
        return value === null || value === undefined ? '—' : formatQty(value);
      },
    },
    // DEV-ALL-213: đơn giá do máy chủ chia từ giá tổng nên chỉ xem.
    {
      title: text.columns.rate,
      key: 'rate',
      width: 110,
      align: 'right',
      render: (_, r) => {
        const status = statusOf(r.rowNumber);
        const rate = status?.rate;
        if (status?.rateNote)
          return <Typography.Text type="secondary">{status.rateNote}</Typography.Text>;
        return rate === null || rate === undefined ? '—' : formatCurrency(rate);
      },
    },
    {
      title: text.columns.action,
      key: 'action',
      width: 130,
      fixed: 'right',
      render: (_, r) => {
        const status = statusOf(r.rowNumber);
        if (!status) return null;
        return (
          <ReasonHover
            reasons={[
              status.error && { text: status.error, type: 'danger' },
              status.warning && { text: status.warning, type: 'warning' },
              status.changeNote && { text: status.changeNote, type: 'secondary' },
            ]}
          >
            <StatusTag status={status.action} labels={text.action} />
          </ReasonHover>
        );
      },
    },
    {
      key: 'remove',
      width: 48,
      fixed: 'right',
      render: (_, r) => (
        <Button
          type="text"
          danger
          size="small"
          aria-label={MESSAGES.common.delete}
          icon={<DeleteOutlined />}
          onClick={() => remove(r.rowNumber)}
        />
      ),
    },
  ];
};
