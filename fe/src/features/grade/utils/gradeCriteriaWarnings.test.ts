import { gradeCriterionWarning } from './gradeCriteriaWarnings';

const row = (gradeCode: string, eff: number | null, defect: number | null) => ({
  gradeCode,
  minEfficiencyPercent: eff,
  maxDefectRatePercent: defect,
  maxAbsenceRatePercent: null,
});

describe('gradeCriterionWarning', () => {
  const items = [row('A', 90, 90), row('B', 95, 3), row('C', null, 2)];

  it('báo giá trị ngoài khoảng thường gặp', () => {
    expect(gradeCriterionWarning(items, 0, 'maxDefectRatePercent')).toContain('20');
  });

  it('báo bậc thấp khắt khe hơn bậc cao', () => {
    expect(gradeCriterionWarning(items, 1, 'minEfficiencyPercent')).toContain('A');
    expect(gradeCriterionWarning(items, 2, 'maxDefectRatePercent')).toContain('B');
  });

  it('mốc hợp lý hoặc để trống thì không báo', () => {
    expect(gradeCriterionWarning(items, 0, 'minEfficiencyPercent')).toBeNull();
    expect(gradeCriterionWarning(items, 2, 'minEfficiencyPercent')).toBeNull();
  });
});
