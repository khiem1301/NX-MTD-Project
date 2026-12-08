import { Button, Card, Form, InputNumber, Skeleton } from 'antd';
import { FORM_HINT_BELOW_CLASS } from '@/components/common/formHint';
import { PageCard } from '@/components/common/PageCard';
import { QueryError } from '@/components/common/QueryError';
import { MESSAGES } from '@/constants/messages';
import type { OrderLimits } from '../api/orderLimitApi';
import { useOrderLimits, useSaveOrderLimits } from '../hooks/useOrderLimits';

const text = MESSAGES.orders.limits;
const FIELDS = ['maxQtyPerSize', 'maxUnitPrice'] as const;

/** DEV-ALL-228: Admin cấu hình trần nhập liệu khi tạo / sửa đơn hàng; để trống = không giới hạn. */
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
          <Form<Partial<OrderLimits>>
            layout="vertical"
            disabled={save.isPending}
            // 0 ở máy chủ nghĩa là không giới hạn nên hiện ô trống.
            initialValues={Object.fromEntries(FIELDS.map((f) => [f, data[f] || undefined]))}
            onFinish={(v) =>
              save.mutate({
                maxQtyPerSize: v.maxQtyPerSize ?? 0,
                maxUnitPrice: v.maxUnitPrice ?? 0,
              })
            }
          >
            {FIELDS.map((field) => (
              <Form.Item
                key={field}
                name={field}
                label={text[field]}
                extra={field === 'maxUnitPrice' ? text.priceHint : text.emptyHint}
                className={FORM_HINT_BELOW_CLASS}
              >
                <InputNumber<number>
                  min={0}
                  precision={field === 'maxQtyPerSize' ? 0 : 2}
                  style={{ width: '100%' }}
                  formatter={(value) => `${value ?? ''}`.replace(/\B(?=(\d{3})+(?!\d))/g, ',')}
                  parser={(value) => Number((value ?? '').replace(/,/g, ''))}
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
