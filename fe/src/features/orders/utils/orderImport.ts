import type { ExcelEditSummary } from '@/components/common/excelEdits';
import type { OrderImportPreview, OrderImportRow } from '../types';
import {
  sortSizes,
  type GridCell,
  type GridRow,
  type ImportBaseline,
  type ProductBlock,
} from './orderGrid';

let importSeq = 0;
const nextKey = (prefix: string) => `${prefix}-${(importSeq += 1)}`;

/** Khối mới chưa chọn mã hàng và chưa gõ gì: bỏ đi khi nhập để form không còn khối trống thừa. */
const isBlankBlock = (b: ProductBlock) =>
  b.productId === null &&
  b.rows.every((r) => r.color.trim() === '' && Object.values(r.cells).every((c) => !c.qty));

const sameColor = (a: string, b: string) => a.trim().toLowerCase() === b.trim().toLowerCase();

/** Ghi số lượng của dòng file vào dòng màu (giữ orderLineId của ô đã có để BE biết là sửa). */
const applyRow = (row: GridRow, source: OrderImportRow): GridRow => {
  const cells: Record<string, GridCell> = { ...row.cells };
  for (const q of source.quantities) {
    cells[q.sizeCode] = { ...(cells[q.sizeCode] ?? { orderLineId: null }), qty: q.qty };
  }
  return { ...row, cells };
};

/** Size của dòng màu vừa nhập mà file không có số lượng: ghi 0 (không để trống). Ô đã có số lượng giữ nguyên. */
const fillZeroSizes = (row: GridRow, sizes: string[]): GridRow => {
  const cells: Record<string, GridCell> = { ...row.cells };
  for (const size of sizes) {
    const cell = cells[size];
    if (!cell || cell.qty === null) cells[size] = { ...(cell ?? { orderLineId: null }), qty: 0 };
  }
  return { ...row, cells };
};

const mergeIntoBlock = (
  block: ProductBlock,
  rows: OrderImportRow[],
  baseline: ImportBaseline,
): ProductBlock => {
  let gridRows = [...block.rows];
  const touched = new Set<string>();
  /** Số lượng file ghi cho từng dòng màu (dòng file sau đè dòng trước, như applyRow). */
  const fromFile = new Map<string, Record<string, number>>();
  const remember = (key: string, source: OrderImportRow) => {
    const qty = { ...fromFile.get(key) };
    for (const q of source.quantities) qty[q.sizeCode] = q.qty;
    fromFile.set(key, qty);
  };
  for (const source of rows) {
    const index = gridRows.findIndex((r) => sameColor(r.color, source.color));
    if (index >= 0) {
      gridRows[index] = applyRow(gridRows[index]!, source);
      touched.add(gridRows[index]!.key);
      remember(gridRows[index]!.key, source);
    } else {
      const added = applyRow(
        { key: nextKey('import-row'), color: source.color, cells: {} },
        source,
      );
      gridRows = [...gridRows, added];
      touched.add(added.key);
      remember(added.key, source);
    }
  }
  const sizes = sortSizes([
    ...block.sizes,
    ...rows.flatMap((r) => r.quantities.map((q) => q.sizeCode)),
  ]);
  return {
    ...block,
    cmtUnitPrice: rows[0]?.cmtUnitPrice ?? block.cmtUnitPrice,
    sizes,
    rows: gridRows.map((r) => {
      if (!touched.has(r.key)) return r;
      const filled = fillZeroSizes(r, sizes);
      baseline[r.key] = baselineOf(r, filled, sizes, fromFile.get(r.key) ?? {});
      return filled;
    }),
  };
};

/**
 * DEV-ALL-251: số chỗ trên form đơn đang khác file Excel đã Áp dụng — ô màu / số lượng sửa khác gốc, và dòng màu của file đã bị xóa khỏi
 * form. Khớp cách đánh dấu ô tím ở blockGridColumns (số lượng trống tính là 0). Không có file đã áp dụng thì không có gì để so.
 */
export const countImportEdits = (
  blocks: readonly ProductBlock[],
  baseline: ImportBaseline,
): ExcelEditSummary => {
  const rows = new Map(blocks.flatMap((b) => b.rows).map((r) => [r.key, r] as const));
  let edited = 0;
  let removed = 0;
  for (const [key, base] of Object.entries(baseline)) {
    const row = rows.get(key);
    if (!row) {
      removed += 1;
      continue;
    }
    if (row.color.trim() !== base.color.trim()) edited += 1;
    for (const [size, qty] of Object.entries(base.qty)) {
      if ((row.cells[size]?.qty ?? 0) !== qty) edited += 1;
    }
  }
  return { edited, added: 0, removed };
};

/** Gốc của dòng màu sau khi nhập: size file ghi lấy số của file, size được điền 0 lấy 0; size cũ file không đụng tới thì không so. */
const baselineOf = (
  before: GridRow,
  after: GridRow,
  sizes: string[],
  fileQty: Record<string, number>,
): ImportBaseline[string] => {
  const qty: Record<string, number> = {};
  for (const size of sizes) {
    const fileValue = fileQty[size];
    if (fileValue !== undefined) qty[size] = fileValue;
    else if ((before.cells[size]?.qty ?? null) === null) qty[size] = after.cells[size]?.qty ?? 0;
  }
  return { color: after.color, qty };
};

/**
 * DEV-ALL-118: gộp các dòng hợp lệ của file vào form đơn. Mã hàng đã có trên form: dòng cùng màu được ghi số lượng các size trong
 * file (size khác giữ nguyên), màu mới thêm dòng, đơn giá CMT lấy theo file. Mã hàng chưa có: thêm khối mới. Trả kèm nhãn mã hàng.
 */
export const mergeOrderImport = (
  blocks: ProductBlock[],
  rows: OrderImportRow[],
): { blocks: ProductBlock[]; labels: Record<number, string>; baseline: ImportBaseline } => {
  const valid = rows.filter((r) => r.error === null && r.productId !== null);
  const byProduct = new Map<number, OrderImportRow[]>();
  for (const r of valid) byProduct.set(r.productId!, [...(byProduct.get(r.productId!) ?? []), r]);

  let next = blocks.filter((b) => !isBlankBlock(b));
  const labels: Record<number, string> = {};
  const baseline: ImportBaseline = {};
  for (const [productId, productRows] of byProduct) {
    const first = productRows[0]!;
    labels[productId] = `${first.productCode}`;
    const index = next.findIndex((b) => b.productId === productId);
    if (index >= 0) {
      next = next.map((b, i) => (i === index ? mergeIntoBlock(b, productRows, baseline) : b));
    } else {
      const empty: ProductBlock = {
        key: nextKey('import-block'),
        productId,
        cmtUnitPrice: null,
        sizes: [],
        rows: [],
      };
      next = [...next, mergeIntoBlock(empty, productRows, baseline)];
    }
  }
  return { blocks: next, labels, baseline };
};

/**
 * DEV-ALL-151: dòng chỉ thiếu mã hàng được nhận khi người dùng đã khai mã đó trên form đơn (chưa ghi danh mục).
 * Gắn tempId âm để Áp dụng điền khối; mã được ghi khi Lưu đơn.
 */
export const acceptMissingProduct = (
  preview: OrderImportPreview,
  code: string,
  tempId: number,
): OrderImportPreview => {
  const wanted = code.trim().toUpperCase();
  let cleared = 0;
  const rows = preview.rows.map((row) => {
    if (!row.missingProduct || row.productCode.trim().toUpperCase() !== wanted) return row;
    cleared += 1;
    return { ...row, productId: tempId, error: null, missingProduct: false };
  });
  return {
    ...preview,
    rows,
    validCount: preview.validCount + cleared,
    errorCount: preview.errorCount - cleared,
  };
};

/**
 * Nhận mọi mã đã khai (mã → tempId): mã khai trước đó trên form đơn và mã vừa tạo trong hộp nhập. Mã đã khai không còn hiện
 * nút "Tạo mã hàng" ở hộp nhập dòng hàng.
 */
export const acceptStagedProducts = (
  preview: OrderImportPreview,
  staged: Record<string, number>,
): OrderImportPreview =>
  Object.entries(staged).reduce(
    (current, [code, tempId]) => acceptMissingProduct(current, code, tempId),
    preview,
  );
