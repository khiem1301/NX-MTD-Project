import { fireEvent, render, screen, within } from '@testing-library/react';
import { PRODUCTION_TEXT } from '../constants';
import { DefectFormModal } from './DefectFormModal';

const mutate = jest.fn();
let limitData: { maxQuantity: number | null; basis: string } | undefined;

jest.mock('@/services/env', () => ({ env: { apiBaseUrl: 'http://localhost' } }));
jest.mock('@/hooks/useAuth', () => ({ useAuth: () => ({ user: { teamId: 5 } }) }));
jest.mock('@/hooks/useHrLookups', () => ({
  useTeamMemberLookup: () => ({
    isLoading: false,
    data: [
      { employeeId: 7, employeeCode: 'CN7', fullName: 'Công nhân 7', role: 'Worker' },
      { employeeId: 8, employeeCode: 'QC8', fullName: 'Kiểm QC 8', role: 'QaQc' },
    ],
  }),
}));
jest.mock('@/hooks/useOrderLookups', () => ({
  useOrderLineLookup: () => ({ isLoading: false, data: [] }),
}));
jest.mock('@/hooks/useLookups', () => ({
  useOrderOptions: () => ({ isLoading: false, data: [] }),
  useWorkDateRange: () => () => false,
}));
jest.mock('../hooks/useAssignments', () => ({
  useAssignableOperations: () => ({ isLoading: false, data: [] }),
}));
jest.mock('../hooks/useDefects', () => ({
  useCreateDefect: () => ({ mutate, isPending: false }),
  useDefectLimit: () => ({ data: limitData }),
}));

const text = PRODUCTION_TEXT.defects.form;

const openModal = () => render(<DefectFormModal open onClose={jest.fn()} />);

const chooseType = async (label: string) => {
  const select = screen.getByLabelText(text.type);
  fireEvent.mouseDown(select);
  const option = await screen.findByTitle(label);
  fireEvent.click(option);
};

describe('DefectFormModal', () => {
  beforeEach(() => {
    mutate.mockReset();
    limitData = undefined;
  });

  it('mặc định là hàng sửa lại: có ô lý do hỏng, không có hướng dẫn nhập sai', () => {
    openModal();

    expect(screen.getByLabelText(text.reason)).toBeInTheDocument();
    expect(screen.queryByLabelText('Hướng dẫn')).not.toBeInTheDocument();
  });

  it('chọn Nhập sai sản lượng: ẩn lý do hỏng, hiện hướng dẫn và ghi chú bắt buộc', async () => {
    openModal();

    await chooseType(PRODUCTION_TEXT.defects.type.OutputErr.text);

    fireEvent.mouseEnter(await screen.findByLabelText('Hướng dẫn'));
    expect(await screen.findByText(text.outputErrorHint)).toBeInTheDocument();
    expect(screen.queryByLabelText(text.reason)).not.toBeInTheDocument();
    expect(screen.getByLabelText(text.outputErrorNote)).toBeInTheDocument();
  });

  it('Nhập sai sản lượng thiếu ghi chú thì báo lỗi và không gọi API', async () => {
    openModal();
    await chooseType(PRODUCTION_TEXT.defects.type.OutputErr.text);

    const dialog = screen.getByRole('dialog');
    fireEvent.click(within(dialog).getByRole('button', { name: 'Lưu' }));

    expect(await screen.findByText(text.outputErrorNoteRequired)).toBeInTheDocument();
    expect(mutate).not.toHaveBeenCalled();
  });
  it('chọn QA/QC làm mất: công đoạn thành mục cố định, chỉ liệt kê QA/QC, ghi chú bắt buộc', async () => {
    openModal();

    await chooseType(PRODUCTION_TEXT.defects.type.QcLoss.text);

    expect(screen.getByDisplayValue(text.qcLossOperation)).toBeDisabled();
    fireEvent.mouseDown(screen.getByLabelText(text.qcLossWorker));
    expect(await screen.findByText('QC8 - Kiểm QC 8')).toBeInTheDocument();
    expect(screen.queryByText('CN7 - Công nhân 7')).not.toBeInTheDocument();
    expect(screen.queryByLabelText(text.reason)).not.toBeInTheDocument();
    expect(screen.getByLabelText(text.qcLossNote)).toBeInTheDocument();
  });
  it('có trần số lượng: hiện trần dưới ô và báo lỗi ngay khi nhập vượt', async () => {
    limitData = { maxQuantity: 30, basis: 'SP hoàn thiện tổ đang giữ' };
    openModal();

    expect(await screen.findByText('Tối đa 30 · SP hoàn thiện tổ đang giữ')).toBeInTheDocument();
    fireEvent.change(screen.getByLabelText(text.qty), { target: { value: '31' } });

    expect(
      await screen.findByText('Vượt trần 30 (SP hoàn thiện tổ đang giữ).'),
    ).toBeInTheDocument();
    expect(mutate).not.toHaveBeenCalled();
  });
});
