import { act, render, screen, waitFor } from '@testing-library/react';
import { Button, Form, Input } from 'antd';
import { useFormErrors } from './useFormErrors';

function Demo() {
  const [form] = Form.useForm();
  const { hasError, onFieldsChange } = useFormErrors(form);
  return (
    <>
      <Form form={form} onFieldsChange={onFieldsChange}>
        <Form.Item name="name" rules={[{ required: true, message: 'Bắt buộc' }]}>
          <Input aria-label="name" />
        </Form.Item>
        <Form.Item
          name="hint"
          rules={[
            { warningOnly: true, validator: async () => Promise.reject(new Error('Cảnh báo')) },
          ]}
        >
          <Input aria-label="hint" />
        </Form.Item>
      </Form>
      <Button disabled={hasError}>Lưu</Button>
      <Button onClick={() => void form.validateFields().catch(() => undefined)}>Kiểm</Button>
      <Button onClick={() => form.setFieldsValue({ name: 'a' })}>Điền</Button>
      <Button onClick={() => void form.validateFields(['hint'])}>KiểmCảnhBáo</Button>
    </>
  );
}

describe('useFormErrors', () => {
  it('nút mờ khi form hiện lỗi, hết lỗi thì bấm lại được', async () => {
    render(<Demo />);
    expect(screen.getByText('Lưu').closest('button')).toBeEnabled();

    await act(async () => screen.getByText('Kiểm').click());
    await waitFor(() => expect(screen.getByText('Lưu').closest('button')).toBeDisabled());

    await act(async () => {
      screen.getByText('Điền').click();
      await screen.getByText('Kiểm').click();
    });
    await waitFor(() => expect(screen.getByText('Lưu').closest('button')).toBeEnabled());
  });

  it('cảnh báo (warningOnly) không làm mờ nút', async () => {
    render(<Demo />);
    await act(async () => screen.getByText('KiểmCảnhBáo').click());
    expect(screen.getByText('Lưu').closest('button')).toBeEnabled();
  });
});
