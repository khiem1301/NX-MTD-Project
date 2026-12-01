import { useEffect, useState } from 'react';
import type { OperationImportPreview } from '../types';
import { sheetBodyOf, type OperationDraftRow } from '../utils/operationImportDraft';
import { usePreviewOperationImportData } from './useOperations';

/** Chờ người dùng ngừng gõ rồi mới kiểm lại (ms). */
const RECHECK_DELAY_MS = 500;

type CheckInput = {
  productId: number;
  base: OperationImportPreview | undefined;
  rows: OperationDraftRow[];
  edited: boolean;
  effectiveDate: string;
  replace: boolean;
  totalPrice: number | null;
};

/**
 * DEV-ALL-179, DEV-ALL-213: kết quả xem trước file chưa có đơn giá. Sửa bảng, nhập giá tổng hoặc bật "thay thế" thì máy chủ
 * kiểm lại (và chia đơn giá) từ bảng đang hiện, sau khi người dùng ngừng gõ.
 */
export function useOperationImportCheck(input: CheckInput) {
  const { productId, base, rows, edited, effectiveDate, replace, totalPrice } = input;
  const previewData = usePreviewOperationImportData();
  const [checked, setChecked] = useState<{ key: string; result: OperationImportPreview }>();

  const needsCheck = base !== undefined && (edited || replace || totalPrice !== null);
  const key = needsCheck
    ? JSON.stringify([base.sheetName, rows, effectiveDate, replace, totalPrice])
    : '';

  useEffect(() => {
    if (!needsCheck) return;
    const timer = setTimeout(() => {
      previewData.mutate(
        {
          body: sheetBodyOf(base, rows),
          productId,
          effectiveDate,
          replace: replace || undefined,
          totalPrice: totalPrice ?? undefined,
        },
        { onSuccess: (result) => setChecked({ key, result }) },
      );
    }, RECHECK_DELAY_MS);
    return () => clearTimeout(timer);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [key, base]);

  // Chưa kiểm lại xong: kết quả đang hiện là của lần trước, chưa cho nhập.
  const stale = needsCheck && checked?.key !== key;
  return {
    data: needsCheck ? (checked?.result ?? base) : base,
    stale,
    checking: stale && !previewData.error,
    checkError: needsCheck ? previewData.error?.message : undefined,
    clearChecked: () => setChecked(undefined),
  };
}
