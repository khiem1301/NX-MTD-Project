import { fireEvent, render, screen } from '@testing-library/react';
import type { RjEmployee } from '@/types/rjEmployee';
import { RjImportModal } from './RjImportModal';

jest.mock('@/hooks/useHrLookups', () => ({
  useGradeCodeLookup: () => ({
    options: [
      { value: 'A', label: 'A' },
      { value: 'B', label: 'B' },
    ],
    isLoading: false,
  }),
}));

const row: RjEmployee = {
  attendanceCode: 77,
  fullName: 'Nguyễn Văn An',
  rjEmployeeCode: null,
  isMapped: false,
  employeeId: null,
  employeeCode: null,
  employeeFullName: null,
  syncedAt: '2026-12-01T08:00:00',
};

describe('RjImportModal', () => {
  it('tạo công nhân không chọn bậc thì không gửi bậc', () => {
    const onConfirm = jest.fn();
    render(<RjImportModal row={row} loading={false} onCancel={jest.fn()} onConfirm={onConfirm} />);

    expect(screen.getByText(/Nguyễn Văn An/)).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: /Tạo tài khoản|Tạo/ }));

    expect(onConfirm).toHaveBeenCalledWith(row, undefined);
  });

  it('chọn bậc khi tạo thì gửi bậc đã chọn', () => {
    const onConfirm = jest.fn();
    render(<RjImportModal row={row} loading={false} onCancel={jest.fn()} onConfirm={onConfirm} />);

    fireEvent.mouseDown(screen.getByRole('combobox'));
    fireEvent.click(screen.getByTitle('B'));
    fireEvent.click(screen.getByRole('button', { name: /Tạo tài khoản|Tạo/ }));

    expect(onConfirm).toHaveBeenCalledWith(row, 'B');
  });
});
