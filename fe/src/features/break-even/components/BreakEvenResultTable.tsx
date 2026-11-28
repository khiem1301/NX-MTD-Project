import { useState } from 'react';
import { Button, Space, Switch, Tag, Tooltip, Typography, type TableColumnsType } from 'antd';
import { DownloadOutlined } from '@ant-design/icons';
import { DataTable } from '@/components/common/DataTable';
import { formatCurrency, formatDateTime, formatQty } from '@/utils/format';
import { BREAK_EVEN_TEXT, RISK_LABEL } from '../constants';
import { useExportBreakEven } from '../hooks/useBreakEven';
import type { BreakEvenFilter, BreakEvenRow } from '../types';
import { BreakEvenDetailModal } from './BreakEvenDetailModal';

const T = BREAK_EVEN_TEXT.table;
const EMPTY = '—';

const surplus = (v: number) => (
  <Typography.Text type={v < 0 ? 'danger' : 'success'}>{formatCurrency(v)}</Typography.Text>
);

/** Nhãn rủi ro: có lỗ hay không (lời giải thích MSG26 hiện khi rê chuột). */
const riskTag = (r: BreakEvenRow) =>
  r.result.isAtRisk ? (
    <Tooltip title={r.result.atRiskWarning || undefined}>
      <Tag color={RISK_LABEL.atRisk.color}>{RISK_LABEL.atRisk.text}</Tag>
    </Tooltip>
  ) : (
    <Tag color={RISK_LABEL.safe.color}>{RISK_LABEL.safe.text}</Tag>
  );

/** Kết quả hòa vốn: mỗi mã hàng một dòng (định phí chia theo sản lượng); bấm dòng mở chi tiết. */
export function BreakEvenResultTable({
  rows,
  filter,
  onFilterChange,
}: {
  rows: BreakEvenRow[];
  filter: BreakEvenFilter;
  onFilterChange: (filter: BreakEvenFilter) => void;
}) {
  const exportExcel = useExportBreakEven();
  const [viewing, setViewing] = useState<BreakEvenRow | null>(null);
  const columns: TableColumnsType<BreakEvenRow> = [
    ...(filter.history
      ? [
          {
            title: T.calculatedAt,
            dataIndex: 'calculatedAt',
            render: (v: string) => formatDateTime(v),
          },
        ]
      : []),
    { title: T.product, dataIndex: 'productCode', fixed: 'left' },
    { title: T.finishedQty, dataIndex: 'finishedQty', align: 'right', render: formatQty },
    { title: T.cmtUnitPrice, dataIndex: 'cmtUnitPrice', align: 'right', render: formatCurrency },
    { title: T.revenue, dataIndex: 'revenue', align: 'right', render: formatCurrency },
    { title: T.variableCost, dataIndex: 'variableCost', align: 'right', render: formatCurrency },
    {
      title: T.allocatedFixedCost,
      key: 'fixed',
      align: 'right',
      render: (_, r) => formatCurrency(r.result.allocatedFixedCost),
    },
    {
      title: T.breakEvenQty,
      key: 'qty',
      align: 'right',
      render: (_, r) => (r.result.breakEvenQty === null ? EMPTY : formatQty(r.result.breakEvenQty)),
    },
    {
      title: T.percentReached,
      key: 'pct',
      align: 'right',
      render: (_, r) => (r.result.percentReached === null ? EMPTY : `${r.result.percentReached}%`),
    },
    {
      title: T.surplusValue,
      key: 'surplus',
      align: 'right',
      render: (_, r) => surplus(r.result.surplusValue),
    },
    { title: T.risk, key: 'risk', render: (_, r) => riskTag(r) },
  ];

  return (
    <Space direction="vertical" size={12} style={{ width: '100%' }}>
      <Space style={{ width: '100%', justifyContent: 'space-between' }} wrap>
        <Space>
          <Switch
            checked={filter.history ?? false}
            onChange={(history) => onFilterChange({ ...filter, history })}
          />
          <Typography.Text>{BREAK_EVEN_TEXT.viewHistory}</Typography.Text>
        </Space>
        <Button
          icon={<DownloadOutlined />}
          loading={exportExcel.isPending}
          onClick={() => exportExcel.mutate(filter)}
        >
          {BREAK_EVEN_TEXT.export}
        </Button>
      </Space>
      <DataTable<BreakEvenRow>
        rowKey="key"
        size="small"
        bordered
        columns={columns}
        dataSource={rows}
        pagination={false}
        scroll={{ x: 'max-content' }}
        onRow={(r) => ({ onClick: () => setViewing(r), style: { cursor: 'pointer' } })}
      />
      <BreakEvenDetailModal row={viewing} onClose={() => setViewing(null)} />
    </Space>
  );
}
