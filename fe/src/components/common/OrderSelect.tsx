import { useState } from 'react';
import { Select } from 'antd';
import { useDebouncedValue } from '@/hooks/useDebouncedValue';
import { useOrderOptions } from '@/hooks/useLookups';
import { formatDate } from '@/utils/format';

type OrderSelectProps = {
  value?: number;
  /** `deliveryAddress`: địa chỉ giao hàng của đơn vừa chọn (undefined khi bỏ chọn). */
  onChange?: (orderId: number | undefined, deliveryAddress?: string) => void;
  placeholder?: string;
  allowClear?: boolean;
  width?: number | string;
  /** Câu báo khi không có đơn nào để chọn. */
  notFoundContent?: string;
  /** Quản đốc / Admin chọn tổ may: chỉ hiện đơn có dòng chia cho tổ đó (DEV-ALL-68). */
  sewingTeamId?: number;
  disabled?: boolean;
};

const DEFAULT_WIDTH = 260;

/** Chọn đơn hàng đang mở (dropdown dùng chung nhiều màn). Người thuộc tổ may chỉ thấy đơn được chia cho tổ (BE lọc, DEV-ALL-49). */
export function OrderSelect({
  value,
  onChange,
  placeholder,
  allowClear,
  width,
  notFoundContent,
  sewingTeamId,
  disabled,
}: OrderSelectProps) {
  const [search, setSearch] = useState('');
  const keyword = useDebouncedValue(search.trim());
  const orders = useOrderOptions(sewingTeamId, keyword);
  // Đơn vừa chọn: tìm tiếp thì đơn này không còn trong kết quả, vẫn phải hiện đúng nhãn.
  const [picked, setPicked] = useState<{ id: number; label: string } | null>(null);
  const label = (o: { orderCode: string; dueDate: string }) => `${o.orderCode} (giao ${formatDate(o.dueDate)})`;
  const list = (orders.data ?? []).map((o) => ({ value: o.orderId, label: label(o) }));
  const options =
    picked && value === picked.id && !list.some((o) => o.value === picked.id)
      ? [{ value: picked.id, label: picked.label }, ...list]
      : list;
  return (
    <Select
      showSearch
      allowClear={allowClear}
      disabled={disabled}
      value={value}
      onChange={(id: number | undefined) => {
        const found = (orders.data ?? []).find((o) => o.orderId === id);
        setPicked(found ? { id: found.orderId, label: label(found) } : null);
        onChange?.(id, found?.deliveryAddress);
      }}
      placeholder={placeholder}
      notFoundContent={notFoundContent}
      filterOption={false}
      onSearch={setSearch}
      onOpenChange={(open) => {
        if (!open) setSearch('');
      }}
      loading={orders.isLoading || orders.isFetching}
      style={{ width: width ?? DEFAULT_WIDTH }}
      options={options}
    />
  );
}
