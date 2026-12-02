import { fireEvent, render, screen } from '@testing-library/react';
import { Input, Table } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { markEditedColumns } from './editedCells';

type Row = { rowNumber: number; name: string; tags: string[] };

const columns: ColumnsType<Row> = [
  { title: 'Dòng', dataIndex: 'rowNumber' },
  { title: 'Tên', key: 'name', render: (_, r) => <Input value={r.name} onChange={jest.fn()} /> },
  {
    title: 'Nhãn',
    key: 'tags',
    render: (_, r) => (
      <span>
        <Input value={r.tags.join(',')} onChange={jest.fn()} />
      </span>
    ),
  },
];

const original: Row = { rowNumber: 1, name: 'Áo', tags: ['a'] };
const show = (rows: Row[], originals: Row[] = [original]) =>
  render(
    <Table<Row>
      rowKey="rowNumber"
      pagination={false}
      columns={markEditedColumns(columns, new Map(originals.map((r) => [r.rowNumber, r])))}
      dataSource={rows}
    />,
  );

describe('markEditedColumns', () => {
  it('không đánh dấu ô nào khi giá trị giống file', () => {
    const { container } = show([original]);

    expect(container.querySelectorAll('[data-edited="true"]')).toHaveLength(0);
  });

  it('chỉ đánh dấu cam đúng ô đã sửa và gợi ý giá trị gốc', () => {
    const { container } = show([{ ...original, name: 'Quần' }]);

    const marked = container.querySelectorAll('[data-edited="true"]');
    expect(marked).toHaveLength(1);
    expect(marked[0]?.querySelector('input')?.value).toBe('Quần');
  });

  it('rê chuột vào biểu tượng của ô đã sửa mới hiện tooltip giá trị gốc', async () => {
    const { container } = show([{ ...original, name: 'Quần' }]);

    expect(screen.queryByText('Đã sửa so với file Excel. Giá trị gốc: Áo')).not.toBeInTheDocument();
    fireEvent.mouseEnter(container.querySelector('.anticon-edit') as HTMLElement);

    expect(
      await screen.findByText('Đã sửa so với file Excel. Giá trị gốc: Áo'),
    ).toBeInTheDocument();
  });

  it('ô nhập lồng trong phần tử khác vẫn nhận ra thay đổi', () => {
    const { container } = show([{ ...original, tags: ['a', 'b'] }]);

    expect(container.querySelectorAll('[data-edited="true"]')).toHaveLength(1);
  });

  it('xóa trống ô cũng là đã sửa, gốc trống thì ghi (trống)', () => {
    const { container } = show(
      [{ rowNumber: 1, name: 'Áo', tags: ['a'] }],
      [{ rowNumber: 1, name: '', tags: ['a'] }],
    );

    expect(container.querySelectorAll('[data-edited="true"]')).toHaveLength(1);
  });

  it('dòng thêm tay (không có dòng gốc) thì không đánh dấu', () => {
    const { container } = show([{ rowNumber: 9, name: 'Mới', tags: [] }]);

    expect(container.querySelectorAll('[data-edited="true"]')).toHaveLength(0);
  });
});
