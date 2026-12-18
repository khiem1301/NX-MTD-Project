import { render, screen } from '@testing-library/react';
import { fireEvent, waitFor } from '@testing-library/react';
import { confirmIfExcelEdited, withExcelEdits } from './confirmExcelEdits';

const lastButton = (name: string) => {
  const buttons = screen.getAllByRole('button', { name });
  return buttons[buttons.length - 1] as Element;
};

describe('confirmIfExcelEdited (DEV-ALL-251)', () => {
  it('không có chỗ nào khác file thì lưu luôn, không hỏi', () => {
    const onOk = jest.fn();

    confirmIfExcelEdited({ edited: 0, added: 0, removed: 0 }, onOk);

    expect(onOk).toHaveBeenCalledTimes(1);
    expect(screen.queryByText('Vẫn lưu')).toBeNull();
  });

  it('có chỗ khác file thì nêu số ô / dòng và chỉ lưu khi xác nhận', async () => {
    const onOk = jest.fn();

    confirmIfExcelEdited({ edited: 3, added: 1, removed: 0 }, onOk);

    expect(await screen.findByText(/bạn đã sửa 3 ô, thêm 1 dòng/)).toBeInTheDocument();
    expect(onOk).not.toHaveBeenCalled();
    fireEvent.click(lastButton('Vẫn lưu'));
    await waitFor(() => expect(onOk).toHaveBeenCalledTimes(1));
  });
});

describe('withExcelEdits', () => {
  it('không khác file thì giữ nguyên nội dung hộp xác nhận', () => {
    expect(withExcelEdits({ edited: 0, added: 0, removed: 0 }, 'Nội dung')).toBe('Nội dung');
  });

  it('khác file thì thêm khung cảnh báo trước nội dung', () => {
    render(<div>{withExcelEdits({ edited: 0, added: 0, removed: 2 }, 'Nội dung')}</div>);

    expect(screen.getByText(/bạn đã xóa 2 dòng/)).toBeInTheDocument();
    expect(screen.getByText('Nội dung')).toBeInTheDocument();
  });
});
