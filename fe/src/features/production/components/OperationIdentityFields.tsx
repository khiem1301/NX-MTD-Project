import { Col, Form, Input, Row } from 'antd';
import { QtyInput } from '@/components/common/QtyInput';
import { normalizeCode } from '@/utils/textInput';
import { OPERATION_LIMITS, PRODUCTION_TEXT } from '../constants';

const text = PRODUCTION_TEXT.operations.form;
const required = [{ required: true, message: PRODUCTION_TEXT.required }];

/** Mã, thứ tự, bậc, thời gian chuẩn khi thêm công đoạn bằng tay. Bậc và TGCT bắt buộc vì đơn giá mã hàng chia theo hai ô này. */
export function OperationIdentityFields() {
  return (
    <Row gutter={12}>
      <Col xs={12} sm={6}>
        <Form.Item
          name="operationCode"
          label={text.code}
          normalize={normalizeCode}
          rules={[
            { required: true, whitespace: true, message: PRODUCTION_TEXT.required },
            { pattern: OPERATION_LIMITS.codePattern, message: text.codeFormat },
          ]}
        >
          <Input maxLength={OPERATION_LIMITS.maxCode} />
        </Form.Item>
      </Col>
      <Col xs={12} sm={6}>
        <Form.Item name="stationSequence" label={text.sequence} rules={required}>
          <QtyInput min={1} max={OPERATION_LIMITS.maxSequence} style={{ width: '100%' }} />
        </Form.Item>
      </Col>
      <Col xs={12} sm={6}>
        <Form.Item name="skillLevel" label={text.skill} rules={required}>
          <QtyInput
            min={OPERATION_LIMITS.minSkill}
            max={OPERATION_LIMITS.maxSkill}
            style={{ width: '100%' }}
          />
        </Form.Item>
      </Col>
      <Col xs={12} sm={6}>
        <Form.Item name="standardTimeSec" label={text.standardTime} rules={required}>
          <QtyInput
            min={0.01}
            max={OPERATION_LIMITS.maxStandardTimeSec}
            decimals={2}
            style={{ width: '100%' }}
          />
        </Form.Item>
      </Col>
    </Row>
  );
}
