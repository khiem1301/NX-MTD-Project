import { useEffect } from 'react';
import { Button, Result } from 'antd';
import { useRouteError } from 'react-router-dom';
import { MESSAGES } from '@/constants/messages';
import { useOnlineStatus } from '@/hooks/useOnlineStatus';
import { claimAutoReload, isChunkLoadError, reloadPage } from '@/utils/chunkReload';

const screenText = (isChunkError: boolean, isOnline: boolean) => {
  if (!isOnline) return MESSAGES.common.routeError.offline;
  return isChunkError ? MESSAGES.common.routeError.stale : MESSAGES.common.routeError.unknown;
};

/** errorElement của router: thay màn "Unexpected Application Error" mặc định. */
export function RouteErrorScreen() {
  const isChunkError = isChunkLoadError(useRouteError());
  const isOnline = useOnlineStatus();

  // Không tải được file trang (mất mạng, hoặc vừa deploy bản mới): tải lại khi có mạng.
  useEffect(() => {
    if (isChunkError && isOnline && claimAutoReload()) reloadPage();
  }, [isChunkError, isOnline]);

  const { title, body } = screenText(isChunkError, isOnline);
  return (
    <Result
      status="warning"
      title={title}
      subTitle={body}
      extra={
        <Button type="primary" disabled={!isOnline} onClick={reloadPage}>
          {MESSAGES.common.routeError.reload}
        </Button>
      }
    />
  );
}
