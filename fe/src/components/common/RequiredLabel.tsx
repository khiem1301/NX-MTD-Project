import { Typography } from 'antd';

/** Nhãn có dấu * cho ô bắt buộc không nằm trong Form.Item. */
export function RequiredLabel({ text }: { text: string }) {
  return (
    <Typography.Text>
      <Typography.Text type="danger" aria-hidden>
        {'* '}
      </Typography.Text>
      {text}
    </Typography.Text>
  );
}
