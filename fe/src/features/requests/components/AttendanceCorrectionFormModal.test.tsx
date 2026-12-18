import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import dayjs from 'dayjs';
import { MESSAGES } from '@/constants/messages';
import type { RequestDetail } from '@/types/request';
import { AttendanceCorrectionFormModal } from './AttendanceCorrectionFormModal';

const mockCreate = jest.fn();
const mockUpdate = jest.fn();

jest.mock('@/hooks/useAuth', () => ({ useAuth: () => ({ user: { teamId: 5 } }) }));
jest.mock('@/hooks/useHrLookups', () => ({
  useTeamMemberLookup: () => ({
    isLoading: false,
    data: [
      { employeeId: 1, employeeCode: 'CN001', fullName: 'An' },
      { employeeId: 2, employeeCode: 'CN002', fullName: 'Bình' },
    ],
  }),
}));
jest.mock('@/hooks/useRequests', () => ({
  useCreateRequest: () => ({ mutateAsync: mockCreate, isPending: false }),
  useUpdateRequest: () => ({ mutateAsync: mockUpdate, isPending: false }),
}));

const today = dayjs().format('YYYY-MM-DD');

const renderModal = (editing?: RequestDetail) => {
  const onSaved = jest.fn();
  render(<AttendanceCorrectionFormModal open editing={editing} onClose={jest.fn()} onSaved={onSaved} />);
  return onSaved;
};

describe('AttendanceCorrectionFormModal', () => {
  beforeEach(() => {
    mockCreate.mockReset().mockResolvedValue(9);
    mockUpdate.mockReset().mockResolvedValue(undefined);
  });

  it('chưa chọn nhân viên thì báo lỗi và không gửi đơn', async () => {
    renderModal();
    fireEvent.change(screen.getByRole('textbox', { name: MESSAGES.requests.correction.note }), {
      target: { value: 'Quên quẹt thẻ' },
    });

    fireEvent.click(screen.getByText(MESSAGES.common.save));

    expect(await screen.findByText(MESSAGES.requests.correction.employeesRequired)).toBeInTheDocument();
    expect(mockCreate).not.toHaveBeenCalled();
  });

  it('chưa nhập lý do thì không gửi đơn', async () => {
    renderModal();
    fireEvent.click(screen.getByText(MESSAGES.requests.correction.selectAll));

    fireEvent.click(screen.getByText(MESSAGES.common.save));

    expect(await screen.findByText(MESSAGES.requests.correction.noteRequired)).toBeInTheDocument();
    expect(mockCreate).not.toHaveBeenCalled();
  });

  it('chọn cả tổ rồi gửi: mã nhân viên và giờ vào / ra chung nằm trong nội dung đơn', async () => {
    const onSaved = renderModal();
    fireEvent.click(screen.getByText(MESSAGES.requests.correction.selectAll));
    expect(screen.getByText('Đã chọn 2 nhân viên')).toBeInTheDocument();
    fireEvent.change(screen.getByRole('textbox', { name: MESSAGES.requests.correction.note }), {
      target: { value: 'Quên quẹt thẻ' },
    });

    fireEvent.click(screen.getByText(MESSAGES.common.save));

    await waitFor(() => expect(mockCreate).toHaveBeenCalledTimes(1));
    expect(mockCreate).toHaveBeenCalledWith({
      requestType: 'AttendanceCorrection',
      title: expect.stringContaining('2 người'),
      content: 'Nhân viên: CN001, CN002\nGiờ vào: 07:30\nGiờ ra: 16:30\nGhi chú: Quên quẹt thẻ',
      targetDate: today,
      lines: [],
    });
    await waitFor(() => expect(onSaved).toHaveBeenCalledWith(9));
  });

  it('sửa đơn: điền lại nhân viên, giờ và ghi chú từ nội dung đơn rồi gửi cập nhật', async () => {
    const editing = {
      requestId: 4,
      rowVer: 'AAA=',
      targetDate: '2026-12-18',
      content: 'Nhân viên: CN002\nGiờ vào: 08:00\nGhi chú: Máy lỗi',
    } as RequestDetail;
    const onSaved = renderModal(editing);
    expect(await screen.findByText('Đã chọn 1 nhân viên')).toBeInTheDocument();

    fireEvent.click(screen.getByText(MESSAGES.common.save));

    await waitFor(() => expect(mockUpdate).toHaveBeenCalledTimes(1));
    expect(mockUpdate).toHaveBeenCalledWith(
      expect.objectContaining({
        content: 'Nhân viên: CN002\nGiờ vào: 08:00\nGhi chú: Máy lỗi',
        targetDate: '2026-12-18',
        rowVer: 'AAA=',
      }),
    );
    await waitFor(() => expect(onSaved).toHaveBeenCalledWith(4));
  });
});
