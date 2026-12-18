import { CopyOutlined, DeleteOutlined } from '@ant-design/icons';
import { Space, type TableColumnsType } from 'antd';
import { IconAction } from '@/components/common/IconAction';
import { MESSAGES } from '@/constants/messages';
import { formatQty } from '@/utils/format';
import { EditedCell } from '@/components/common/EditedCell';
import { QtyInput } from '@/components/common/QtyInput';
import { ColorAutoComplete } from './ColorAutoComplete';
import {
  copyGridRow,
  rowTotal,
  type GridRow,
  type ImportBaseline,
  type ProductBlock,
} from '../utils/orderGrid';
import {
  colorErrorKey,
  MAX_ORDER_QTY,
  qtyErrorKey,
  type BlockErrors,
} from '../utils/orderValidation';

export const rowHasOldLine = (row: GridRow): boolean =>
  Object.values(row.cells).some((c) => c.orderLineId !== null);
const sizeHasOldLine = (block: ProductBlock, size: string): boolean =>
  block.rows.some(
    (r) => r.cells[size]?.orderLineId !== undefined && r.cells[size]?.orderLineId !== null,
  );

type BlockGridColumnsOptions = {
  block: ProductBlock;
  /** Đơn không còn ở trạng thái Mới: dòng / size cũ không xóa được, không đổi màu. */
  locked: boolean;
  errors: BlockErrors;
  /** Giá trị gốc từ file Excel đã Áp dụng (theo khóa dòng màu): ô sửa tay khác gốc được đánh dấu tím, như trong popup nhập. */
  imported?: ImportBaseline;
  /** DEV-ALL-228: trần số lượng mỗi size do Admin đặt. */
  qtyLimit?: number;
  setRow: (index: number, patch: Partial<GridRow>) => void;
  setQty: (index: number, size: string, qty: number | null) => void;
  removeSize: (size: string) => void;
  onChange: (block: ProductBlock) => void;
};

/** Cột lưới màu (hàng) × size (cột) của một khối mã hàng: màu, số lượng từng size, tổng, xóa / sao chép dòng. */
export const blockGridColumns = ({
  block,
  locked,
  errors,
  imported,
  qtyLimit,
  setRow,
  setQty,
  removeSize,
  onChange,
}: BlockGridColumnsOptions): TableColumnsType<GridRow> => [
  {
    title: MESSAGES.orders.color,
    width: 160,
    render: (_: unknown, row, index) => {
      const input = (
        <ColorAutoComplete
          size="small"
          status={errors[colorErrorKey(row.key)] ? 'error' : undefined}
          value={row.color}
          disabled={locked && rowHasOldLine(row)}
          extraColors={block.rows.map((r) => r.color)}
          productId={block.productId}
          onChange={(color) => setRow(index, { color })}
        />
      );
      const base = imported?.[row.key];
      return base ? (
        <EditedCell
          edited={row.color.trim() !== base.color.trim()}
          original={base.color || MESSAGES.common.editedCell.empty}
        >
          {input}
        </EditedCell>
      ) : (
        input
      );
    },
  },
  ...block.sizes.map((size) => ({
    title: (
      <Space size={4}>
        {size}
        {!(locked && sizeHasOldLine(block, size)) && (
          <IconAction
            title={`Xóa size ${size}`}
            icon={<DeleteOutlined />}
            onClick={() => removeSize(size)}
          />
        )}
      </Space>
    ),
    width: 90,
    render: (_: unknown, row: GridRow, index: number) => {
      const cell = row.cells[size];
      const input = (
        <QtyInput
          size="small"
          max={MAX_ORDER_QTY}
          limit={qtyLimit}
          status={errors[qtyErrorKey(row.key, size)] ? 'error' : undefined}
          controls={false}
          style={{ width: '100%' }}
          value={cell?.qty ?? null}
          onChange={(v) => setQty(index, size, v)}
        />
      );
      const base = imported?.[row.key]?.qty[size];
      return base === undefined ? (
        input
      ) : (
        <EditedCell edited={(cell?.qty ?? 0) !== base} original={String(base)}>
          {input}
        </EditedCell>
      );
    },
  })),
  {
    title: MESSAGES.orders.totalQty,
    width: 90,
    align: 'right',
    render: (_: unknown, row) => formatQty(rowTotal(block, row)),
  },
  {
    title: '',
    width: 72,
    render: (_: unknown, row, index) => (
      <Space size={0}>
        {!(locked && rowHasOldLine(row)) && (
          <IconAction
            danger
            title={MESSAGES.common.delete}
            icon={<DeleteOutlined />}
            onClick={() => onChange({ ...block, rows: block.rows.filter((_r, i) => i !== index) })}
          />
        )}
        <IconAction
          title={MESSAGES.common.copy}
          icon={<CopyOutlined />}
          onClick={() => {
            const rows = [...block.rows];
            rows.splice(index + 1, 0, copyGridRow(row));
            onChange({ ...block, rows });
          }}
        />
      </Space>
    ),
  },
];
