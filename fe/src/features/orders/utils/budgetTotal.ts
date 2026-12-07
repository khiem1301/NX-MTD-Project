import { MESSAGES } from '@/constants/messages';
import { fill } from '@/utils/format';

/** Cùng quy tắc với validator đơn hàng ở BE: % mua NVL + % trả công phải nhỏ hơn 100 để còn lãi. */
export const budgetTotalError = (
  material: number | null | undefined,
  labor: number | null | undefined,
): string | undefined => {
  // Cộng theo phần trăm của phần trăm để tránh sai số dấu phẩy động.
  const total = (Math.round((material ?? 0) * 100) + Math.round((labor ?? 0) * 100)) / 100;
  return total >= 100
    ? fill(MESSAGES.orders.budgetTotalOver, total.toLocaleString('vi-VN'))
    : undefined;
};
