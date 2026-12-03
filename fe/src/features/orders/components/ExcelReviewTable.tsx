import { Button, Space, Table, theme } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import { PlusOutlined } from '@ant-design/icons';
import { MESSAGES } from '@/constants/messages';
import { markEditedColumns, useOriginalRows } from '@/components/common/editedCells';
import type { RowState } from '../utils/excelReview';

const text = MESSAGES.orders.excelReview;
const TABLE_HEIGHT = 380;

type ExcelReviewTableProps<R extends { rowNumber: number }> = {
  rows: R[];
  /** Dòng gốc đọc từ file Excel: ô nào sửa khác gốc thì đánh dấu tím. */
  original?: readonly R[];
  columns: ColumnsType<R>;
  stateOf: (row: R) => RowState;
  onlyErrors: boolean;
  onAdd: () => void;
  /** Tắt nút Thêm dòng (vd bảng Mã hàng chỉ nhận một dòng). */
  addDisabled?: boolean;
};

/** DEV-ALL-122: một bảng sửa được của popup kiểm tra Excel — dòng lỗi nền đỏ, dòng dùng NVL chưa có nền vàng, nút Thêm dòng. */
export function ExcelReviewTable<R extends { rowNumber: number }>({
  rows,
  original,
  columns,
  stateOf,
  onlyErrors,
  onAdd,
  addDisabled = false,
}: ExcelReviewTableProps<R>) {
  const { token } = theme.useToken();
  const originals = useOriginalRows(original);
  const background: Partial<Record<RowState, string>> = {
    error: token.colorErrorBg,
    newMaterial: token.colorWarningBg,
  };
  return (
    <Space direction="vertical" size={8} style={{ width: '100%' }}>
      <Table<R>
        rowKey="rowNumber"
        size="small"
        pagination={false}
        columns={markEditedColumns(columns, originals)}
        dataSource={onlyErrors ? rows.filter((r) => stateOf(r) === 'error') : rows}
        locale={{ emptyText: text.noRows }}
        scroll={{ x: 'max-content', y: TABLE_HEIGHT }}
        onRow={(r) => {
          const color = background[stateOf(r)];
          return { style: color ? { background: color } : undefined };
        }}
      />
      <Button icon={<PlusOutlined />} size="small" disabled={addDisabled} onClick={onAdd}>
        {text.addRow}
      </Button>
    </Space>
  );
}
