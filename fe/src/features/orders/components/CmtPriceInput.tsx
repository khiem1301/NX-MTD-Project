import { InputNumber, Typography } from 'antd';
import { exceedsLimit, overLimitText } from '@/utils/qtyLimit';
import { MESSAGES } from '@/constants/messages';
import { formatPriceInput, formatPriceTyping, parsePriceInput } from '../utils/priceInput';

type CmtPriceInputProps = {
  value: number | null;
  onChange: (value: number | null) => void;
  /** DEV-ALL-228: trần đơn giá Admin đặt; vượt thì viền đỏ và báo ngay dưới ô. */
  limit?: number;
};

/**
 * Ô đơn giá CMT (VND): chỉ nhận số nguyên, dấu chấm ngăn nghìn do ô tự thêm nên phím `.` và `,` bị chặn.
 * Không đặt min / max / precision: antd sẽ tự sửa số khi rời ô; số sai để orderValidation báo lỗi.
 */
export function CmtPriceInput({ value, onChange, limit }: CmtPriceInputProps) {
  const isOver = exceedsLimit(value, limit);
  const field = (
    <InputNumber<number>
      status={isOver ? 'error' : undefined}
      controls={false}
      suffix="₫"
      placeholder={MESSAGES.orders.unitPriceExample}
      style={{ width: '100%' }}
      formatter={(v, { userTyping, input }) =>
        userTyping ? formatPriceTyping(input) : formatPriceInput(v)
      }
      parser={(v) => parsePriceInput(v) as unknown as number}
      value={value}
      onChange={onChange}
      onKeyDown={(e) => {
        if (e.key === '.' || e.key === ',') e.preventDefault();
      }}
    />
  );
  if (limit === undefined) return field;
  return (
    <>
      {field}
      {isOver && (
        <Typography.Text type="danger" style={{ display: 'block', fontSize: 12 }}>
          {overLimitText(limit)}
        </Typography.Text>
      )}
    </>
  );
}
