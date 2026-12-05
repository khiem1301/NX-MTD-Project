import { useState } from 'react';
import { MESSAGES } from '@/constants/messages';
import type { GradeCriterion } from '../api/gradeCriteriaApi';
import { CriterionCell } from '../components/CriterionCell';
import type { GradeCode } from '../types';
import { gradeCriterionWarning, type PercentField } from '../utils/gradeCriteriaWarnings';
import { useGradeCriteria, useSaveGradeCriteria } from './useGradeCriteria';

const text = MESSAGES.gradeCriteria;

const FIELDS: { field: PercentField; max: number }[] = [
  { field: 'minEfficiencyPercent', max: 1000 },
  { field: 'maxDefectRatePercent', max: 100 },
  { field: 'maxAbsenceRatePercent', max: 100 },
];

/**
 * DEV-ALL-229: ba cột mốc % sửa ngay trong bảng bậc. Chỉ giữ các ô đang sửa đè lên số của máy chủ nên bậc thêm / ngừng
 * hiện đúng ngay. Bậc đã ngừng không có mốc.
 */
export function useGradeCriteriaEditor() {
  const criteria = useGradeCriteria();
  const save = useSaveGradeCriteria();
  const [edits, setEdits] = useState<Record<string, Partial<GradeCriterion>>>({});
  const items = (criteria.data ?? []).map((c) => ({ ...c, ...edits[c.gradeCode] }));
  const change = (gradeCode: string, field: PercentField, value: number | null) =>
    setEdits((prev) => ({ ...prev, [gradeCode]: { ...prev[gradeCode], [field]: value } }));

  const columns = FIELDS.map(({ field, max }) => ({
    title: text[field],
    key: field,
    render: (_: unknown, row: GradeCode) => {
      const index = items.findIndex((c) => c.gradeCode === row.gradeCode);
      const item = items[index];
      if (!item) return '—';
      return (
        <CriterionCell
          label={`${text[field]} ${row.gradeCode}`}
          max={max}
          value={item[field]}
          warning={gradeCriterionWarning(items, index, field)}
          disabled={save.isPending}
          onChange={(value) => change(row.gradeCode, field, value)}
        />
      );
    },
  }));

  return {
    columns,
    error: criteria.error,
    isDirty: Object.keys(edits).length > 0,
    isSaving: save.isPending,
    save: () => save.mutate(items, { onSuccess: () => setEdits({}) }),
  };
}
