import { render, screen } from '@testing-library/react';
import type { BreakEvenResultItem, BreakEvenRow } from '../types';
import { BreakEvenDetailModal } from './BreakEvenDetailModal';

const base: BreakEvenResultItem = {
  breakEvenResultId: 1,
  periodId: 1,
  periodMonth: '2026-10',
  productId: 1,
  productCode: 'AO01',
  allocationBasis: 'Output',
  finishedQty: 100,
  cmtUnitPrice: 100000,
  revenue: 10000000,
  variableCost: 2000000,
  allocatedFixedCost: 1000000,
  breakEvenQty: 12.5,
  percentReached: 800,
  surplusValue: 7000000,
  isAtRisk: false,
  calculatedAt: '2026-11-24T09:15:00',
  atRiskWarning: null,
  sharePct: 66.67,
};

const row = (result: BreakEvenResultItem): BreakEvenRow => ({
  key: 'k',
  calculatedAt: base.calculatedAt,
  productId: 1,
  productCode: 'AO01',
  finishedQty: 100,
  cmtUnitPrice: 100000,
  revenue: 10000000,
  variableCost: 2000000,
  result,
});

describe('BreakEvenDetailModal', () => {
  it('hiện tỉ lệ chia, định phí được chia và thặng dư của mã hàng', () => {
    render(<BreakEvenDetailModal row={row(base)} onClose={jest.fn()} />);

    expect(screen.getByText('66.67%')).toBeInTheDocument();
    expect(screen.getByText(/doanh thu − biến phí − định phí được chia/)).toBeInTheDocument();
    expect(screen.queryByText(/Theo giờ công/)).not.toBeInTheDocument();
  });

  it('đơn giá không vượt biến phí: báo không đạt được hòa vốn', () => {
    render(
      <BreakEvenDetailModal
        row={row({ ...base, breakEvenQty: null, percentReached: null })}
        onClose={jest.fn()}
      />,
    );

    expect(screen.getByText(/Không đạt được/)).toBeInTheDocument();
  });
});
