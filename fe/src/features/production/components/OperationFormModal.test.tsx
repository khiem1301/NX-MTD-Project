import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { OperationFormModal } from './OperationFormModal';
import type { Operation } from '../types';

const mockSave = jest.fn();

jest.mock('../hooks/useOperations', () => ({
  useSaveOperation: () => ({ mutate: mockSave, isPending: false }),
}));
jest.mock('@/hooks/useOrderLookups', () => ({
  useProductComponents: () => ({ data: [], isLoading: false }),
}));

const operation = {
  operationId: 5,
  productId: 1,
  operationCode: 'OP05',
  operationName: 'May tay áo',
  stationSequence: 5,
  skillLevel: 3,
  standardTimeSec: 90,
  teamType: 'Sewing',
  isFinalStep: false,
  status: 'Active',
  groupName: null,
  componentIds: [],
} as unknown as Operation;

const open = (editing: Operation | null) =>
  render(
    <OperationFormModal
      open
      productId={1}
      operation={editing}
      groups={[]}
      hasOtherFinal={false}
      defaults={{ stationSequence: 6, operationCode: 'OP06' }}
      onClose={jest.fn()}
    />,
  );

describe('OperationFormModal', () => {
  beforeEach(() => mockSave.mockClear());

  it('sửa công đoạn: mã, thứ tự, bậc, TG chuẩn chỉ xem; lưu giữ nguyên giá trị cũ (DEV-ALL-216)', async () => {
    open(operation);

    expect(screen.queryByLabelText('Mã công đoạn')).not.toBeInTheDocument();
    expect(screen.queryByLabelText('Bậc (1-9)')).not.toBeInTheDocument();
    expect(screen.getByText('OP05')).toBeInTheDocument();
    fireEvent.change(screen.getByLabelText('Tên công đoạn'), { target: { value: 'May tay' } });
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    await waitFor(() => expect(mockSave).toHaveBeenCalled());
    expect(mockSave.mock.calls[0][0]).toMatchObject({
      operationName: 'May tay',
      operationCode: 'OP05',
      stationSequence: 5,
      skillLevel: 3,
      standardTimeSec: 90,
    });
  });

  it('thêm công đoạn: nhập được mã, bắt buộc bậc và TG chuẩn', async () => {
    open(null);

    expect(screen.getByLabelText('Mã công đoạn')).toHaveValue('OP06');
    fireEvent.change(screen.getByLabelText('Tên công đoạn'), { target: { value: 'Là' } });
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }));

    await waitFor(() =>
      expect(screen.getAllByText('Vui lòng nhập thông tin này.').length).toBeGreaterThan(0),
    );
    expect(mockSave).not.toHaveBeenCalled();
  });
});
