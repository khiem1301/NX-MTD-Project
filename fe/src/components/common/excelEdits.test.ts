import { describeExcelEdits, diffExcelRows, hasExcelEdits, sumExcelEdits } from './excelEdits';

type Row = {
  rowNumber: number;
  parseError?: string | null;
  name: string;
  qty: number | null;
  tags?: string[];
};

const original: Row[] = [
  { rowNumber: 5, parseError: null, name: 'Cổ', qty: 1, tags: ['A'] },
  { rowNumber: 6, parseError: null, name: 'Thân', qty: 2 },
];

describe('diffExcelRows', () => {
  it('giống hệt file thì không có gì khác', () => {
    const diff = diffExcelRows(original, original.map((r) => ({ ...r })));

    expect(hasExcelEdits(diff)).toBe(false);
  });

  it('mỗi trường sửa khác gốc là một ô sửa; sửa lại đúng như file thì hết', () => {
    const diff = diffExcelRows(original, [
      { ...original[0]!, name: 'Cổ áo', qty: 3 },
      { ...original[1]!, name: 'Thân' },
    ]);

    expect(diff).toEqual({ edited: 2, added: 0, removed: 0 });
  });

  it('dòng không có trong file là dòng thêm, dòng của file không còn là dòng xóa', () => {
    const diff = diffExcelRows(original, [
      original[0]!,
      { rowNumber: 99, name: 'Tay', qty: 2 },
      { rowNumber: 100, name: 'Túi', qty: 1 },
    ]);

    expect(diff).toEqual({ edited: 0, added: 2, removed: 1 });
  });

  it('rỗng, null, undefined coi như nhau; số và chữ so theo chữ; mảng so theo nội dung', () => {
    const diff = diffExcelRows(
      [{ rowNumber: 1, name: '', qty: 1, tags: ['A', 'B'] }],
      [{ rowNumber: 1, name: null as unknown as string, qty: '1' as unknown as number, tags: ['A', 'B'] }],
    );

    expect(hasExcelEdits(diff)).toBe(false);
  });

  it('lỗi đọc file (parseError) bị xóa khi sửa dòng không tính là ô sửa; cột ignore cũng bỏ qua', () => {
    const diff = diffExcelRows(
      [{ rowNumber: 1, parseError: 'Sai số', name: 'A', qty: null }],
      [{ rowNumber: 1, parseError: null, name: 'A', qty: null }],
    );
    const ignored = diffExcelRows(original, [{ ...original[0]!, qty: 9 }, original[1]!], ['qty']);

    expect(hasExcelEdits(diff)).toBe(false);
    expect(hasExcelEdits(ignored)).toBe(false);
  });
});

describe('describeExcelEdits / sumExcelEdits', () => {
  it('chỉ nêu phần có thay đổi', () => {
    expect(describeExcelEdits({ edited: 3, added: 0, removed: 2 })).toBe('sửa 3 ô, xóa 2 dòng');
  });

  it('cộng dồn nhiều bảng', () => {
    expect(
      sumExcelEdits({ edited: 1, added: 0, removed: 0 }, { edited: 2, added: 1, removed: 1 }),
    ).toEqual({ edited: 3, added: 1, removed: 1 });
  });
});
