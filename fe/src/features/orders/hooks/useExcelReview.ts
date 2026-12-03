import { useEffect, useMemo, useState } from 'react';
import { useRowChanges } from '@/components/common/rowChanges';
import { useApiMutation } from '@/hooks/useApiMutation';
import type { SaveMaterialPayload } from '@/types/material';
import { excelBundleApi, type ReviewScope } from '../api/orderApi';
import type { ExcelBundle, ExcelBundleCheck } from '../types';
import {
  addRow,
  defaultMaterial,
  nextRowNumber,
  patchRow,
  removeRow,
  restoreRow,
  restrictBundle,
  rowStateOf,
  rowsOf,
  statusMaps,
  withMissingFields,
  type ReviewTable,
  type RowOf,
  type RowState,
} from '../utils/excelReview';
import { usePendingMaterials } from './usePendingMaterials';
import { mergeExisting, type ExistingData } from '../utils/excelReviewExisting';

/** Chờ người dùng ngừng gõ rồi mới kiểm lại (ms). */
const RECHECK_DELAY_MS = 500;

type RemovedRow = { table: ReviewTable; row: RowOf<ReviewTable> };

/**
 * DEV-ALL-122/123: trạng thái popup kiểm tra Excel — bản nháp sửa được, tự kiểm lại sau mỗi lần sửa (chờ ngừng gõ), thông tin
 * NVL mới (chưa có trong danh mục) admin điền để thêm vào danh mục khi lưu. Không ghi gì.
 */
export function useExcelReview(
  initial: ExcelBundle,
  productId: number | null,
  tables: readonly ReviewTable[],
  orderId: number | null = null,
  replace = false,
  scope: ReviewScope = 'admin',
) {
  const [draft, setDraft] = useState(initial);
  const changes = useRowChanges<RemovedRow>();
  const pendingMaterials = usePendingMaterials();
  const check = useApiMutation(
    (bundle: ExcelBundle) =>
      excelBundleApi.check(
        { productId, orderId, bundle: restrictBundle(bundle, tables), replace, pendingMaterials },
        scope,
      ),
    { invalidate: [] },
  );
  const { mutate } = check;

  useEffect(() => {
    const timer = setTimeout(() => mutate(draft), RECHECK_DELAY_MS);
    return () => clearTimeout(timer);
  }, [draft, mutate, replace]);

  // Giữ kết quả kiểm gần nhất trong lúc chờ lần kiểm mới: mutation xóa data khi gọi lại, làm khung NVL mới và trạng thái
  // dòng biến mất rồi hiện lại (nhấp nháy như tải lại trang, mất con trỏ) sau mỗi lần gõ.
  const [data, setData] = useState<ExcelBundleCheck>();
  if (check.data && check.data !== data) setData(check.data);

  const status = useMemo(
    () => withMissingFields(statusMaps(data), draft, tables),
    [data, draft, tables],
  );
  const stateOf = (table: ReviewTable, r: { rowNumber: number; parseError?: string | null }) =>
    rowStateOf(status[table].get(r.rowNumber), r.parseError);
  const counts = tables.reduce(
    (acc, t) => {
      for (const r of rowsOf(draft, t)) acc[stateOf(t, r)]++;
      return acc;
    },
    { valid: 0, error: 0, pending: 0, newMaterial: 0 } satisfies Record<RowState, number>,
  );

  // Mặc định theo gợi ý máy chủ, đè bởi phần admin đã sửa (theo mã NVL).
  const [materialEdits, setMaterialEdits] = useState<Record<string, Partial<SaveMaterialPayload>>>(
    {},
  );
  const newMaterials: SaveMaterialPayload[] = (data?.missingMaterials ?? []).map((m) => ({
    ...defaultMaterial(m),
    ...materialEdits[m.materialCode],
  }));

  return {
    draft,
    /** Bản gốc đọc từ file Excel (không đổi khi sửa), để đánh dấu ô đã sửa. */
    initial,
    check,
    /** Kết quả kiểm gần nhất (không mất khi đang kiểm lại). */
    data,
    status,
    stateOf,
    counts,
    newMaterials,
    updateRow: <T extends ReviewTable>(table: T, rowNumber: number, patch: Partial<RowOf<T>>) =>
      setDraft((d) => patchRow(d, table, rowNumber, patch)),
    removeRow: (table: ReviewTable, rowNumber: number) => {
      const row = rowsOf(draft, table).find((r) => r.rowNumber === rowNumber);
      if (row) changes.markRemoved({ table, row });
      setDraft((d) => removeRow(d, table, rowNumber));
    },
    addRow: (table: ReviewTable) => {
      const next = nextRowNumber(
        draft,
        changes.removed.map((e) => e.row.rowNumber),
      );
      changes.markAdded(next);
      setDraft((d) => addRow(d, table, next));
    },
    /** DEV-ALL-225: dòng thêm tay, số dòng đã xóa của một bảng và hoàn tác dòng xóa gần nhất. */
    rowChangesOf: (table: ReviewTable) => ({
      added: changes.added,
      removed: changes.removed.filter((e) => e.table === table).map((e) => e.row.rowNumber),
      onUndo: () => {
        const entry = changes.takeRemoved((e) => e.table === table);
        if (entry) setDraft((d) => restoreRow(d, table, entry.row));
      },
    }),
    /** Nạp dữ liệu đang có trong hệ thống vào bản nháp (chỉ thêm dòng chưa có); trả về các bảng được nạp. */
    loadExisting: (existing: ExistingData, scopeTables: readonly ReviewTable[]): ReviewTable[] => {
      const merged = mergeExisting(draft, existing, scopeTables);
      setDraft(merged.bundle);
      return merged.loaded;
    },
    recheck: () => mutate(draft),
    updateMaterial: (code: string, patch: Partial<SaveMaterialPayload>) =>
      setMaterialEdits((e) => ({ ...e, [code]: { ...e[code], ...patch } })),
  };
}
