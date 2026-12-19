import { fireEvent, render, screen } from '@testing-library/react';
import { RequestFilters } from './RequestFilters';

jest.mock('@/components/common/DebouncedSearch', () => ({ DebouncedSearch: () => null }));

describe('RequestFilters: lọc theo người xử lý của Admin (DEV-ALL-252)', () => {
  it('không phải Admin thì không có bộ lọc người xử lý', () => {
    render(<RequestFilters inbox value={{}} onChange={jest.fn()} />);

    expect(screen.queryByText('Người xử lý: Tất cả')).not.toBeInTheDocument();
  });

  it('Admin chọn "Tôi (Admin) cần xử lý" thì lọc theo Me', () => {
    const onChange = jest.fn();
    render(<RequestFilters inbox adminHandledBy value={{}} onChange={onChange} />);

    fireEvent.mouseDown(screen.getByText('Người xử lý: Tất cả'));
    fireEvent.click(screen.getByText('Tôi (Admin) cần xử lý'));

    expect(onChange).toHaveBeenCalledWith({ handledBy: 'Me' });
  });

  it('Admin chọn "Vai trò khác xử lý" thì lọc theo Others', () => {
    const onChange = jest.fn();
    render(<RequestFilters inbox adminHandledBy value={{}} onChange={onChange} />);

    fireEvent.mouseDown(screen.getByText('Người xử lý: Tất cả'));
    fireEvent.click(screen.getByText('Vai trò khác xử lý'));

    expect(onChange).toHaveBeenCalledWith({ handledBy: 'Others' });
  });

  it('đang lọc Others mà chọn lại Tất cả thì bỏ lọc', () => {
    const onChange = jest.fn();
    render(
      <RequestFilters inbox adminHandledBy value={{ handledBy: 'Others' }} onChange={onChange} />,
    );

    fireEvent.mouseDown(screen.getByText('Vai trò khác xử lý'));
    fireEvent.click(screen.getByText('Tất cả', { selector: '.ant-select-item-option-content' }));

    expect(onChange).toHaveBeenCalledWith({ handledBy: undefined });
  });
});
