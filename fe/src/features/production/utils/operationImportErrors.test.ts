import type { OperationImportRow } from '../types';
import { groupImportErrors } from './operationImportErrors';

const row = (stt: number, action: OperationImportRow['action'], error: string | null) =>
  ({ stt, action, error }) as OperationImportRow;

describe('groupImportErrors', () => {
  it('gom các dòng cùng lý do, giữ STT theo thứ tự, bỏ dòng không lỗi', () => {
    const groups = groupImportErrors([
      row(9, 'Error', 'Bậc 5 chưa có hệ số.'),
      row(10, 'Unchanged', null),
      row(12, 'Error', 'Thiếu bậc.'),
      row(15, 'Error', 'Bậc 5 chưa có hệ số.'),
    ]);

    expect(groups).toEqual([
      { reason: 'Bậc 5 chưa có hệ số.', stts: [9, 15] },
      { reason: 'Thiếu bậc.', stts: [12] },
    ]);
  });

  it('không có dòng lỗi thì trả danh sách rỗng', () => {
    expect(groupImportErrors([row(1, 'New', null)])).toEqual([]);
  });
});
