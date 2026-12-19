import { SIZE_ORDER } from '@/constants/orderStatus';
import type { OrderDisplayLine, OrderLineInput } from '../types';

export type GridCell = { orderLineId: number | null; qty: number | null; deliveredQty?: number };
export type GridRow = { key: string; color: string; cells: Record<string, GridCell> };
export type ProductBlock = {
  key: string;
  productId: number | null;
  cmtUnitPrice: number | null;
  sizes: string[];
  rows: GridRow[];
};

/**
 * Giá trị gốc của một dòng màu lấy từ file Excel lúc Áp dụng (theo khóa dòng): màu và số lượng từng size do file ghi (size file không có
 * mà được điền 0 cũng tính). Form đơn so với đây để đánh dấu ô sửa tay khác với Excel (ngoài popup nhập).
 */
export type ImportedRow = { color: string; qty: Record<string, number> };
export type ImportBaseline = Record<string, ImportedRow>;

export const DEFAULT_SIZES = ['S', 'M', 'L', 'XL'];

export const sortSizes = (sizes: string[]): string[] => {
  const rank = (s: string) => {
    const i = (SIZE_ORDER as readonly string[]).indexOf(s);
    return i === -1 ? SIZE_ORDER.length : i;
  };
  return [...new Set(sizes)].sort((a, b) => rank(a) - rank(b) || a.localeCompare(b));
};

/** Gom dòng theo (mã hàng, đơn giá): cùng mã hàng nhưng khác giá thành 2 khối, không mất dữ liệu. Dòng không có giá (Quản đốc) gom theo mã hàng. */
export const fromLines = (lines: OrderDisplayLine[]): ProductBlock[] => {
  const blocks = new Map<string, ProductBlock>();
  for (const l of lines) {
    const blockKey = `${l.productId}|${l.cmtUnitPrice}`;
    let block = blocks.get(blockKey);
    if (!block) {
      block = {
        key: blockKey,
        productId: l.productId,
        cmtUnitPrice: l.cmtUnitPrice ?? null,
        sizes: [],
        rows: [],
      };
      blocks.set(blockKey, block);
    }
    block.sizes.push(l.sizeCode);
    let row = block.rows.find((r) => r.color.toLowerCase() === l.color.toLowerCase());
    if (!row) {
      row = { key: `${blockKey}|${l.color}`, color: l.color, cells: {} };
      block.rows.push(row);
    }
    row.cells[l.sizeCode] = {
      orderLineId: l.orderLineId,
      qty: l.orderedQty,
      deliveredQty: l.deliveredQty ?? 0,
    };
  }
  return [...blocks.values()].map((b) => ({ ...b, sizes: sortSizes(b.sizes) }));
};

/** Ô trống / 0 không tạo dòng. Dòng cũ có orderLineId giữ nguyên Id để BE biết là sửa. */
export const toLines = (blocks: ProductBlock[]): OrderLineInput[] =>
  blocks.flatMap((b) => {
    const productId = b.productId;
    if (productId === null) return [];
    return b.rows.flatMap((r) =>
      b.sizes.flatMap((size) => {
        const cell = r.cells[size];
        if (!cell || cell.qty === null || cell.qty <= 0) return [];
        return [
          {
            orderLineId: cell.orderLineId,
            productId,
            color: r.color.trim(),
            sizeCode: size,
            orderedQty: cell.qty,
            cmtUnitPrice: b.cmtUnitPrice ?? 0,
          },
        ];
      }),
    );
  });

export const rowTotal = (b: ProductBlock, r: GridRow): number =>
  b.sizes.reduce((s, size) => s + (r.cells[size]?.qty ?? 0), 0);

export const sizeTotal = (b: ProductBlock, size: string): number =>
  b.rows.reduce((s, r) => s + (r.cells[size]?.qty ?? 0), 0);

export const blockTotal = (b: ProductBlock): number =>
  b.rows.reduce((sum, r) => sum + rowTotal(b, r), 0);

export const blocksTotals = (blocks: ProductBlock[]): { qty: number; amount: number } =>
  blocks.reduce(
    (acc, b) => {
      const qty = blockTotal(b);
      return { qty: acc.qty + qty, amount: acc.amount + qty * (b.cmtUnitPrice ?? 0) };
    },
    { qty: 0, amount: 0 },
  );

let blockSeq = 0;
export const newBlock = (): ProductBlock => ({
  key: `new-${(blockSeq += 1)}`,
  productId: null,
  cmtUnitPrice: null,
  sizes: [...DEFAULT_SIZES],
  rows: [{ key: `new-row-${blockSeq}`, color: '', cells: {} }],
});

/** Sao chép dòng màu: giữ số lượng từng size, màu trống để đổi; ô mới không gắn orderLineId. */
export const copyGridRow = (row: GridRow): GridRow => {
  const cells: Record<string, GridCell> = {};
  for (const [size, cell] of Object.entries(row.cells)) {
    cells[size] = { orderLineId: null, qty: cell.qty };
  }
  return { key: `row-copy-${Date.now()}-${(blockSeq += 1)}`, color: '', cells };
};

/** Sao chép cả đơn sang form tạo mới: giữ màu / size / SL / giá, bỏ orderLineId. */
export const cloneBlocksForNewOrder = (lines: OrderDisplayLine[]): ProductBlock[] =>
  fromLines(lines).map((b) => ({
    ...b,
    key: `copy-block-${(blockSeq += 1)}`,
    rows: b.rows.map((r) => {
      const cells: Record<string, GridCell> = {};
      for (const [size, cell] of Object.entries(r.cells)) {
        cells[size] = { orderLineId: null, qty: cell.qty };
      }
      return { key: `copy-row-${(blockSeq += 1)}`, color: r.color, cells };
    }),
  }));

/** Số đã giao của một màu (cộng mọi size). */
export const rowDelivered = (b: ProductBlock, r: GridRow): number =>
  b.sizes.reduce((s, size) => s + (r.cells[size]?.deliveredQty ?? 0), 0);

/** Tổng số đã giao của mọi dòng đơn. */
export const linesDelivered = (lines: OrderDisplayLine[]): number =>
  lines.reduce((s, l) => s + (l.deliveredQty ?? 0), 0);
