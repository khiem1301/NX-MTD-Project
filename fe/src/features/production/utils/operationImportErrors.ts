import type { OperationImportRow } from '../types';

export type ImportErrorGroup = { reason: string; stts: number[] };

/** Gom dòng lỗi theo lý do để hiện thẳng trên popup, không phải di chuột từng dòng mới biết lỗi gì. */
export const groupImportErrors = (rows: readonly OperationImportRow[]): ImportErrorGroup[] => {
  const groups = new Map<string, number[]>();
  rows.forEach((r) => {
    if (r.action !== 'Error' || !r.error) return;
    groups.set(r.error, [...(groups.get(r.error) ?? []), r.stt]);
  });
  return [...groups].map(([reason, stts]) => ({ reason, stts }));
};
