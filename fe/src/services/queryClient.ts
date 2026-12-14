import { QueryClient } from '@tanstack/react-query';

export const queryClient = new QueryClient({
  defaultOptions: {
    queries: { retry: 1, refetchOnWindowFocus: false },
    // Mất mạng thì thao tác ghi báo lỗi ngay, không xếp hàng rồi tự gửi khi có mạng lại.
    mutations: { networkMode: 'always' },
  },
});
