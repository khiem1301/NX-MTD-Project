import { useRef, useState } from 'react';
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
  // Giữ đơn đã gặp: đơn đang chọn không nằm trong kết quả tìm mới thì vẫn hiện đúng nhãn và địa chỉ giao.
  const known = useRef(new Map<number, { code: string; due: string; address?: string }>());
  (orders.data ?? []).forEach((o) =>
    known.current.set(o.orderId, { code: o.orderCode, due: o.dueDate, address: o.deliveryAddress }),
  );
  const fresh = new Set((orders.data ?? []).map((o) => o.orderId));
  const kept = value !== undefined && !fresh.has(value) ? known.current.get(value) : undefined;
  const options = [
    ...(kept && value !== undefined
      ? [{ value, label: `${kept.code} (giao ${formatDate(kept.due)})` }]
      : []),
    ...(orders.data ?? []).map((o) => ({
      value: o.orderId,
      label: `${o.orderCode} (giao ${formatDate(o.dueDate)})`,
    })),
  ];
  return (
    <Select
      showSearch
      allowClear={allowClear}
      disabled={disabled}
      value={value}
      onChange={(id: number | undefined) =>
        onChange?.(id, id === undefined ? undefined : known.current.get(id)?.address)
      }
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
