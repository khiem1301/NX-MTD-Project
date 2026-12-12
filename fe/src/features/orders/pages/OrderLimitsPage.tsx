import { Button, Card, Form, InputNumber, Skeleton } from 'antd';
import type { Rule } from 'antd/es/form';
import { FORM_HINT_BELOW_CLASS } from '@/components/common/formHint';
import { PageCard } from '@/components/common/PageCard';
import { QueryError } from '@/components/common/QueryError';
import { MESSAGES } from '@/constants/messages';
import { fill, formatQty } from '@/utils/format';
import type { OrderLimitsInput } from '../api/orderLimitApi';
import { useOrderLimits, useSaveOrderLimits } from '../hooks/useOrderLimits';

const text = MESSAGES.orders.limits;
const FIELDS = [
  { name: 'maxQtyPerSize', systemMax: 'systemMaxQtyPerSize', hint: text.qtyHint },
  { name: 'maxUnitPrice', systemMax: 'systemMaxUnitPrice', hint: text.priceHint },
] as const;

/** Bắt buộc nhập, lớn hơn 0 và không quá mức hệ thống nhận được. */
const rangeRule = (max: number): Rule => ({
  validator: async (_rule, value?: number | null) => {
    if (!value || value <= 0 || value > max) throw new Error(fill(text.outOfRange, formatQty(max)));
  },
});

/** DEV-ALL-228: Admin cấu hình trần nhập liệu khi tạo / sửa đơn hàng; ô hiện đúng số đang áp dụng (DEV-ALL-240). */
export function OrderLimitsPage() {
  const limits = useOrderLimits();
  const save = useSaveOrderLimits();
  const data = limits.data;

  return (
    <PageCard title={text.title} style={{ maxWidth: 560 }}>
      <QueryError error={limits.error} onRetry={() => void limits.refetch()} />
      {limits.isLoading && <Skeleton active />}
      {data && (
        <Card>
          <Form<OrderLimitsInput>
            layout="vertical"
            disabled={save.isPending}
            initialValues={{
              maxQtyPerSize: data.maxQtyPerSize,
              maxUnitPrice: data.maxUnitPrice,
            }}
            onFinish={(v) => save.mutate(v)}
          >
            {FIELDS.map((field) => (
              <Form.Item
                key={field.name}
                name={field.name}
                label={text[field.name]}
                required
                rules={[rangeRule(data[field.systemMax])]}
                extra={fill(field.hint, formatQty(data[field.systemMax]))}
                className={FORM_HINT_BELOW_CLASS}
              >
                {/* Không đặt min / max: antd sẽ tự kéo số về khi rời ô, Admin không thấy mình nhập sai. */}
                <InputNumber<number>
                  style={{ width: '100%' }}
                  formatter={(value) => `${value ?? ''}`.replace(/\B(?=(\d{3})+(?!\d))/g, '.')}
                  parser={(value) => {
                    const digits = (value ?? '').replace(/\D/g, '');
                    return (digits === '' ? null : Number(digits)) as number;
                  }}
                />
              </Form.Item>
            ))}
            <Button type="primary" htmlType="submit" loading={save.isPending}>
              {text.save}
            </Button>
          </Form>
        </Card>
      )}
    </PageCard>
  );
}
