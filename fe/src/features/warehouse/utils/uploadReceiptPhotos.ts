import { message, type UploadFile } from 'antd';
import type { ApiError } from '@/types/api';
import { attachmentApi } from '@/hooks/useAttachments';
import { ATTACHMENT_OWNER, ATTACHMENT_PURPOSE } from '@/types/attachment';
import { fill } from '@/utils/format';
import { LABELS } from '../constants';

/** Tải ảnh chứng từ lên phiếu nhập vừa tạo; báo cảnh báo nếu có ảnh lỗi. */
export const uploadReceiptPhotos = async (receiptId: number, photos: UploadFile[] | undefined) => {
  const results = await Promise.allSettled(
    (photos ?? []).map((p) =>
      attachmentApi.upload(
        ATTACHMENT_OWNER.MaterialReceipt,
        receiptId,
        p.originFileObj as File,
        ATTACHMENT_PURPOSE.DocumentPhoto,
      ),
    ),
  );
  const rejected = results.filter((r): r is PromiseRejectedResult => r.status === 'rejected');
  if (rejected.length > 0)
    void message.warning(
      `${fill(LABELS.photoUploadFailed, rejected.length)} ${(rejected[0]?.reason as ApiError | undefined)?.message ?? ''}`.trim(),
    );
};
