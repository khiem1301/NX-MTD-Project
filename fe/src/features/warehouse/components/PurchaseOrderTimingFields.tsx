import { Col, Form, Row } from 'antd';
import { QtyInput } from '@/components/common/QtyInput';
import { DeliveryDateFields } from '@/components/common/DeliveryDateFields';
import dayjs from 'dayjs';
import { AppDatePicker } from '@/components/common/DateInputs';
import { LABELS } from '../constants';

/**
 * Ngày đặt hàng (không sau hôm nay), số lần nhà cung cấp dự kiến giao (1 đến 99) và ngày dự kiến giao
 * (không trước hôm nay / ngày đặt; giao từ 2 lần là khoảng ngày) của form tạo đơn mua.
 * Ba ô nằm cùng một hàng; giao nhiều lần thì các ô ngày tự xuống dòng.
 */
export function PurchaseOrderTimingFields() {
  const form = Form.useFormInstance();
  const orderDate = Form.useWatch('orderDate', form);
  const deliveryCount = Form.useWatch('expectedDeliveryCount', form);
  return (
    <Row gutter={16}>
      <Col xs={24} sm={8}>
        <Form.Item
          name="orderDate"
          label={LABELS.orderDate}
          rules={[{ required: true, message: LABELS.orderDateRequired }]}
        >
          <AppDatePicker
            disabledDate={(d) => d.isAfter(dayjs(), 'day')}
            style={{ width: '100%' }}
          />
        </Form.Item>
      </Col>
      <Col xs={24} sm={8}>
        <Form.Item
          name="expectedDeliveryCount"
          label={LABELS.poExpectedDeliveryCount}
          rules={[
            { required: true, type: 'number', min: 1, message: LABELS.expectedDeliveryRequired },
          ]}
        >
          <QtyInput min={1} max={99} style={{ width: '100%' }} />
        </Form.Item>
      </Col>
      <Col xs={24} sm={8}>
        <DeliveryDateFields
          count={deliveryCount}
          label={LABELS.expectedDeliveryDate}
          requiredMessage={LABELS.expectedDeliveryDateRequired}
          notBefore={orderDate}
        />
      </Col>
    </Row>
  );
}
