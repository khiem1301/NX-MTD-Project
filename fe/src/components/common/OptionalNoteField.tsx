import type { ReactNode } from 'react';
import { Form, type FormItemProps } from 'antd';
import { MESSAGES } from '@/constants/messages';

type Props = {
  name?: string;
  label?: string;
  rules?: FormItemProps['rules'];
  children: ReactNode;
  style?: React.CSSProperties;
};

/** C8 — ô ghi chú (không bắt buộc), luôn hiện sẵn. */
export function OptionalNoteField({
  name = 'note',
  label = MESSAGES.common.note,
  rules,
  children,
  style,
}: Props) {
  return (
    <Form.Item name={name} label={label} rules={rules} style={style}>
      {children}
    </Form.Item>
  );
}
