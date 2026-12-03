import { Flex, Form, Typography, type FormInstance } from 'antd';
import { MESSAGES } from '@/constants/messages';
import type { HeaderValues } from '../hooks/useOrderForm';
import { BUDGET_FIELD_NAMES, type BudgetErrors } from '../utils/budgetFields';
import { PercentInput } from './PercentInput';

type OrderBudgetFieldsProps = {
  form: FormInstance<HeaderValues>;
  disabled: boolean;
  onDirty: () => void;
  /** Lỗi của field ẩn bên form chính, hiện dưới ô nhập tương ứng. */
  errors: BudgetErrors;
};

/**
 * DEV-ALL-224: % tiền mua NVL và trả công (áp cho mọi mã hàng của đơn), bắt buộc nhập. Nằm ở thanh đáy, ngoài
 * `Form` của OrderForm nên ghi vào field ẩn của form đó.
 */
export function OrderBudgetFields({ form, disabled, onDirty, errors }: OrderBudgetFieldsProps) {
  return (
    <Form component={false} layout="vertical">
      <Flex wrap gap={12}>
        {BUDGET_FIELD_NAMES.map((name) => (
          <BudgetField
            key={name}
            name={name}
            form={form}
            disabled={disabled}
            onDirty={onDirty}
            errors={errors}
          />
        ))}
      </Flex>
    </Form>
  );
}

type BudgetFieldProps = OrderBudgetFieldsProps & { name: (typeof BUDGET_FIELD_NAMES)[number] };

function BudgetField({ name, form, disabled, onDirty, errors }: BudgetFieldProps) {
  const value = Form.useWatch(name, { form, preserve: true });
  return (
    <Form.Item
      required
      label={<Typography.Text strong>{MESSAGES.orders[name]}</Typography.Text>}
      validateStatus={errors[name] ? 'error' : undefined}
      help={errors[name]}
      style={{ marginBottom: 0, width: 220 }}
    >
      <PercentInput
        aria-label={MESSAGES.orders[name]}
        disabled={disabled}
        value={value}
        onChange={(next) => {
          form.setFieldValue(name, next);
          onDirty();
        }}
      />
    </Form.Item>
  );
}
