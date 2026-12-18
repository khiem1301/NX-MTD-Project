import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { PRODUCTION_TEXT } from '../constants';
import type { Defect } from '../types';
import { ReplacementCuttingModal } from './ReplacementCuttingModal';

const mutate = jest.fn();
const mockUseComponents = jest.fn();

jest.mock('@/hooks/useRequests', () => ({
  useCreateRequest: () => ({ mutate, isPending: false }),
}));
jest.mock('@/hooks/useLookups', () => ({
  useOrderLineComponents: (...args: unknown[]) => mockUseComponents(...args),
}));
jest.mock('@tanstack/react-query', () => ({
  useQueryClient: () => ({ invalidateQueries: jest.fn() }),
}));

const text = PRODUCTION_TEXT.replacement;

const defect = {
  defectRecordId: 21,
  defectCode: 'MAY1-261219-003',
  workDate: '2026-12-19',
  orderId: 3,
  orderCode: 'DH2611-001',
  orderLineId: 44,
  productCode: 'AO-DA-HM',
  operationId: 9,
  quantity: 2,
} as Defect;

const components = [
  { productComponentMaterialId: 1, componentName: 'Thân trước – Da PU đen', piecesPerGarment: 2, ofOperation: true },
  { productComponentMaterialId: 2, componentName: 'Tay – Da PU đen', piecesPerGarment: 2, ofOperation: false },
  { productComponentMaterialId: 3, componentName: 'Cổ – Da PU đen', piecesPerGarment: 1, ofOperation: true },
];

const renderModal = () => render(<ReplacementCuttingModal defect={defect} onClose={jest.fn()} />);

describe('ReplacementCuttingModal', () => {
  beforeEach(() => {
    mutate.mockReset();
    mockUseComponents.mockReset().mockReturnValue({ isLoading: false, data: components });
  });

  it('hỏi chi tiết theo công đoạn của phiếu lỗi', () => {
    renderModal();

    expect(mockUseComponents).toHaveBeenCalledWith(44, 9);
  });

  it('không còn ô ngày cần', () => {
    renderModal();

    expect(screen.queryByText('Ngày cần')).not.toBeInTheDocument();
  });

  it('điền sẵn các chi tiết thuộc công đoạn bị lỗi với số lượng = số hàng đã hủy, gửi đơn không có ngày cần', async () => {
    renderModal();

    expect(await screen.findByText('Thân trước – Da PU đen (×2)')).toBeInTheDocument();
    expect(screen.getByText('Cổ – Da PU đen')).toBeInTheDocument();
    expect(screen.queryByText('Tay – Da PU đen (×2: gồm tay trái + tay phải)')).not.toBeInTheDocument();

    fireEvent.click(screen.getByText(text.submit));

    await waitFor(() => expect(mutate).toHaveBeenCalledTimes(1));
    const body = mutate.mock.calls[0]![0] as { targetDate: unknown; lines: { productComponentMaterialId: number; quantity: number }[] };
    expect(body.targetDate).toBeUndefined();
    expect(body.lines.map((l) => [l.productComponentMaterialId, l.quantity])).toEqual([
      [1, 2],
      [3, 2],
    ]);
  });

  it('công đoạn không gắn chi tiết nào thì để một dòng trống cho tổ trưởng tự chọn', async () => {
    mockUseComponents.mockReturnValue({
      isLoading: false,
      data: components.map((c) => ({ ...c, ofOperation: false })),
    });
    renderModal();

    fireEvent.click(screen.getByText(text.submit));

    expect(await screen.findByText(text.panelRequired)).toBeInTheDocument();
    expect(mutate).not.toHaveBeenCalled();
  });
});
