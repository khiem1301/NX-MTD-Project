import { act, render, renderHook, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { RowChangeNotice } from './RowChangeNotice';
import { insertByNumber, useRowChanges } from './rowChanges';

describe('RowChangeNotice (DEV-ALL-225)', () => {
  it('không đổi gì thì không hiện', () => {
    const { container } = render(
      <RowChangeNotice addedCount={0} removed={[]} onUndo={jest.fn()} />,
    );
    expect(container).toBeEmptyDOMElement();
  });

  it('báo số dòng thêm, số dòng xóa và hoàn tác được', async () => {
    const onUndo = jest.fn();
    render(<RowChangeNotice addedCount={1} removed={[5, 3]} onUndo={onUndo} />);
    expect(screen.getByText('Đã thêm 1 dòng · Đã xóa 2 dòng (dòng 3, 5)')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: /Hoàn tác xóa/ }));
    expect(onUndo).toHaveBeenCalled();
  });

  it('lấy lại dòng xóa gần nhất và chèn đúng vị trí', () => {
    const { result } = renderHook(() => useRowChanges<{ rowNumber: number }>());
    act(() => result.current.markRemoved({ rowNumber: 3 }));
    act(() => result.current.markRemoved({ rowNumber: 2 }));
    let taken: { rowNumber: number } | undefined;
    act(() => {
      taken = result.current.takeRemoved();
    });
    expect(taken).toEqual({ rowNumber: 2 });
    expect(result.current.removed).toEqual([{ rowNumber: 3 }]);
    expect(insertByNumber([{ rowNumber: 1 }, { rowNumber: 4 }], { rowNumber: 2 })).toEqual([
      { rowNumber: 1 },
      { rowNumber: 2 },
      { rowNumber: 4 },
    ]);
  });
});
