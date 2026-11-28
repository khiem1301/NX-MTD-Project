import type { FormInstance } from 'antd';
import { useCallback, useReducer, useState } from 'react';

/**
 * Form đang hiện lỗi (không lưu được) thì nút Lưu / Xác nhận của Modal mờ đi và không bấm được, hết lỗi thì bấm lại được.
 * Gắn `onFieldsChange` vào `<Form>` và `disabled: hasError` vào `okButtonProps` của Modal. Cảnh báo (warningOnly) không tính là lỗi.
 */
export function useFormErrors(form: FormInstance) {
  const [, refresh] = useReducer((n: number) => n + 1, 0);
  const [connected, setConnected] = useState(false);
  const onFieldsChange = useCallback(() => {
    setConnected(true);
    refresh();
  }, []);
  // Đọc lúc render để Modal mở lại sau khi form bị hủy / đặt lại không còn giữ cờ lỗi cũ.
  const hasError = connected && form.getFieldsError().some((f) => f.errors.length > 0);
  return { hasError, onFieldsChange };
}
