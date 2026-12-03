import { useState, type Key } from 'react';
import type { TableProps } from 'antd';

/**
 * Bảng có dòng mở rộng (nút +) chỉ mở chi tiết của một dòng một lúc: mở dòng khác thì dòng trước tự đóng. Mỗi bảng (kể cả bảng
 * lồng bên trong) giữ riêng. Bảng không có `expandedRowRender`, hoặc tự điều khiển `expandedRowKeys`, thì giữ nguyên.
 */
export function useSingleExpand<T>(expandable: TableProps<T>['expandable']) {
  const [keys, setKeys] = useState<readonly Key[]>([]);
  if (!expandable?.expandedRowRender || expandable.expandedRowKeys) return expandable;
  return {
    ...expandable,
    expandedRowKeys: keys,
    onExpandedRowsChange: (next: readonly Key[]) => {
      // antd nối dòng vừa mở vào cuối danh sách; khi đóng thì danh sách không còn dòng đó.
      const single = next.slice(-1);
      setKeys(single);
      expandable.onExpandedRowsChange?.(single);
    },
  };
}
