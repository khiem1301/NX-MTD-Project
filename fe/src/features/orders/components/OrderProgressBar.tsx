import { Col, Progress, Row, Typography } from 'antd';
import { MESSAGES } from '@/constants/messages';
import { fill, formatQty } from '@/utils/format';
import { useOrderProgress } from '../hooks/useOrders';
import { orderProgressStages, materialProgress } from '../utils/orderProgress';

const text = MESSAGES.orders;

/** DEV-ALL-220: thanh tiến độ đơn hàng theo các chặng cắt, vào may, hoàn thiện (QC), giao. */
export function OrderProgressBar({ orderId }: { orderId: number }) {
  const progress = useOrderProgress(orderId);
  if (!progress.data) return null;
  const stages = orderProgressStages(progress.data);
  const material = materialProgress(progress.data);

  return (
    <div style={{ margin: '12px 0' }}>
      <Typography.Text strong>{text.progressTitle}</Typography.Text>
      <Row gutter={[16, 8]} style={{ marginTop: 4 }}>
        {material && (
          <Col xs={24} sm={12} lg={4}>
            <Typography.Text type="secondary">
              {fill(text.progressMaterial, material.done, material.total)}
            </Typography.Text>
            <Progress percent={material.percent} size="small" />
          </Col>
        )}
        {stages.map((s) => (
          <Col key={s.stage} xs={24} sm={12} lg={5}>
            <Typography.Text type="secondary">
              {`${text.progressStages[s.stage]}: ${formatQty(s.qty)} / ${formatQty(progress.data.orderedQty)}`}
            </Typography.Text>
            <Progress percent={s.percent} size="small" />
          </Col>
        ))}
      </Row>
    </div>
  );
}
