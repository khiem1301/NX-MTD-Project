import { fireEvent, render, screen } from '@testing-library/react';
import type { ProductRate } from '../types';
import { ProductRateList } from './ProductRateList';

const rate = (over: Partial<ProductRate> = {}): ProductRate => ({
  productId: 7,
  productCode: 'AO-01',
  effectiveDate: '2026-12-01',
  status: 'PendingApproval',
  operationCount: 3,
  totalRate: 9000,
  submittedAt: null,
  approvedAt: null,
  approvalNote: null,
  rejectReason: null,
  ...over,
});
let mockItems: ProductRate[] = [];
const mockRoles: string[] = [];

jest.mock('../hooks/useProductRates', () => ({
  useProductRates: (role: string) => {
    mockRoles.push(role);
    return {
      data: { items: mockItems, page: 1, pageSize: 20, totalItems: mockItems.length },
      isFetching: false,
      error: null,
    };
  },
  useSubmitProductRate: () => ({ mutate: jest.fn() }),
  useApproveProductRate: () => ({ mutate: jest.fn(), isPending: false }),
  useRejectProductRate: () => ({ mutate: jest.fn(), isPending: false }),
}));
jest.mock('./ProductSelect', () => ({ ProductSelect: () => null }));

describe('ProductRateList', () => {
  beforeEach(() => {
    mockRoles.length = 0;
    mockItems = [rate(), rate({ productId: 8, productCode: 'QUAN-02', status: 'Draft' })];
  });

  it('Admin: duyệt / từ chối bảng chờ duyệt ngay trên dòng; bấm con mắt mở mã hàng', () => {
    const onOpen = jest.fn();
    render(<ProductRateList role="admin" onOpenProduct={onOpen} />);

    expect(mockRoles).toContain('admin');
    expect(screen.getByRole('button', { name: 'Duyệt' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Từ chối' })).toBeInTheDocument();
    fireEvent.click(screen.getAllByRole('button', { name: 'Xem đơn giá từng công đoạn' })[0]!);
    expect(onOpen).toHaveBeenCalledWith(7);
  });

  it('Kế toán: gửi duyệt bảng Nháp, không có nút duyệt / từ chối', () => {
    render(<ProductRateList role="accountant" onOpenProduct={jest.fn()} />);

    expect(mockRoles).toContain('accountant');
    expect(screen.getByRole('button', { name: 'Gửi duyệt' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Duyệt' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Từ chối' })).not.toBeInTheDocument();
  });
});
