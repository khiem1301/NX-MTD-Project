import { MESSAGES } from '@/constants/messages';
import { fill } from '@/utils/format';

/**
 * DEV-ALL-251 — so dữ liệu người dùng đang giữ với dòng gốc đọc từ file Excel, để cảnh báo và xác nhận khi lưu.
 * edited = số ô sửa khác file (trên các dòng có trong file), added = dòng thêm mới, removed = dòng của file đã xóa.
 */
export type ExcelEditSummary = { edited: number; added: number; removed: number };

export const NO_EXCEL_EDITS: ExcelEditSummary = { edited: 0, added: 0, removed: 0 };

export const hasExcelEdits = (s: ExcelEditSummary): boolean =>
  s.edited + s.added + s.removed > 0;

/** "sửa 3 ô, thêm 1 dòng, xóa 2 dòng" — chỉ nêu phần có thay đổi. */
export const describeExcelEdits = (s: ExcelEditSummary): string =>
  [
    s.edited > 0 && fill(MESSAGES.common.excelEdits.edited, s.edited),
    s.added > 0 && fill(MESSAGES.common.excelEdits.added, s.added),
    s.removed > 0 && fill(MESSAGES.common.excelEdits.removed, s.removed),
  ]
    .filter(Boolean)
    .join(', ');

export const sumExcelEdits = (...all: ExcelEditSummary[]): ExcelEditSummary =>
  all.reduce(
    (a, s) => ({ edited: a.edited + s.edited, added: a.added + s.added, removed: a.removed + s.removed }),
    NO_EXCEL_EDITS,
  );

/** Cột không phải dữ liệu người dùng nhập: số dòng trong file và lỗi đọc file (xóa khi sửa dòng). */
const NON_DATA_KEYS: readonly string[] = ['rowNumber', 'parseError'];

/** Rỗng / null / undefined coi như nhau; mảng và đối tượng so theo JSON, còn lại so theo chữ (khớp cách đánh dấu ô tím). */
const normalize = (v: unknown): string => {
  if (v === null || v === undefined || v === '') return '';
  return typeof v === 'object' ? JSON.stringify(v) : String(v);
};

/**
 * So từng dòng (khớp theo `rowNumber`) của bản đang sửa với dòng gốc đọc từ file. Mỗi trường khác gốc là một ô sửa; dòng không có
 * trong file là dòng thêm; dòng của file không còn là dòng xóa. `ignore`: thêm cột không tính (vd cột do hệ thống điền).
 */
export const diffExcelRows = <R extends { rowNumber: number }>(
  original: readonly R[],
  current: readonly R[],
  ignore: readonly string[] = [],
): ExcelEditSummary => {
  const skip = new Set([...NON_DATA_KEYS, ...ignore]);
  const originals = new Map(original.map((r) => [r.rowNumber, r] as const));
  const currentNumbers = new Set(current.map((r) => r.rowNumber));
  let edited = 0;
  let added = 0;
  for (const row of current) {
    const base = originals.get(row.rowNumber);
    if (!base) {
      added += 1;
      continue;
    }
    const a = base as Record<string, unknown>;
    const b = row as Record<string, unknown>;
    for (const key of new Set([...Object.keys(a), ...Object.keys(b)])) {
      if (!skip.has(key) && normalize(a[key]) !== normalize(b[key])) edited += 1;
    }
  }
  const removed = original.filter((r) => !currentNumbers.has(r.rowNumber)).length;
  return { edited, added, removed };
};
