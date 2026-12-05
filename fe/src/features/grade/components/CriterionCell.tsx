import { InputNumber, Typography } from 'antd';

type CriterionCellProps = {
  label: string;
  max: number;
  value: number | null;
  warning: string | null;
  disabled: boolean;
  onChange: (value: number | null) => void;
};

/** Ô nhập một mốc %; mốc bất thường thì viền vàng và báo ngay dưới ô (không chặn lưu). */
export function CriterionCell({ label, warning, onChange, ...props }: CriterionCellProps) {
  return (
    <>
      <InputNumber<number>
        {...props}
        aria-label={label}
        min={0}
        suffix="%"
        status={warning ? 'warning' : undefined}
        onChange={onChange}
      />
      {warning && (
        <Typography.Text type="warning" style={{ display: 'block', fontSize: 12 }}>
          {warning}
        </Typography.Text>
      )}
    </>
  );
}
