import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MESSAGES } from '@/constants/messages';
import type { CorrectionRequest } from '../types';
import { ATTENDANCE_TEXT } from '../constants';
import { AdjustmentFormModal } from './AdjustmentFormModal';

const mockMutate = jest.fn();
let mockCorrection: CorrectionRequest | undefined;

jest.mock('@/hooks/useRequests', () => ({
  useRequestInbox: () => ({ isLoading: false, data: { items: [] } }),
}));
jest.mock('@/hooks/useHrLookups', () => ({
  useTeamLookup: () => ({ isLoading: false, data: [{ teamId: 5, teamCode: 'MAY1' }] }),
  useTeamMemberLookup: () => ({
    isLoading: false,
    data: [
      { employeeId: 1, employeeCode: 'CN001', fullName: 'An' },
      { employeeId: 2, employeeCode: 'CN002', fullName: 'Bình' },
    ],
  }),
}));
jest.mock('../hooks/useAttendance', () => ({
  useCreateAdjustment: () => ({ mutate: mockMutate, isPending: false }),
  useCorrectionRequest: () => ({ data: mockCorrection }),
}));

const text = ATTENDANCE_TEXT.adjust;

const person = (id: number, extra: Partial<CorrectionRequest['employees'][number]> = {}) => ({
  employeeId: id,
  employeeCode: `CN00${id}`,
  fullName: `Nhân viên ${id}`,
  teamCode: 'MAY1',
  isActive: true,
  alreadyAdjusted: false,
  ...extra,
});

const correction = (employees: CorrectionRequest['employees'], unknownCodes: string[] = []): CorrectionRequest => ({
  requestId: 11,
  requestCode: 'YC261219-001',
  status: 'Approved',
  title: null,
  workDate: '2026-12-18',
  checkIn: '07:30',
  checkOut: '16:30',
  note: 'Quên quẹt thẻ',
  employees,
  unknownCodes,
});

const renderModal = (prefill: Parameters<typeof AdjustmentFormModal>[0]['prefill'] = null) =>
  render(<AdjustmentFormModal open prefill={prefill} onClose={jest.fn()} />);

describe('AdjustmentFormModal — chấm hộ nhiều nhân viên', () => {
  beforeEach(() => {
    mockMutate.mockReset();
    mockCorrection = undefined;
  });

  it('chưa chọn nhân viên thì báo lỗi, không gọi lưu', async () => {
    renderModal();
    fireEvent.change(screen.getByRole('textbox', { name: text.reason }), {
      target: { value: 'Quên quẹt' },
    });

    fireEvent.click(screen.getByText(MESSAGES.common.save));

    expect(await screen.findByText(text.employeesRequired)).toBeInTheDocument();
    expect(mockMutate).not.toHaveBeenCalled();
  });

  it('thêm cả tổ rồi lưu: gửi một lần cho cả danh sách nhân viên', async () => {
    renderModal();
    // Chọn tổ MAY1 rồi bấm "Thêm cả tổ".
    fireEvent.mouseDown(screen.getAllByRole('combobox', { name: text.team })[0] as Element);
    fireEvent.click(await screen.findByText('MAY1'));
    fireEvent.click(screen.getByText(text.addWholeTeam));
    expect(await screen.findByText('Đã chọn 2 nhân viên')).toBeInTheDocument();
    fireEvent.change(screen.getByRole('textbox', { name: text.reason }), {
      target: { value: 'Quên quẹt' },
    });

    fireEvent.click(screen.getByText(MESSAGES.common.save));

    await waitFor(() => expect(mockMutate).toHaveBeenCalledTimes(1));
    expect(mockMutate.mock.calls[0]![0]).toEqual(
      expect.objectContaining({
        employeeIds: [1, 2],
        adjustmentType: 'FORGOT_PUNCH',
        reason: 'Quên quẹt',
        checkIn: '07:30:00',
        checkOut: '16:30:00',
      }),
    );
  });

  it('chọn đơn Chấm công bù: tự điền nhân viên từ đơn, bỏ người đã nghỉ / đã chấm và nêu lý do', async () => {
    mockCorrection = correction(
      [person(1), person(2), person(3, { alreadyAdjusted: true }), person(4, { isActive: false })],
      ['CN404'],
    );
    renderModal({ requestId: 11, workDate: '2026-12-18', reason: 'Quên quẹt thẻ' });

    expect(await screen.findByText('Đã chọn 2 nhân viên')).toBeInTheDocument();
    expect(screen.getByText('CN001 - Nhân viên 1')).toBeInTheDocument();
    expect(screen.getByText('CN002 - Nhân viên 2')).toBeInTheDocument();
    expect(screen.queryByText('CN003 - Nhân viên 3')).not.toBeInTheDocument();
    expect(screen.getByText(/CN003 - Nhân viên 3 \(đã có chấm bù ngày này\)/)).toBeInTheDocument();
    expect(screen.getByText(/CN004 - Nhân viên 4 \(đã nghỉ việc\)/)).toBeInTheDocument();
    expect(screen.getByText(/CN404 \(không tìm thấy nhân viên\)/)).toBeInTheDocument();

    fireEvent.click(screen.getByText(MESSAGES.common.save));

    await waitFor(() => expect(mockMutate).toHaveBeenCalledTimes(1));
    expect(mockMutate.mock.calls[0]![0]).toEqual({
      employeeIds: [1, 2],
      workDate: '2026-12-18',
      adjustmentType: 'APPROVED_REQUEST',
      reason: 'Quên quẹt thẻ',
      requestId: 11,
      checkIn: '07:30:00',
      checkOut: '16:30:00',
    });
  });

  it('đơn viết tay kiểu cũ: báo chưa có danh sách và để Kế toán tự chọn nhân viên', async () => {
    mockCorrection = { ...correction([]), note: 'Quên quẹt ngày 18' };
    renderModal({ requestId: 11, workDate: '2026-12-18', reason: null });

    expect(await screen.findByText(text.requestNoEmployees)).toBeInTheDocument();
    fireEvent.click(screen.getByText(MESSAGES.common.save));

    expect(await screen.findByText(text.employeesRequired)).toBeInTheDocument();
    expect(mockMutate).not.toHaveBeenCalled();
  });
});
