import { Button, Space } from 'antd';
import { ApartmentOutlined, PlusOutlined, UploadOutlined } from '@ant-design/icons';
import { PRODUCTION_TEXT } from '../constants';

const text = PRODUCTION_TEXT.operations;

type OperationPageActionsProps = {
  onManageGroups: () => void;
  onImport: () => void;
  onAdd: () => void;
};

/** Các nút đầu màn công đoạn của Kế toán, chỉ dùng được khi đã chọn mã hàng. */
export function OperationPageActions({
  onManageGroups,
  onImport,
  onAdd,
}: OperationPageActionsProps) {
  return (
    <Space wrap>
      <Button icon={<ApartmentOutlined />} onClick={onManageGroups}>
        {text.manageGroups}
      </Button>
      <Button icon={<UploadOutlined />} onClick={onImport}>
        {text.importExcel}
      </Button>
      <Button type="primary" icon={<PlusOutlined />} onClick={onAdd}>
        {text.add}
      </Button>
    </Space>
  );
}
