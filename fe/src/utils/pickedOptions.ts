type Option = { value: string | number };

/**
 * Ô chọn trong danh sách dòng: bỏ các mục đã chọn ở dòng khác (giữ mục của chính dòng đang xét),
 * để không phải chọn lại thứ đã chọn ở trên.
 */
export const withoutPicked = <T extends Option>(
  options: readonly T[],
  picked: readonly (string | number | undefined | null)[],
  current: string | number | undefined | null,
): T[] => options.filter((o) => o.value === current || !picked.includes(o.value));
