import type { UploadFile } from 'antd';
import { MESSAGES } from '@/constants/messages';

/** Quy tắc Form.Item: phải có ít nhất một ảnh chứng từ. */
export const photoRequiredRule = {
  validator: (_: unknown, files?: UploadFile[]) =>
    files && files.length > 0
      ? Promise.resolve()
      : Promise.reject(new Error(MESSAGES.warehouse.documentPhotoRequired)),
};
