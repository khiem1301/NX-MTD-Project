import { PlusOutlined } from '@ant-design/icons';
import { message, Upload, type UploadFile } from 'antd';
import { ATTACHMENT_ACCEPT, MAX_ATTACHMENT_BYTES } from '@/constants/attachments';
import { MESSAGES } from '@/constants/messages';
import { MAX_RECEIPT_PHOTOS } from '../constants';

type ReceiptPhotoPickerProps = {
  value?: UploadFile[];
  onChange?: (files: UploadFile[]) => void;
};

/** Chọn ảnh chứng từ trước khi lưu phiếu (dùng trong Form.Item): file giữ ở client, tải lên sau khi phiếu được tạo. */
export function ReceiptPhotoPicker({ value = [], onChange }: ReceiptPhotoPickerProps) {
  return (
    <Upload
      listType="picture-card"
      accept={ATTACHMENT_ACCEPT}
      fileList={value}
      beforeUpload={(f) => {
        if (f.size > MAX_ATTACHMENT_BYTES) {
          void message.error(MESSAGES.attachments.tooLarge);
          return Upload.LIST_IGNORE;
        }
        return false;
      }}
      onChange={({ fileList }) => onChange?.(fileList.slice(0, MAX_RECEIPT_PHOTOS))}
    >
      {value.length < MAX_RECEIPT_PHOTOS && (
        <div>
          <PlusOutlined />
          <div style={{ marginTop: 4 }}>{MESSAGES.attachments.add}</div>
        </div>
      )}
    </Upload>
  );
}
