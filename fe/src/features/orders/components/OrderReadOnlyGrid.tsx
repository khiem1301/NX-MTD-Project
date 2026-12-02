import { Card, Space, Tag } from 'antd';
import { DataTable } from '@/components/common/DataTable';
import { MESSAGES } from '@/constants/messages';
import { formatCurrency, formatQty } from '@/utils/format';
import { blockTotal, fromLines, rowDelivered, rowTotal } from '../utils/orderGrid';
import type { OrderDisplayLine, OrderProductOperation, OrderProductOperationState } from '../types';
import { BlockSummaryRow } from './BlockSummaryRow';

const OPERATION_STATE_COLOR: Record<OrderProductOperationState, string> = {
  None: 'red',
  Unapproved: 'orange',
  Approved: 'green',
};

type OrderReadOnlyGridProps = {
  lines: OrderDisplayLine[];
  /** DEV-ALL-220: trạng thái công đoạn và đơn giá của từng mã hàng, hiện cạnh mã hàng. */
  productOperations?: OrderProductOperation[];
};

/** Lưới số lượng của đơn (màu × size) theo từng mã hàng, chỉ đọc; có tổng theo màu và theo size. Dòng không có giá (Quản đốc) thì không hiện tiền. */
export function OrderReadOnlyGrid({ lines, productOperations = [] }: OrderReadOnlyGridProps) {
  return (
    <>
      {fromLines(lines).map((block) => {
        const first = lines.find((l) => l.productId === block.productId);
        const total = blockTotal(block);
        const state = productOperations.find((p) => p.productId === block.productId)?.state;
        return (
          <Card
            key={block.key}
            size="small"
            style={{ marginBottom: 12 }}
            title={
              <Space size={8}>
                {first?.productCode ?? ''}
                {state && (
                  <Tag color={OPERATION_STATE_COLOR[state]}>
                    {MESSAGES.orders.operationState[state]}
                  </Tag>
                )}
              </Space>
            }
            extra={
              block.cmtUnitPrice !== null &&
              `${MESSAGES.orders.unitPrice}: ${formatCurrency(block.cmtUnitPrice)} · ${MESSAGES.orders.totalAmount}: ${formatCurrency(total * block.cmtUnitPrice)}`
            }
          >
            <DataTable
              rowKey="key"
              pagination={false}
              dataSource={block.rows}
              columns={[
                { title: MESSAGES.orders.color, dataIndex: 'color' },
                ...block.sizes.map((size) => ({
                  title: size,
                  align: 'right' as const,
                  render: (_: unknown, row: (typeof block.rows)[number]) =>
                    formatQty(row.cells[size]?.qty ?? null),
                })),
                {
                  title: MESSAGES.orders.totalQty,
                  align: 'right' as const,
                  render: (_: unknown, row: (typeof block.rows)[number]) =>
                    formatQty(rowTotal(block, row)),
                },
                {
                  title: MESSAGES.orders.deliveredQty,
                  align: 'right' as const,
                  render: (_: unknown, row: (typeof block.rows)[number]) =>
                    formatQty(rowDelivered(block, row)),
                },
                {
                  title: MESSAGES.orders.remainingToDeliver,
                  align: 'right' as const,
                  render: (_: unknown, row: (typeof block.rows)[number]) =>
                    formatQty(Math.max(rowTotal(block, row) - rowDelivered(block, row), 0)),
                },
              ]}
              summary={() =>
                block.rows.length > 1 ? <BlockSummaryRow block={block} /> : undefined
              }
            />
          </Card>
        );
      })}
    </>
  );
}
