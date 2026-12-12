import type { UploadFile } from 'antd';
import { uploadPhotos } from '@/components/common/attachments';
import { ATTACHMENT_OWNER, ATTACHMENT_PURPOSE } from '@/types/attachment';
import { LABELS } from '../constants';

/** Tải ảnh chứng từ lên phiếu nhập vừa tạo; báo cảnh báo nếu có ảnh lỗi. */
export const uploadReceiptPhotos = (receiptId: number, photos: UploadFile[] | undefined) =>
  uploadPhotos(
    ATTACHMENT_OWNER.MaterialReceipt,
    receiptId,
    ATTACHMENT_PURPOSE.DocumentPhoto,
    photos,
    LABELS.photoUploadFailed,
  );
