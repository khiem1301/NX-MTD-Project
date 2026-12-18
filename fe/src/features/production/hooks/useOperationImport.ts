import { useMemo, useState } from 'react';
import { message } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { MESSAGES } from '@/constants/messages';
import { insertByNumber, useRowChanges } from '@/components/common/rowChanges';
import { fill, toApiDate } from '@/utils/format';
import {
  useImportOperations,
  useImportOperationsData,
  usePreviewOperationImport,
} from './useOperations';
import { useOperationImportCheck } from './useOperationImportCheck';
import { confirmDialog } from '@/utils/confirmDialog';
import { withExcelEdits } from '@/utils/confirmExcelEdits';
import { diffExcelRows } from '@/components/common/excelEdits';
import { PRODUCTION_TEXT } from '../constants';
import type { OperationImportParams, OperationImportResult } from '../types';
import {
  blankDraftRow,
  draftFromPreview,
  sheetBodyOf,
  type OperationDraftRow,
} from '../utils/operationImportDraft';
import { resolveFinalStep } from '../utils/operationImportFinal';

const text = PRODUCTION_TEXT.operations.import;

const showResult = (result: OperationImportResult) => {
  const rates = fill(
    text.rateResultTemplate,
    result.rateCreated,
    result.rateUpdated,
    result.rateUnchanged,
    result.rateSkipped,
  );
  const removed = result.removed > 0 ? ` ${fill(text.removedResultTemplate, result.removed)}` : '';
  void message.success(
    fill(text.resultTemplate, result.created, result.updated, result.unchanged) + rates + removed,
  );
};

/**
 * Trạng thái và thao tác của màn nhập công đoạn từ Excel: chọn file, xem trước, sửa từng ô (DEV-ALL-179), nhập giá tổng
 * (DEV-ALL-213), tùy chọn đơn giá, xác nhận nhập. Chưa sửa bảng thì nhập thẳng từ file; đã sửa thì nhập từ bảng đã sửa.
 */
export function useOperationImport(productId: number, onClose: () => void) {
  const [file, setFile] = useState<File | null>(null);
  const [pickedFinalStt, setFinalStt] = useState<number | undefined>(undefined);
  const [effectiveDate, setEffectiveDate] = useState<Dayjs>(dayjs());
  const [totalPrice, setTotalPrice] = useState<number | null>(null);
  // Giá tổng bắt buộc và phải lớn hơn 0; chưa hợp lệ thì coi như chưa nhập (không gửi lên máy chủ).
  const price = totalPrice !== null && totalPrice > 0 ? totalPrice : null;
  const [submitRates, setSubmitRates] = useState(true);
  const [replace, setReplace] = useState(false);
  const preview = usePreviewOperationImport();
  const importOps = useImportOperations();
  const importData = useImportOperationsData();
  const base = preview.data;

  // Bản nháp sửa được: bắt đầu từ kết quả xem trước file (đọc file / đổi sheet mới thì bắt đầu lại).
  const [rows, setRows] = useState<OperationDraftRow[]>([]);
  const [edited, setEdited] = useState(false);
  const rowEdits = useRowChanges<OperationDraftRow>();
  const [seenBase, setSeenBase] = useState(base);
  if (base !== seenBase) {
    setSeenBase(base);
    rowEdits.reset();
    setRows(base ? draftFromPreview(base.rows) : []);
    setEdited(false);
  }

  // Dòng gốc đọc từ file (không đổi khi sửa bảng), để đánh dấu ô đã sửa.
  const originalRows = useMemo(() => (base ? draftFromPreview(base.rows) : []), [base]);

  const { data, stale, checking, checkError, clearChecked } = useOperationImportCheck({
    productId,
    base,
    rows,
    edited,
    effectiveDate: toApiDate(effectiveDate),
    replace,
    totalPrice: price,
  });

  const change = (next: OperationDraftRow[]) => {
    setEdited(true);
    setRows(next);
  };

  const runPreview = (nextFile: File, sheetName?: string) => {
    setFinalStt(undefined);
    clearChecked();
    preview.mutate({ file: nextFile, productId, sheetName });
  };

  const rowOptions = (data?.rows ?? [])
    .filter((r) => r.action !== 'Error')
    .map((r) => ({ value: r.stt, label: `${r.stt}. ${r.operationName ?? ''}` }));
  const final = resolveFinalStep(data, base?.finalSttInFile ?? null, pickedFinalStt, rowOptions);
  const hasFinalStep = data?.productHasFinalStep === true || final.stt !== undefined;

  const handleConfirm = () => {
    if (!file || !data || !base || price === null) return;
    const removed = replace ? data.removeCount : 0;
    const params: OperationImportParams = {
      productId,
      sheetName: data.sheetName,
      finalStt: final.stt,
      moveFinal: final.isMoved || undefined,
      effectiveDate: toApiDate(effectiveDate),
      totalPrice: price,
      submitRates,
      replace: replace || undefined,
    };
    confirmDialog({
      title: text.confirmTitle,
      // DEV-ALL-251: dòng đã sửa / thêm / xóa so với file Excel thì cảnh báo ngay trong hộp xác nhận.
      content: withExcelEdits(
        diffExcelRows(originalRows, rows),
        [
          text.confirmContent,
          removed > 0 ? fill(MESSAGES.common.importReplace.confirmExtra, removed) : '',
          final.isMoved ? final.notice : '',
        ]
          .filter(Boolean)
          .join(' '),
      ),
      okText: MESSAGES.common.confirm,
      cancelText: MESSAGES.common.cancel,
      onOk: () =>
        (edited
          ? importData.mutateAsync({ body: sheetBodyOf(base, rows), params })
          : importOps.mutateAsync({ file, params })
        ).then((result) => {
          showResult(result);
          onClose();
        }),
    });
  };

  const changes =
    (data?.newCount ?? 0) +
    (data?.updateCount ?? 0) +
    (data?.rateNewCount ?? 0) +
    (data?.rateUpdateCount ?? 0) +
    (replace ? (data?.removeCount ?? 0) : 0) +
    (final.stt !== undefined ? 1 : 0);
  // Còn dòng lỗi thì không nhập: giá tổng được chia cho tất cả công đoạn.
  const canImport =
    data !== undefined &&
    price !== null &&
    !stale &&
    data.errorCount === 0 &&
    !data.rateProblem &&
    hasFinalStep &&
    changes > 0;

  return {
    originalRows,
    file,
    setFile,
    finalStt: final.shownStt,
    finalNotice: final.notice,
    setFinalStt,
    effectiveDate,
    setEffectiveDate,
    totalPrice,
    setTotalPrice,
    submitRates,
    setSubmitRates,
    replace,
    setReplace,
    preview,
    isImporting: importOps.isPending || importData.isPending,
    data,
    runPreview,
    handleConfirm,
    canImport,
    finalOptions: final.options,
    // Sửa bảng (DEV-ALL-179)
    rows,
    checking,
    checkError,
    update: (rowNumber: number, patch: Partial<OperationDraftRow>) =>
      change(
        rows.map((r) => (r.rowNumber === rowNumber ? { ...r, ...patch, parseError: null } : r)),
      ),
    remove: (rowNumber: number) => {
      const row = rows.find((r) => r.rowNumber === rowNumber);
      if (row) rowEdits.markRemoved(row);
      change(rows.filter((r) => r.rowNumber !== rowNumber));
    },
    rowChanges: {
      added: rowEdits.added,
      removed: rowEdits.removed.map((r) => r.rowNumber),
      onUndo: () => {
        const row = rowEdits.takeRemoved();
        if (row) change(insertByNumber(rows, row));
      },
    },
    add: () => {
      // Tính cả dòng đã xóa để hoàn tác không bị trùng số dòng / STT.
      const row = blankDraftRow([...rows, ...rowEdits.removed]);
      rowEdits.markAdded(row.rowNumber);
      change([...rows, row]);
    },
    reset: () => {
      rowEdits.reset();
      if (base) {
        setRows(draftFromPreview(base.rows));
        setEdited(false);
      }
    },
    edited,
  };
}
