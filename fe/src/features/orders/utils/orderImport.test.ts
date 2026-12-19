import type { OrderImportRow } from '../types';
import { newBlock, type ProductBlock } from './orderGrid';
import {
  acceptMissingProduct,
  acceptStagedProducts,
  countImportEdits,
  mergeOrderImport,
} from './orderImport';
import type { OrderImportPreview } from '../types';

const row = (over: Partial<OrderImportRow>): OrderImportRow => ({
  rowNumber: 4,
  productCode: 'AO01',
  productId: 1,
  color: 'Đen',
  cmtUnitPrice: 25000,
  quantities: [],
  error: null,
  ...over,
});

const existing: ProductBlock = {
  key: 'b1',
  productId: 1,
  cmtUnitPrice: 20000,
  sizes: ['S', 'M'],
  rows: [
    {
      key: 'r1',
      color: 'Đen',
      cells: { S: { orderLineId: 11, qty: 5 }, M: { orderLineId: 12, qty: 7 } },
    },
  ],
};

describe('countImportEdits (DEV-ALL-251)', () => {
  const apply = () =>
    mergeOrderImport(
      [existing],
      [row({ color: 'Đen', quantities: [{ sizeCode: 'S', qty: 100 }] })],
    );

  it('chưa sửa gì sau khi áp dụng file thì không có chỗ nào khác', () => {
    const { blocks, baseline } = apply();

    expect(countImportEdits(blocks, baseline)).toEqual({ edited: 0, added: 0, removed: 0 });
  });

  it('đếm ô màu và số lượng sửa khác file', () => {
    const { blocks, baseline } = apply();
    const edited = blocks.map((b) => ({
      ...b,
      rows: b.rows.map((r) => ({
        ...r,
        color: 'Xanh',
        cells: { ...r.cells, S: { ...r.cells.S!, qty: 90 } },
      })),
    }));

    expect(countImportEdits(edited, baseline)).toEqual({ edited: 2, added: 0, removed: 0 });
  });

  it('dòng màu của file bị xóa khỏi form thì tính là dòng xóa; không có file áp dụng thì không so', () => {
    const { blocks, baseline } = apply();
    const emptied = blocks.map((b) => ({ ...b, rows: [] }));

    expect(countImportEdits(emptied, baseline)).toEqual({ edited: 0, added: 0, removed: 1 });
    expect(countImportEdits(blocks, {})).toEqual({ edited: 0, added: 0, removed: 0 });
  });
});

describe('mergeOrderImport', () => {
  it('ghi đè size trong file của màu đã có, giữ size khác và orderLineId; thêm màu mới, đổi đơn giá', () => {
    const { blocks } = mergeOrderImport(
      [existing],
      [
        row({
          color: 'đen',
          quantities: [
            { sizeCode: 'S', qty: 100 },
            { sizeCode: 'L', qty: 3 },
          ],
        }),
        row({ color: 'Vàng', quantities: [{ sizeCode: 'M', qty: 9 }] }),
      ],
    );

    const block = blocks[0]!;
    expect(block.cmtUnitPrice).toBe(25000);
    expect(block.sizes).toEqual(['S', 'M', 'L']);
    expect(block.rows[0]!.cells).toEqual({
      S: { orderLineId: 11, qty: 100 },
      M: { orderLineId: 12, qty: 7 },
      L: { orderLineId: null, qty: 3 },
    });
    expect(block.rows[1]!.color).toBe('Vàng');
  });

  it('mã hàng chưa có thì thêm khối mới, bỏ khối trống và bỏ dòng lỗi', () => {
    const { blocks, labels } = mergeOrderImport(
      [newBlock()],
      [
        row({
          productId: 2,
          productCode: 'QU02',
          quantities: [{ sizeCode: 'M', qty: 4 }],
        }),
        row({ productId: null, error: 'Mã hàng không có', productCode: 'XX' }),
      ],
    );

    expect(blocks).toHaveLength(1);
    expect(blocks[0]!.productId).toBe(2);
    expect(labels).toEqual({ 2: 'QU02' });
  });
});

describe('acceptMissingProduct', () => {
  const preview: OrderImportPreview = {
    sizeColumns: ['M'],
    validCount: 0,
    errorCount: 2,
    duplicateCount: 0,
    rows: [
      row({
        productId: null,
        productCode: 'ao-moi',
        error: 'Mã hàng "ao-moi" không có trong danh mục.',
        missingProduct: true,
        quantities: [{ sizeCode: 'M', qty: 4 }],
      }),
      row({
        rowNumber: 5,
        productId: null,
        productCode: 'XX',
        error: 'Số lượng không hợp lệ',
        missingProduct: false,
      }),
    ],
  };

  it('gắn mã tạm cho dòng chỉ thiếu mã hàng, giữ dòng lỗi khác', () => {
    const next = acceptMissingProduct(preview, 'AO-MOI', -1);

    expect(next.rows[0]).toMatchObject({ productId: -1, error: null, missingProduct: false });
    expect(next.rows[1]!.productId).toBeNull();
    expect(next.validCount).toBe(1);
    expect(next.errorCount).toBe(1);
  });

  it('mã đã khai trên form đơn được nhận luôn, không còn trong danh sách cần tạo', () => {
    const next = acceptStagedProducts(preview, { 'AO-MOI': -3 });

    expect(next.rows[0]).toMatchObject({ productId: -3, error: null, missingProduct: false });
    expect(next.rows.some((r) => r.missingProduct)).toBe(false);
    expect(next.validCount).toBe(1);
  });
});

describe('mergeOrderImport — size không có trong file', () => {
  it('khối mới: size file không nhập ghi 0 (không để trống), size có số lượng giữ đúng số', () => {
    const { blocks } = mergeOrderImport(
      [],
      [
        row({ color: 'Trắng', quantities: [{ sizeCode: 'S', qty: 10 }] }),
        row({ rowNumber: 5, color: 'Đen', quantities: [{ sizeCode: 'M', qty: 4 }] }),
      ],
    );
    const [block] = blocks;
    expect(block?.sizes).toEqual(['S', 'M']);
    const cellsOf = (color: string) =>
      Object.fromEntries(
        Object.entries(block!.rows.find((r) => r.color === color)!.cells).map(([k, c]) => [
          k,
          c.qty,
        ]),
      );
    expect(cellsOf('Trắng')).toEqual({ S: 10, M: 0 });
    expect(cellsOf('Đen')).toEqual({ S: 0, M: 4 });
  });

  it('màu đã có: ô đã có số lượng giữ nguyên, ô trống mới ghi 0', () => {
    const block: ProductBlock = {
      ...existing,
      sizes: ['S', 'M', 'L'],
      rows: [{ key: 'r1', color: 'Đen', cells: { S: { orderLineId: 11, qty: 5 } } }],
    };
    const { blocks } = mergeOrderImport(
      [block],
      [row({ quantities: [{ sizeCode: 'M', qty: 2 }] })],
    );
    const cells = blocks[0]!.rows[0]!.cells;
    expect(cells.S).toEqual({ orderLineId: 11, qty: 5 });
    expect(cells.M?.qty).toBe(2);
    expect(cells.L?.qty).toBe(0);
  });
});

describe('mergeOrderImport — giá trị gốc từ file (để đánh dấu ô sửa khác Excel)', () => {
  it('dòng màu đã có: gốc là số lượng file ghi và size được điền 0; size cũ file không đụng tới thì không so', () => {
    const block: ProductBlock = {
      ...existing,
      sizes: ['S', 'M', 'L'],
      rows: [{ key: 'r1', color: 'Đen', cells: { S: { orderLineId: 11, qty: 5 } } }],
    };
    const { baseline } = mergeOrderImport(
      [block],
      [row({ quantities: [{ sizeCode: 'M', qty: 2 }] })],
    );
    expect(baseline).toEqual({ r1: { color: 'Đen', qty: { M: 2, L: 0 } } });
  });

  it('dòng màu mới: gốc theo khóa dòng mới, size file không có là 0', () => {
    const { blocks, baseline } = mergeOrderImport(
      [],
      [
        row({ color: 'Trắng', quantities: [{ sizeCode: 'S', qty: 10 }] }),
        row({ rowNumber: 5, color: 'Đen', quantities: [{ sizeCode: 'M', qty: 4 }] }),
      ],
    );
    const white = blocks[0]!.rows.find((r) => r.color === 'Trắng')!;
    expect(baseline[white.key]).toEqual({ color: 'Trắng', qty: { S: 10, M: 0 } });
  });
});
