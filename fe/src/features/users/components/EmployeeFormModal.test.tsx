import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import type { EmployeeDetail } from '../types';
import { EmployeeFormModal } from './EmployeeFormModal';

const mockUpdate = jest.fn();
const mockSetGrade = jest.fn();

jest.mock('../hooks/useEmployees', () => ({
  useCreateEmployee: () => ({ mutate: jest.fn(), isPending: false }),
  useUpdateEmployee: () => ({ mutate: mockUpdate, isPending: false }),
  useSetEmployeeGrade: () => ({ mutate: mockSetGrade, isPending: false }),
}));
jest.mock('@/components/common/RjEmployeePickerModal', () => ({
  RjEmployeePickerModal: () => null,
}));
jest.mock('@/hooks/useHrLookups', () => ({
  useTeamLookup: () => ({ data: [{ teamId: 3, teamCode: 'TM01', teamType: 'Sewing' }] }),
  useGradeCodeLookup: () => ({
    options: [
      { value: 'A', label: 'A' },
      { value: 'B', label: 'B' },
    ],
    isLoading: false,
  }),
}));

const worker: EmployeeDetail = {
  employeeId: 9,
  employeeCode: 'CN09',
  fullName: 'Nguyen Van An',
  gender: null,
  dateOfBirth: null,
  phone: null,
  avatarUrl: null,
  role: 'Worker',
  roleName: 'Công nhân',
  teamId: 3,
  teamCode: 'TM01',
  payType: 'PieceRate',
  currentGradeCode: 'A',
  attendanceCode: null,
  startDate: '2026-01-05',
  resignDate: null,
  status: 'Active',
  rowVer: 'AAAA',
  account: null,
  history: [],
};

const open = (employee: EmployeeDetail) =>
  render(
    <EmployeeFormModal
      open
      employee={employee}
      isAdmin={false}
      onClose={jest.fn()}
      onCreated={jest.fn()}
    />,
  );

describe('EmployeeFormModal — bậc thợ (DEV-ALL-222)', () => {
  beforeEach(() => {
    mockUpdate.mockReset();
    mockSetGrade.mockReset();
    mockUpdate.mockImplementation((_body, opts: { onSuccess?: () => void }) => opts.onSuccess?.());
  });

  it('công nhân: ô bậc chọn được, chưa đổi bậc thì chưa hỏi lý do', () => {
    open(worker);

    expect(screen.getByLabelText('Bậc thợ')).toBeEnabled();
    expect(screen.queryByLabelText('Lý do đổi bậc')).not.toBeInTheDocument();
  });

  it('nhân viên văn phòng: bậc chỉ đọc', () => {
    open({ ...worker, role: 'Accountant', currentGradeCode: null });

    expect(screen.queryByRole('combobox', { name: 'Bậc thợ' })).not.toBeInTheDocument();
    expect(screen.getByDisplayValue('—')).toBeDisabled();
  });

  it('đổi bậc thì bắt buộc lý do rồi lưu hồ sơ và đặt bậc mới', async () => {
    open(worker);

    fireEvent.mouseDown(screen.getByLabelText('Bậc thợ'));
    fireEvent.click(screen.getByTitle('B'));
    fireEvent.change(await screen.findByLabelText('Lý do đổi bậc'), {
      target: { value: 'Tay nghề tiến bộ' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    await waitFor(() => expect(mockSetGrade).toHaveBeenCalled());
    expect(mockSetGrade.mock.calls[0]?.[0]).toEqual({
      workerId: 9,
      gradeCode: 'B',
      reason: 'Tay nghề tiến bộ',
    });
  });
});
