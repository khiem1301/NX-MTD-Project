import { useEffect, useState } from 'react';

const DEBOUNCE_MS = 400;

/** Giá trị chỉ đổi khi người dùng ngừng gõ, để không gọi máy chủ theo từng phím. */
export function useDebouncedValue<T>(value: T, delayMs = DEBOUNCE_MS): T {
  const [debounced, setDebounced] = useState(value);
  useEffect(() => {
    const timer = setTimeout(() => setDebounced(value), delayMs);
    return () => clearTimeout(timer);
  }, [value, delayMs]);
  return debounced;
}
