import { Alert, Button, Flex, Space, Typography, theme } from 'antd';
import type { CSSProperties, ReactNode } from 'react';
import { MESSAGES } from '@/constants/messages';
import { formatCurrency, formatQty } from '@/utils/format';

type OrderFormFooterProps = {
  saveError: string | undefined;
  totals: { qty: number; amount: number };
  editable: boolean;
  saving: boolean;
  onCancel: () => void;
  onSave: () => void;
  /** Các ô tỷ lệ %, cùng dòng với nút Lưu. */
  budgetFields: ReactNode;
};

/** Thanh tổng và nút Lưu dính đáy màn hình: đơn nhiều mã hàng không phải cuộn xuống cuối để lưu. */
export function OrderFormFooter({
  saveError,
  totals,
  editable,
  saving,
  onCancel,
  onSave,
  budgetFields,
}: OrderFormFooterProps) {
  const { token } = theme.useToken();
  const style: CSSProperties = {
    position: 'sticky',
    bottom: 0,
    zIndex: 10,
    display: 'flex',
    flexDirection: 'column',
    gap: 8,
    marginTop: 12,
    padding: '12px 0',
    background: token.colorBgContainer,
    borderTop: `1px solid ${token.colorBorderSecondary}`,
  };
  return (
    <div style={style}>
      {saveError && <Alert type="error" showIcon message={saveError} />}
      <Typography.Text strong>
        {`${MESSAGES.orders.totalQty}: ${formatQty(totals.qty)} · ${MESSAGES.orders.totalAmount}: ${formatCurrency(totals.amount)}`}
      </Typography.Text>
      <Flex wrap gap={12} align="flex-end" justify="space-between">
        {budgetFields}
        <Space style={{ marginLeft: 'auto' }}>
          <Button onClick={onCancel}>{MESSAGES.common.cancel}</Button>
          <Button type="primary" disabled={!editable} loading={saving} onClick={onSave}>
            {MESSAGES.common.save}
          </Button>
        </Space>
      </Flex>
    </div>
  );
}
