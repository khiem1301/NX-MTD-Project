import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import type { QcBatch, QcRole } from '../types';
import { QcEditModal } from './QcEditModal';

const mockUpdate = jest.fn();

jest.mock('../hooks/useQcBatches', () => ({
  useUpdateQcBatch: () => ({ mutate: mockUpdate, isPending: false }),
}));

const batch = {
  qcBatchId: 7,
  finishedQty: 10,
  canEdit: true,
  rowVer: 'AAA=',
} as unknown as QcBatch;

const open = (role: QcRole) =>
  render(<QcEditModal role={role} batch={batch} onClose={jest.fn()} />);

describe('QcEditModal — sửa số hàng đạt phải ghi lý do', () => {
  beforeEach(() => mockUpdate.mockClear());

  it.each(['qa-qc', 'manager'] as const)('%s: luôn có ô lý do, kể cả khi còn trong hạn sửa', (role) => {
    open(role);

    expect(screen.getByLabelText('Lý do sửa (bắt buộc)')).toBeInTheDocument();
  });

  it('chưa nhập lý do thì không gọi lưu, báo cần nhập', async () => {
    open('qa-qc');

    fireEvent.change(screen.getByLabelText('Số hàng đạt'), { target: { value: '8' } });
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    await waitFor(() => expect(screen.getAllByText(/lý do/i).length).toBeGreaterThan(1));
    expect(mockUpdate).not.toHaveBeenCalled();
  });

  it('nhập lý do thì gửi kèm số mới và lý do đã bỏ khoảng trắng đầu cuối', async () => {
    open('qa-qc');

    fireEvent.change(screen.getByLabelText('Số hàng đạt'), { target: { value: '8' } });
    fireEvent.change(screen.getByLabelText('Lý do sửa (bắt buộc)'), {
      target: { value: '  Đếm lại  ' },
    });
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    await waitFor(() => expect(mockUpdate).toHaveBeenCalled());
    expect(mockUpdate.mock.calls[0]![0]).toEqual({
      id: 7,
      body: { finishedQty: 8, reason: 'Đếm lại', rowVer: 'AAA=' },
    });
  });

  it('nhập 0 thì giữ nguyên 0 khi rời ô, báo lỗi và không lưu', async () => {
    open('qa-qc');
    const qty = screen.getByLabelText('Số hàng đạt');

    fireEvent.focus(qty);
    fireEvent.change(qty, { target: { value: '0' } });
    fireEvent.blur(qty);

    expect(await screen.findByText('Số hàng đạt phải lớn hơn 0.')).toBeInTheDocument();
    expect(qty).toHaveValue('0');
    expect(screen.getByRole('button', { name: 'Lưu' })).toBeDisabled();
    expect(mockUpdate).not.toHaveBeenCalled();
  });
});
