import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { ProductRateModal } from './ProductRateModal';

const mockSave = jest.fn();

jest.mock('../hooks/useProductRates', () => ({
  useSetProductRate: () => ({ mutate: mockSave, isPending: false }),
}));

// Không vượt mức trả công: lưu luôn.
jest.mock('../hooks/useConfirmRateBudget', () => ({
  useConfirmRateBudget: () => (_productId: number, _total: number, onConfirm: () => void) =>
    onConfirm(),
}));

const open = () => render(<ProductRateModal productId={7} productLabel="AO" onClose={jest.fn()} />);
const priceInput = () => screen.getByLabelText('Giá tổng của toàn bộ công đoạn (đ)');
const save = () => fireEvent.click(screen.getByRole('button', { name: 'Lưu' }));

describe('ProductRateModal', () => {
  beforeEach(() => mockSave.mockClear());

  it('chưa nhập giá tổng thì báo lỗi, không gửi', async () => {
    open();

    save();

    expect(await screen.findByText('Nhập giá tổng lớn hơn 0.')).toBeInTheDocument();
    expect(mockSave).not.toHaveBeenCalled();
  });

  it('gửi giá tổng của mã hàng, mặc định gửi Admin duyệt luôn', async () => {
    open();

    fireEvent.change(priceInput(), { target: { value: '32727' } });
    save();

    await waitFor(() => expect(mockSave).toHaveBeenCalled());
    expect(mockSave.mock.calls[0][0].body).toMatchObject({
      productId: 7,
      totalPrice: 32727,
      submit: true,
    });
  });
});
