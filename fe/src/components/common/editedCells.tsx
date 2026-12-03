import { Children, isValidElement, useMemo, type ReactNode } from 'react';
import type { ColumnType, ColumnsType } from 'antd/es/table';
import { MESSAGES } from '@/constants/messages';
import { EditedCell } from './EditedCell';

const NO_VALUE = Symbol('no-value');

/** Giá trị (prop `value`) của ô nhập trong cây element mà `render` của cột trả về; không có ô nhập thì NO_VALUE. */
const inputValueOf = (node: unknown): unknown => {
  if (!isValidElement(node)) return NO_VALUE;
  const props = node.props as { value?: unknown; children?: ReactNode };
  if ('value' in props) return props.value;
  for (const child of Children.toArray(props.children)) {
    const found = inputValueOf(child);
    if (found !== NO_VALUE) return found;
  }
  return NO_VALUE;
};

/** Rỗng / null / undefined coi như nhau; số và chuỗi so theo chữ. */
const normalize = (v: unknown): string => {
  if (v === null || v === undefined || v === '') return '';
  return Array.isArray(v) ? JSON.stringify(v) : String(v);
};

const display = (v: unknown): string => {
  const text = Array.isArray(v) ? v.join(', ') : normalize(v);
  return text === '' ? MESSAGES.common.editedCell.empty : text;
};

/**
 * Đánh dấu từng ô nhập đã sửa so với dòng gốc đọc từ file Excel (cùng `rowNumber`): nền tím nhạt trong ô nhập, biểu tượng bút trong ô nhập và
 * tooltip giá trị gốc (xem EditedCell). Dòng thêm tay (không có dòng gốc) và cột không có ô nhập thì để nguyên.
 * Giá trị lấy từ `value` của ô nhập mà `render` của cột trả về, nên cột không cần khai báo thêm tên trường.
 */
export function markEditedColumns<R extends { rowNumber: number }>(
  columns: ColumnsType<R>,
  originals: ReadonlyMap<number, R>,
): ColumnsType<R> {
  return columns.map((column) => {
    const render = (column as ColumnType<R>).render;
    if (!render) return column;
    return {
      ...column,
      render: (value: unknown, row: R, index: number) => {
        const node = render(value, row, index);
        const base = originals.get(row.rowNumber);
        if (!base) return node;
        const current = inputValueOf(node);
        if (current === NO_VALUE) return node;
        const original = inputValueOf(render(value, base, index));
        return (
          <EditedCell
            edited={normalize(current) !== normalize(original)}
            original={display(original)}
          >
            {node as ReactNode}
          </EditedCell>
        );
      },
    } as ColumnType<R>;
  });
}

/** Bản đồ dòng gốc theo `rowNumber` (tạo lại khi danh sách gốc đổi). */
export const useOriginalRows = <R extends { rowNumber: number }>(
  rows: readonly R[] | undefined,
): ReadonlyMap<number, R> =>
  useMemo(() => new Map((rows ?? []).map((r) => [r.rowNumber, r] as const)), [rows]);
