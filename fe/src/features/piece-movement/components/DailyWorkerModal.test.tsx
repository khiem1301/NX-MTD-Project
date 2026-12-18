import { fireEvent, render, screen } from '@testing-library/react';
import type { DailyAllocationRow } from '../types';
import type { DailyWorker } from '../utils/dailyBoard';
import { DailyWorkerModal } from './DailyWorkerModal';

jest.mock('../hooks/usePieceMovement', () => ({
  useSaveDaily: () => ({ mutate: jest.fn(), isPending: false }),
}));

/** Giao 100, công nhân đã làm 50, tổ không còn gì để giao thêm. */
const row: DailyAllocationRow = {
  workerId: 1,
  workerCode: 'CN1',
  workerName: 'Mai',
  orderLineId: 1,
  orderCode: 'DH1',
  productCode: 'AO',
  color: 'Đen',
  sizeCode: 'M',
  operationId: 11,
  operationCode: 'OP11',
  operationName: 'Lắp lót vào áo',
  groupName: 'Lót',
  isAssigned: true,
  carriedQty: 0,
  allocatedQty: 100,
  outputQty: 50,
  remainingQty: 50,
  unallocatedQty: 0,
  previousQty: 0,
  unitRate: 1926,
  rateApproved: true,
  pendingQty: 0,
  components: [],
};

const worker: DailyWorker = {
  workerId: 1,
  label: 'CN1 - Mai',
  rows: [row],
  operationCount: 1,
  carriedQty: 0,
  allocatedQty: 100,
  pendingQty: 0,
  outputQty: 50,
  remainingQty: 50,
};

const renderModal = () =>
  render(
    <DailyWorkerModal
      worker={worker}
      workDate="2026-12-18"
      canEdit
      operations={[]}
      onClose={jest.fn()}
    />,
  );

const input = () => screen.getByLabelText('Số lần giao OP11');
const saveButton = () => screen.getByRole('button', { name: /Lưu/ });

describe('DailyWorkerModal — hạ số giao xuống dưới số công nhân đã làm', () => {
  it('giữ nguyên số gõ, báo lỗi dưới ô và khóa nút Lưu thay vì tự nhảy về số đã làm', () => {
    renderModal();

    fireEvent.change(input(), { target: { value: '40' } });
    fireEvent.blur(input());

    expect(input()).toHaveValue('40');
    expect(screen.getByText(/Tối thiểu 50/)).toBeInTheDocument();
    expect(saveButton()).toBeDisabled();
  });

  it('hạ đúng bằng số đã làm thì hợp lệ, hiện ô lý do và hết lỗi', () => {
    renderModal();

    fireEvent.change(input(), { target: { value: '50' } });
    fireEvent.blur(input());

    expect(input()).toHaveValue('50');
    expect(screen.queryByText(/Tối thiểu 50/)).not.toBeInTheDocument();
    expect(screen.getByText(/Lý do hạ số giao/)).toBeInTheDocument();
  });
});
