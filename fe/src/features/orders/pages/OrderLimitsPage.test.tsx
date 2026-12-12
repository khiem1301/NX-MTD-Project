import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MESSAGES } from '@/constants/messages';
import { fill } from '@/utils/format';
import { OrderLimitsPage } from './OrderLimitsPage';

const mutate = jest.fn();
const data = {
  maxQtyPerSize: 1_000_000,
  maxUnitPrice: 100_000_000,
  systemMaxQtyPerSize: 1_000_000,
  systemMaxUnitPrice: 100_000_000,
};
jest.mock('../hooks/useOrderLimits', () => ({
  useOrderLimits: () => ({ data, error: null, isLoading: false, refetch: jest.fn() }),
  useSaveOrderLimits: () => ({ mutate, isPending: false }),
}));

const text = MESSAGES.orders.limits;
const qtyInput = () => screen.getByLabelText(text.maxQtyPerSize);
const submit = () => fireEvent.click(screen.getByRole('button', { name: text.save }));

describe('OrderLimitsPage', () => {
  beforeEach(() => mutate.mockClear());

  it('hiện số trần đang áp dụng', () => {
    render(<OrderLimitsPage />);

    expect(qtyInput()).toHaveValue('1.000.000');
    expect(screen.getByLabelText(text.maxUnitPrice)).toHaveValue('100.000.000');
  });

  it.each(['0', '', '1000001'])('không lưu khi trần số lượng là "%s"', async (value) => {
    render(<OrderLimitsPage />);

    fireEvent.change(qtyInput(), { target: { value } });
    submit();

    expect(await screen.findByText(fill(text.outOfRange, '1.000.000'))).toBeInTheDocument();
    expect(mutate).not.toHaveBeenCalled();
  });

  it('lưu số hợp lệ', async () => {
    render(<OrderLimitsPage />);

    fireEvent.change(qtyInput(), { target: { value: '500' } });
    submit();

    await waitFor(() =>
      expect(mutate).toHaveBeenCalledWith({
        maxQtyPerSize: 500,
        maxUnitPrice: 100_000_000,
      }),
    );
  });
});
