import { Form, Input, Typography, type TablePaginationConfig } from 'antd';
import { DataTable } from '@/components/common/DataTable';
import { QtyInput } from '@/components/common/QtyInput';
import { MATERIAL_QTY_DECIMALS, MAX_MATERIAL_QTY } from '@/constants/quantity';
import type { StockBalance } from '@/types/stock';
import { formatQty } from '@/utils/format';
import { ST_LABELS } from '../constants';
import { targetKey } from '../utils/stocktakeLines';

type StocktakeCountTableProps = {
  isMaterial: boolean;
  balances: StockBalance[] | undefined;
  loading: boolean;
  pagination: TablePaginationConfig;
};

const rowName = (b: StockBalance) =>
  b.materialId !== null
    ? `${b.materialCode} ${b.materialName}${b.materialColor ? ` - ${b.materialColor}` : ''}`
    : `${b.orderCode} · ${b.productCode} ${b.color}-${b.sizeCode}${b.componentName ? ` · ${b.componentName}` : ''}`;

/**
 * Bảng nhập số đếm của phiếu kiểm kê, nằm trong Form của phiếu (trường counted / notes theo từng hàng hóa). Số đếm
 * không âm, tối đa 100.000.000; kho NVL tối đa 3 số lẻ, kho BTP / thành phẩm đếm theo cái nên là số nguyên.
 */
export function StocktakeCountTable({
  isMaterial,
  balances,
  loading,
  pagination,
}: StocktakeCountTableProps) {
  return (
    <DataTable<StockBalance>
      rowKey={targetKey}
      size="small"
      loading={loading}
      dataSource={balances}
      pagination={pagination}
      scroll={{ y: 360 }}
      locale={{ emptyText: ST_LABELS.noRows }}
      columns={[
        { title: ST_LABELS.item, key: 'item', render: (_, b) => rowName(b) },
        {
          title: ST_LABELS.unit,
          dataIndex: 'unit',
          width: 80,
          render: (v: string | null) => v ?? 'cái',
        },
        {
          title: ST_LABELS.bookQty,
          dataIndex: 'onHandQty',
          width: 110,
          align: 'right',
          render: formatQty,
        },
        {
          title: ST_LABELS.countedQty,
          key: 'counted',
          width: 160,
          render: (_, b) => (
            <Form.Item name={['counted', targetKey(b)]} noStyle>
              <QtyInput
                max={MAX_MATERIAL_QTY}
                decimals={isMaterial ? MATERIAL_QTY_DECIMALS : 0}
                style={{ width: '100%' }}
              />
            </Form.Item>
          ),
        },
        {
          title: ST_LABELS.differenceQty,
          key: 'difference',
          width: 110,
          align: 'right',
          render: (_, b) => (
            <Form.Item noStyle shouldUpdate>
              {({ getFieldValue }) => {
                const counted = getFieldValue(['counted', targetKey(b)]) as
                  number | null | undefined;
                if (counted === undefined || counted === null)
                  return <Typography.Text type="secondary">—</Typography.Text>;
                const diff = Math.round((counted - b.onHandQty) * 1000) / 1000;
                return (
                  <Typography.Text
                    type={diff === 0 ? 'secondary' : diff > 0 ? 'success' : 'danger'}
                  >
                    {diff > 0 ? '+' : ''}
                    {formatQty(diff)}
                  </Typography.Text>
                );
              }}
            </Form.Item>
          ),
        },
        {
          title: ST_LABELS.diffReason,
          key: 'note',
          width: 220,
          render: (_, b) => (
            <Form.Item
              name={['notes', targetKey(b)]}
              style={{ marginBottom: 0 }}
              dependencies={[['counted', targetKey(b)]]}
              rules={[
                ({ getFieldValue }) => ({
                  validator: async (_rule, note?: string) => {
                    const counted = getFieldValue(['counted', targetKey(b)]) as
                      number | null | undefined;
                    const differs =
                      counted !== undefined && counted !== null && counted !== b.onHandQty;
                    if (differs && !note?.trim()) throw new Error(ST_LABELS.diffReasonRequired);
                  },
                }),
              ]}
            >
              <Input maxLength={300} placeholder={ST_LABELS.diffReason} />
            </Form.Item>
          ),
        },
      ]}
    />
  );
}
