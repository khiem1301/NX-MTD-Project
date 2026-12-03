import { useState, type ReactNode } from 'react';
import { Tag } from 'antd';
import type { ColumnType, ColumnsType } from 'antd/es/table';
import { MESSAGES } from '@/constants/messages';

/** Đủ chỗ cho nhãn "Mới thêm" ở cột đầu. */
const ADDED_COLUMN_MIN_WIDTH = 100;

type NumberedRow = { rowNumber: number };

/**
 * DEV-ALL-225: ghi lại dòng thêm tay và dòng đã xóa của một bảng nhập Excel sửa được, để báo cho người dùng và hoàn tác.
 * `E` là một mục đã xóa (dòng, kèm bảng chứa nó nếu popup có nhiều bảng).
 */
export function useRowChanges<E>() {
  const [added, setAdded] = useState<ReadonlySet<number>>(new Set());
  const [removed, setRemoved] = useState<E[]>([]);
  return {
    added,
    removed,
    markAdded: (rowNumber: number) => setAdded((prev) => new Set(prev).add(rowNumber)),
    markRemoved: (entry: E) => setRemoved((prev) => [...prev, entry]),
    /** Lấy ra mục xóa gần nhất (khớp `match` nếu có); undefined khi không còn. */
    takeRemoved: (match: (entry: E) => boolean = () => true): E | undefined => {
      const entry = [...removed].reverse().find(match);
      if (entry !== undefined) setRemoved((prev) => prev.filter((e) => e !== entry));
      return entry;
    },
    reset: () => {
      setAdded(new Set());
      setRemoved([]);
    },
  };
}

/** Trả dòng đã xóa về đúng vị trí theo số dòng. */
export const insertByNumber = <R extends NumberedRow>(rows: readonly R[], row: R): R[] => {
  const at = rows.findIndex((r) => r.rowNumber > row.rowNumber);
  return at < 0 ? [...rows, row] : [...rows.slice(0, at), row, ...rows.slice(at)];
};

/** Gắn nhãn "Mới thêm" ở cột đầu của các dòng thêm tay. */
export function markAddedColumns<R extends NumberedRow>(
  columns: ColumnsType<R>,
  added: ReadonlySet<number>,
): ColumnsType<R> {
  const [first, ...rest] = columns;
  if (!first || added.size === 0) return columns;
  const column = first as ColumnType<R>;
  const marked: ColumnType<R> = {
    ...column,
    width: Math.max(Number(column.width ?? 0), ADDED_COLUMN_MIN_WIDTH),
    render: (value: unknown, row: R, index: number) => {
      const node = column.render ? column.render(value, row, index) : value;
      if (!added.has(row.rowNumber)) return node as ReactNode;
      return (
        <>
          {node as ReactNode}
          <div>
            <Tag color="blue">{MESSAGES.common.rowChanges.newTag}</Tag>
          </div>
        </>
      );
    },
  };
  return [marked, ...rest];
}
