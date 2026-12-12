import { fill } from '@/utils/format';
import { PRODUCTION_TEXT } from '../constants';
import type { OperationImportPreview } from '../types';

const text = PRODUCTION_TEXT.operations.import;

/** Ô chọn "giữ công đoạn cuối đã lưu" khi công đoạn đó không có trong file (STT thật luôn từ 1). */
export const KEEP_CURRENT_STT = 0;

type FinalStepOption = { value: number; label: string };

export type FinalStepChoice = {
  options: FinalStepOption[];
  /** Dòng đang hiện ở ô "Công đoạn cuối". */
  shownStt: number | undefined;
  /** Dòng gửi máy chủ; undefined = giữ nguyên công đoạn cuối đang có. */
  stt: number | undefined;
  isMoved: boolean;
  notice: string | null;
};

const noticeOf = (
  data: OperationImportPreview,
  fileStt: number | null,
  movedTo: number | undefined,
): string | null => {
  const current = data.currentFinalStep ?? '';
  if (!data.productHasFinalStep) return fileStt === null ? text.finalNotInFile : null;
  if (movedTo !== undefined) return fill(text.finalMovedTemplate, current, movedTo);
  if (fileStt === null) return fill(text.finalKeptTemplate, current);
  return fileStt === data.currentFinalStt
    ? null
    : fill(text.finalDiffersTemplate, fileStt, current);
};

/**
 * DEV-ALL-238: chọn sẵn theo cột CUỐI của file (kể cả khi khác công đoạn đã lưu, có cảnh báo); file không đánh dấu thì giữ công đoạn
 * đã lưu. Dòng đã bị xóa khỏi bảng hoặc đang lỗi thì không tính.
 */
export const resolveFinalStep = (
  data: OperationImportPreview | undefined,
  fileStt: number | null,
  pickedStt: number | undefined,
  rowOptions: FinalStepOption[],
): FinalStepChoice => {
  if (!data) {
    return { options: [], shownStt: undefined, stt: undefined, isMoved: false, notice: null };
  }
  const isOutsideFile = data.productHasFinalStep && data.currentFinalStt === null;
  const options = isOutsideFile
    ? [
        {
          value: KEEP_CURRENT_STT,
          label: fill(text.finalKeepTemplate, data.currentFinalStep ?? ''),
        },
        ...rowOptions,
      ]
    : rowOptions;
  const inTable = (stt: number | null | undefined) => options.find((o) => o.value === stt)?.value;
  const current = isOutsideFile ? KEEP_CURRENT_STT : data.currentFinalStt;
  const shownStt =
    inTable(pickedStt) ??
    inTable(fileStt) ??
    inTable(data.productHasFinalStep ? current : undefined);
  const isMoved = data.productHasFinalStep && shownStt !== undefined && shownStt !== current;
  const stt = data.productHasFinalStep && !isMoved ? undefined : shownStt;
  const notice = noticeOf(data, fileStt, isMoved ? shownStt : undefined);
  return { options, shownStt, stt, isMoved, notice };
};
