import { InputNumber, type InputNumberProps } from 'antd';

const MAX_PERCENT = 100;

/** Ô tỷ lệ 0–100%, tối đa 2 số lẻ. */
export function PercentInput(props: InputNumberProps<number>) {
  return (
    <InputNumber<number>
      min={0}
      max={MAX_PERCENT}
      precision={2}
      suffix="%"
      style={{ width: '100%' }}
      {...props}
    />
  );
}
