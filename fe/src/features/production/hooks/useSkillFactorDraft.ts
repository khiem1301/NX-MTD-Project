import { useState } from 'react';
import { MAX_SKILL_FACTOR, MAX_SKILL_LEVEL } from '../constants/operationText';
import type { SkillFactor } from '../types';

/** `id` chỉ để giữ đúng ô nhập khi xóa dòng; số bậc luôn là vị trí trong danh sách. */
export type SkillFactorRow = { id: number; factor: number | null };

const toRows = (factors: readonly SkillFactor[]): SkillFactorRow[] =>
  [...factors]
    .sort((a, b) => a.skillLevel - b.skillLevel)
    .map((f, index) => ({ id: index, factor: f.factor }));

const isValidFactor = (factor: number | null): factor is number =>
  factor !== null && factor > 0 && factor <= MAX_SKILL_FACTOR;

/**
 * DEV-ALL-217: bản sửa của danh sách hệ số TGQĐ: thêm bậc ở cuối, xóa bậc bất kỳ, các bậc phía sau tự đánh số lại
 * 1, 2, 3... Chưa sửa gì thì hiện giá trị đang lưu.
 */
export function useSkillFactorDraft(saved: readonly SkillFactor[] | undefined) {
  const [draft, setDraft] = useState<SkillFactorRow[] | null>(null);
  /** Đã xóa một bậc không nằm cuối: các bậc phía sau đổi số. */
  const [isRenumbered, setRenumbered] = useState(false);
  const rows = draft ?? toRows(saved ?? []);

  const add = () => {
    const id = Math.max(-1, ...rows.map((r) => r.id)) + 1;
    setDraft([...rows, { id, factor: null }]);
  };

  const remove = (id: number) => {
    if (rows[rows.length - 1]?.id !== id) setRenumbered(true);
    setDraft(rows.filter((r) => r.id !== id));
  };

  const change = (id: number, factor: number | null) =>
    setDraft(rows.map((r) => (r.id === id ? { ...r, factor } : r)));

  const reset = () => {
    setDraft(null);
    setRenumbered(false);
  };

  return {
    rows,
    isRenumbered,
    isDirty: draft !== null,
    canAdd: rows.length < MAX_SKILL_LEVEL,
    canRemove: rows.length > 1,
    canSave: rows.length > 0 && rows.every((r) => isValidFactor(r.factor)),
    factors: rows.flatMap((r, index) =>
      isValidFactor(r.factor) ? [{ skillLevel: index + 1, factor: r.factor }] : [],
    ),
    add,
    remove,
    change,
    reset,
  };
}
