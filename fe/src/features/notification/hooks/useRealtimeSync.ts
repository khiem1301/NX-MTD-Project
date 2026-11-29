import { useQueryClient } from '@tanstack/react-query';
import { useEffect } from 'react';
import { startRealtime } from '@/services/realtime';
import { notificationApi } from '../api/notificationApi';
import { NOTIFICATION_KEY } from './useNotifications';

/** Gom nhiều thay đổi liên tiếp thành một lần nạp lại, và đợi giao dịch của máy chủ ghi xong trước khi đọc. */
const REFRESH_DELAY_MS = 600;

const EVENT = { CHANGED: 'changed', NOTIFICATION: 'notification' } as const;

/**
 * DEV-ALL-202: cập nhật thời gian thực. Máy chủ báo có dữ liệu mới (do người khác làm) thì mọi truy vấn đang hiển thị được nạp lại
 * tại chỗ: trang, bộ lọc, ô đang nhập giữ nguyên, chỉ dữ liệu đổi. Có thông báo mới thì chuông và toast cập nhật ngay.
 * Mất kết nối rồi nối lại được thì nạp lại một lần để bù những gì có thể đã lỡ.
 */
export function useRealtimeSync() {
  const queryClient = useQueryClient();

  useEffect(() => {
    let timer: ReturnType<typeof setTimeout> | undefined;
    let opened = false;
    const refreshAll = () => {
      clearTimeout(timer);
      timer = setTimeout(() => void queryClient.invalidateQueries(), REFRESH_DELAY_MS);
    };

    const stop = startRealtime({
      onOpen: () => {
        if (opened) refreshAll();
        opened = true;
      },
      onEvent: (type) => {
        if (type === EVENT.NOTIFICATION)
          void queryClient.invalidateQueries({ queryKey: NOTIFICATION_KEY });
        else if (type === EVENT.CHANGED) refreshAll();
      },
      onUnauthorized: () =>
        notificationApi.unreadCount().then(
          () => undefined,
          () => undefined,
        ),
    });
    return () => {
      stop();
      clearTimeout(timer);
    };
  }, [queryClient]);
}
