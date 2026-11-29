import { useEffect } from 'react';
import { Form, type FormInstance } from 'antd';
import { QtyInput } from '@/components/common/QtyInput';
import { fill, formatQty } from '@/utils/format';
import { maxQtyRule } from '@/utils/qtyLimit';
import { DEFECT_MAX_QTY, PRODUCTION_TEXT } from '../constants';
import type { DefectLimit } from '../types';

const text = PRODUCTION_TEXT.defects.form;
const required = [{ required: true, message: PRODUCTION_TEXT.required }];

type DefectQuantityFieldProps = {
  form: FormInstance;
  /** Trần theo loại phiếu (BE tính); chưa có thì chỉ kiểm giới hạn chung. */
  limit: DefectLimit | undefined;
};

/**
 * Ô số lượng của phiếu lỗi: báo lỗi ngay lúc nhập khi vượt trần (hàng trên chuyền / sản lượng đã nhập / SP hoàn thiện tổ giữ),
 * hiện trần và căn cứ dưới ô, và kiểm lại khi trần đổi (đổi dòng đơn, loại phiếu, công đoạn...).
 */
export function DefectQuantityField({ form, limit }: DefectQuantityFieldProps) {
  const max = limit?.maxQuantity ?? null;

  useEffect(() => {
    if (form.getFieldValue('quantity') !== undefined)
      void form.validateFields(['quantity']).catch(() => undefined);
  }, [form, max]);

  return (
    <Form.Item
      name="quantity"
      label={text.qty}
      validateTrigger={['onChange', 'onBlur']}
      extra={max === null ? undefined : fill(text.qtyLimit, formatQty(max), limit?.basis ?? '')}
      rules={[
        ...required,
        { type: 'number', min: 1, message: text.qtyMin },
        { type: 'number', max: DEFECT_MAX_QTY, message: text.qtyMax },
        // Cùng quy ước với các ô số lượng khác: vượt trần là viền đỏ + lỗi dưới ô ngay khi gõ.
        maxQtyRule(max ?? undefined, {
          message: fill(text.qtyOverLimit, '{0}', limit?.basis ?? ''),
        }),
      ]}
    >
      <QtyInput min={1} max={DEFECT_MAX_QTY} style={{ width: '100%' }} />
    </Form.Item>
  );
}
