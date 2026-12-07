import { budgetTotalError } from './budgetTotal';

describe('budgetTotalError', () => {
  it('báo lỗi khi tổng hai tỷ lệ từ 100% trở lên', () => {
    expect(budgetTotalError(10, 100)).toBe(
      'Tổng % mua NVL và % trả công đang là 110%, phải nhỏ hơn 100% để công ty có lãi.',
    );
    expect(budgetTotalError(33.3, 66.7)).toContain('đang là 100%');
  });

  it('cho qua khi tổng dưới 100% hoặc chưa nhập đủ', () => {
    expect(budgetTotalError(33.3, 66.69)).toBeUndefined();
    expect(budgetTotalError(90, undefined)).toBeUndefined();
  });
});
