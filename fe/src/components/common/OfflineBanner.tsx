import { Alert } from 'antd';
import { MESSAGES } from '@/constants/messages';
import { useOnlineStatus } from '@/hooks/useOnlineStatus';
import './OfflineBanner.css';

/** Cảnh báo nổi khi máy mất mạng; không che màn hình để dữ liệu đang nhập vẫn xem được. */
export function OfflineBanner() {
  const isOnline = useOnlineStatus();
  if (isOnline) return null;
  return (
    <Alert
      className="offline-banner"
      type="warning"
      showIcon
      message={MESSAGES.common.offlineBanner}
    />
  );
}
