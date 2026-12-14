import { CHUNK_RELOAD_COOLDOWN_MS, CHUNK_RELOAD_KEY } from '@/constants/appReload';

// Mỗi trình duyệt báo một câu khác nhau khi không tải được file của trang.
const CHUNK_ERROR_PATTERN =
  /dynamically imported module|importing a module script failed|unable to preload/i;

export const isChunkLoadError = (error: unknown): boolean =>
  error instanceof Error && CHUNK_ERROR_PATTERN.test(error.message);

export const reloadPage = (): void => window.location.reload();

/** true = được tự tải lại (chưa tự tải lại gần đây), đồng thời ghi nhận lần này. */
export const claimAutoReload = (now: number = Date.now()): boolean => {
  const last = Number(sessionStorage.getItem(CHUNK_RELOAD_KEY));
  if (last && now - last < CHUNK_RELOAD_COOLDOWN_MS) return false;
  sessionStorage.setItem(CHUNK_RELOAD_KEY, String(now));
  return true;
};
