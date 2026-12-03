import { Alert, Button } from 'antd';
import { UndoOutlined } from '@ant-design/icons';
import { MESSAGES } from '@/constants/messages';
import { fill } from '@/utils/format';

const text = MESSAGES.common.rowChanges;

type RowChangeNoticeProps = {
  addedCount: number;
  /** Số dòng của các dòng đã xóa. */
  removed: readonly number[];
  onUndo: () => void;
};

/** DEV-ALL-225: báo số dòng đã thêm / đã xóa trên bảng nhập Excel, kèm nút hoàn tác dòng xóa gần nhất. */
export function RowChangeNotice({ addedCount, removed, onUndo }: RowChangeNoticeProps) {
  if (addedCount === 0 && removed.length === 0) return null;
  const parts = [
    addedCount > 0 && fill(text.added, addedCount),
    removed.length > 0 &&
      fill(text.removed, removed.length, [...removed].sort((a, b) => a - b).join(', ')),
  ];
  return (
    <Alert
      type="info"
      showIcon
      message={parts.filter(Boolean).join(' · ')}
      action={
        removed.length > 0 && (
          <Button size="small" icon={<UndoOutlined />} onClick={onUndo}>
            {text.undo}
          </Button>
        )
      }
    />
  );
}
