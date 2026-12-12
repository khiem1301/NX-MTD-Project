import { render, screen } from '@testing-library/react';
import dayjs from 'dayjs';
import { OperationImportOptions } from './OperationImportOptions';
import type { OperationImportPreview } from '../types';

// Cảnh báo giá gọi máy chủ riêng, không thuộc phạm vi test này.
jest.mock('./RateBudgetAlert', () => ({ RateBudgetAlert: () => null }));

const data = {
  sheetName: 'Công đoạn',
  sheetNames: ['Công đoạn'],
  productHasFinalStep: true,
} as OperationImportPreview;

const open = (totalPrice: number | null, preview: OperationImportPreview = data) =>
  render(
    <OperationImportOptions
      data={preview}
      productId={1}
      totalPrice={totalPrice}
      effectiveDate={dayjs('2026-12-01')}
      submitRates
      finalStt={undefined}
      finalOptions={[]}
      onSheetChange={jest.fn()}
      onFinalSttChange={jest.fn()}
      onTotalPriceChange={jest.fn()}
      onEffectiveDateChange={jest.fn()}
      onSubmitRatesChange={jest.fn()}
    />,
  );

describe('OperationImportOptions', () => {
  it.each([null, 0])('giá tổng %s: báo bắt buộc nhập ngay dưới ô', (value) => {
    open(value);

    expect(screen.getByRole('alert')).toHaveTextContent('Bắt buộc nhập giá tổng lớn hơn 0.');
    expect(screen.getByRole('spinbutton')).toHaveAttribute('aria-required', 'true');
  });

  it('mã hàng chưa có công đoạn cuối thì bắt buộc chọn', () => {
    open(32727, { ...data, productHasFinalStep: false });

    expect(screen.getByRole('alert')).toHaveTextContent('Bắt buộc chọn công đoạn cuối.');
  });

  it('đã nhập giá tổng hợp lệ thì hết báo lỗi', () => {
    open(32727);

    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });
});
