import { message, type UploadFile } from 'antd';
import { MESSAGES } from '@/constants/messages';
import { attachmentApi } from '@/hooks/useAttachments';
import type { ApiError } from '@/types/api';
import type { AttachmentOwnerType, AttachmentPurpose } from '@/types/attachment';
import { fill } from '@/utils/format';

/** Tải ảnh đã chọn lên chứng từ vừa tạo; chứng từ đã lưu nên ảnh lỗi chỉ báo cảnh báo (failedMessage có {0} = số ảnh). */
export const uploadPhotos = async (
  ownerType: AttachmentOwnerType,
  ownerId: number,
  purpose: AttachmentPurpose,
  photos: UploadFile[] | undefined,
  failedMessage: string = MESSAGES.attachments.uploadFailed,
) => {
  const results = await Promise.allSettled(
    (photos ?? []).map((p) =>
      attachmentApi.upload(ownerType, ownerId, p.originFileObj as File, purpose),
    ),
  );
  const rejected = results.filter((r): r is PromiseRejectedResult => r.status === 'rejected');
  if (rejected.length > 0)
    void message.warning(
      `${fill(failedMessage, rejected.length)} ${(rejected[0]?.reason as ApiError | undefined)?.message ?? ''}`.trim(),
    );
};
