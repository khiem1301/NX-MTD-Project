import { API } from '@/constants/apiEndpoints';
import { env } from './env';
import { tokenStorage } from './tokenStorage';

/** Chờ nối lại sau lỗi: tăng gấp đôi từ mức nhỏ nhất đến mức lớn nhất; nối lại do máy chủ đóng kết nối (hết hạn) thì chờ ngắn. */
const RETRY_MIN_MS = 1_000;
const RETRY_MAX_MS = 30_000;
const RECONNECT_MS = 500;
const EVENT_SEPARATOR = '\n\n';
const EVENT_PREFIX = 'event:';

export type RealtimeHandlers = {
  /** Nhận một sự kiện của máy chủ: `changed` (dữ liệu đổi) hoặc `notification` (thông báo mới cho riêng mình). */
  onEvent: (type: string) => void;
  /** Mỗi lần kết nối được (cả lần nối lại sau khi mất kết nối). */
  onOpen: () => void;
  /** Token bị từ chối: gọi một API thường để interceptor làm mới token trước khi nối lại. */
  onUnauthorized: () => Promise<void>;
};

/** Tách các sự kiện đã nhận đủ (kết thúc bằng dòng trống) khỏi phần dữ liệu còn dở; dòng chú thích (": ping") bị bỏ qua. */
export const parseSseChunk = (buffer: string): { events: string[]; rest: string } => {
  const blocks = buffer.replace(/\r\n/g, '\n').split(EVENT_SEPARATOR);
  const rest = blocks.pop() ?? '';
  const events = blocks.flatMap((block) =>
    block
      .split('\n')
      .filter((line) => line.startsWith(EVENT_PREFIX))
      .map((line) => line.slice(EVENT_PREFIX.length).trim()),
  );
  return { events, rest };
};

const sleep = (ms: number, signal: AbortSignal): Promise<void> =>
  new Promise((resolve) => {
    const timer = setTimeout(resolve, ms);
    signal.addEventListener(
      'abort',
      () => {
        clearTimeout(timer);
        resolve();
      },
      { once: true },
    );
  });

const readStream = async (
  body: ReadableStream<Uint8Array>,
  onEvent: (type: string) => void,
  signal: AbortSignal,
): Promise<void> => {
  const reader = body.getReader();
  const decoder = new TextDecoder();
  let buffer = '';
  while (!signal.aborted) {
    const { done, value } = await reader.read();
    if (done) return;
    const parsed = parseSseChunk(buffer + decoder.decode(value, { stream: true }));
    buffer = parsed.rest;
    parsed.events.forEach(onEvent);
  }
};

/** Một lần kết nối: trả về true nếu đã kết nối được (dù sau đó bị đóng), false nếu lỗi. */
const connectOnce = async (signal: AbortSignal, handlers: RealtimeHandlers): Promise<boolean> => {
  const response = await fetch(`${env.apiBaseUrl}${API.realtime}`, {
    headers: {
      Authorization: `Bearer ${tokenStorage.getAccessToken() ?? ''}`,
      Accept: 'text/event-stream',
    },
    signal,
  });
  if (response.status === 401) await handlers.onUnauthorized();
  if (!response.ok || !response.body) return false;
  handlers.onOpen();
  await readStream(response.body, handlers.onEvent, signal);
  return true;
};

const run = async (signal: AbortSignal, handlers: RealtimeHandlers): Promise<void> => {
  let retry = RETRY_MIN_MS;
  while (!signal.aborted) {
    let connected = false;
    try {
      connected = await connectOnce(signal, handlers);
    } catch {
      // Mất mạng hoặc máy chủ khởi động lại: thử nối lại bên dưới.
    }
    if (signal.aborted) return;
    retry = connected ? RETRY_MIN_MS : Math.min(retry * 2, RETRY_MAX_MS);
    await sleep(connected ? RECONNECT_MS : retry, signal);
  }
};

/**
 * Giữ một kết nối thời gian thực (Server-Sent Events) tới máy chủ, tự nối lại khi đứt. Dùng fetch để gửi token ở header
 * thay vì đưa token lên URL. Trả về hàm dừng.
 */
export const startRealtime = (handlers: RealtimeHandlers): (() => void) => {
  const controller = new AbortController();
  void run(controller.signal, handlers);
  return () => controller.abort();
};
