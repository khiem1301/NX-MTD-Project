import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { SkillFactorsPage } from './SkillFactorsPage';

const mockSave = jest.fn();
const mockData = {
  factors: [
    { skillLevel: 1, factor: 1 },
    { skillLevel: 2, factor: 1.07 },
    { skillLevel: 3, factor: 1.14 },
  ],
};

jest.mock('../hooks/useSkillFactors', () => ({
  useSkillFactors: () => ({ data: mockData, isLoading: false, error: null }),
  useSaveSkillFactors: () => ({ mutate: mockSave, isPending: false }),
}));

const inputOf = (level: number) => screen.getByLabelText(`Bậc ${level}`);
const click = (name: string | RegExp) => fireEvent.click(screen.getByRole('button', { name }));
const saveButton = () => screen.getByRole('button', { name: 'Lưu hệ số' });
const savedFactors = async () => {
  await waitFor(() => expect(mockSave).toHaveBeenCalled());
  return mockSave.mock.calls[0][0].factors;
};

describe('SkillFactorsPage', () => {
  beforeEach(() => mockSave.mockClear());

  it('thêm bậc ở cuối rồi lưu', async () => {
    render(<SkillFactorsPage />);

    click(/Thêm bậc/);
    fireEvent.change(inputOf(4), { target: { value: '1,21' } });
    click('Lưu hệ số');

    expect(await savedFactors()).toEqual([...mockData.factors, { skillLevel: 4, factor: 1.21 }]);
  });

  it('xóa bậc ở giữa thì bậc sau lùi số và có cảnh báo (DEV-ALL-217)', async () => {
    render(<SkillFactorsPage />);

    click('Xóa bậc 2');

    expect(screen.getByText(/đã được đánh số lại/)).toBeInTheDocument();
    expect(screen.queryByLabelText('Bậc 3')).not.toBeInTheDocument();
    expect(inputOf(2)).toHaveValue('1,14');
    click('Lưu hệ số');
    expect(await savedFactors()).toEqual([
      { skillLevel: 1, factor: 1 },
      { skillLevel: 2, factor: 1.14 },
    ]);
  });

  it('xóa bậc cuối không cảnh báo; còn một bậc thì không xóa được', () => {
    render(<SkillFactorsPage />);

    click('Xóa bậc 3');
    expect(screen.queryByText(/đã được đánh số lại/)).not.toBeInTheDocument();

    click('Xóa bậc 2');
    expect(screen.getByRole('button', { name: 'Xóa bậc 1' })).toBeDisabled();
  });

  it('bậc mới chưa nhập hệ số hoặc hệ số bằng 0 thì khóa nút lưu', () => {
    render(<SkillFactorsPage />);

    click(/Thêm bậc/);
    expect(saveButton()).toBeDisabled();

    fireEvent.change(inputOf(4), { target: { value: '0' } });
    expect(saveButton()).toBeDisabled();
  });

  it('bỏ các chỗ đã sửa thì trở về giá trị đang lưu', () => {
    render(<SkillFactorsPage />);

    click('Xóa bậc 1');
    click(/Bỏ các chỗ đã sửa/);

    expect(inputOf(3)).toHaveValue('1,14');
    expect(screen.queryByText(/đã được đánh số lại/)).not.toBeInTheDocument();
  });
});
