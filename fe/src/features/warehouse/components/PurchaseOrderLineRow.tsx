import { MoneyInput } from '@/components/common/MoneyInput';
import { FORM_HINT_BELOW_CLASS } from '@/components/common/formHint';
import { Button, Form, Input, Typography } from 'antd';
import { DeleteOutlined } from '@ant-design/icons';
import { MESSAGES } from '@/constants/messages';
import { QtyInput } from '@/components/common/QtyInput';
import { fill, formatCurrency, formatQty } from '@/utils/format';
import { MATERIAL_QTY_DECIMALS, MAX_MATERIAL_QTY } from '@/constants/quantity';
import { LABELS } from '../constants';
import type { OrderMaterial } from '../types';
import { PurchaseLineInfo } from './PurchaseLineInfo';
import { purchaseLineGridStyle, RIGHT } from '../utils/purchaseLineGridStyle';
import { isNewMaterial } from '../utils/newMaterial';
import { purchaseOrderTotal } from '../utils/purchaseOrderTotal';
import { MaterialFreeSelect } from './MaterialFreeSelect';

type PurchaseOrderLineRowProps = {
  name: number;
  linked: boolean;
  /** NVL của đơn ứng với dòng này (chỉ khi mua theo đơn). */
  info?: OrderMaterial;
  canRemove: boolean;
  onRemove: () => void;
};

const required = [{ required: true, message: MESSAGES.common.required }];
const noMargin = { margin: 0 };

/** Một dòng NVL của đơn mua (nhãn cột ở PurchaseLineHeader); NVL chưa có trong danh mục thì nhập thêm đơn vị và màu ngay dưới ô chọn NVL. */
export function PurchaseOrderLineRow({
  name,
  linked,
  info,
  canRemove,
  onRemove,
}: PurchaseOrderLineRowProps) {
  // DEV-ALL-232: mua quá số còn cần chỉ cảnh báo, vẫn cho lưu.
  const qty = Form.useWatch<number | undefined>(['lines', name, 'orderedQty']);
  const price = Form.useWatch<number | undefined>(['lines', name, 'unitPrice']);
  const isOver = info !== undefined && (qty ?? 0) > info.toBuyQty;
  return (
    <div style={{ ...purchaseLineGridStyle(linked), marginBottom: 12 }}>
      <div>
        <Form.Item name={[name, 'material']} rules={required} style={noMargin}>
          <MaterialFreeSelect disabled={linked} />
        </Form.Item>
        <Form.Item noStyle shouldUpdate>
          {({ getFieldValue }) =>
            isNewMaterial(getFieldValue(['lines', name, 'material'])) && (
              <div style={{ display: 'flex', gap: 8, marginTop: 8 }}>
                <Form.Item name={[name, 'unit']} rules={required} style={{ ...noMargin, flex: 1 }}>
                  <Input placeholder={LABELS.unit} maxLength={20} />
                </Form.Item>
                <Form.Item name={[name, 'newMaterialColor']} style={{ ...noMargin, flex: 1 }}>
                  <Input placeholder={LABELS.color} maxLength={50} />
                </Form.Item>
              </div>
            )
          }
        </Form.Item>
      </div>
      {linked && <PurchaseLineInfo info={info} />}
      <Form.Item
        name={[name, 'orderedQty']}
        rules={required}
        style={noMargin}
        className={FORM_HINT_BELOW_CLASS}
        extra={
          isOver && (
            <Typography.Text type="warning" style={{ fontSize: 12 }}>
              {fill(LABELS.overToBuy, formatQty(info.toBuyQty))}
            </Typography.Text>
          )
        }
      >
        <QtyInput
          aria-label={LABELS.orderedQty}
          status={isOver ? 'warning' : undefined}
          decimals={MATERIAL_QTY_DECIMALS}
          max={MAX_MATERIAL_QTY}
          min={0.001}
          style={{ width: '100%' }}
        />
      </Form.Item>
      <Form.Item
        name={[name, 'unitPrice']}
        style={noMargin}
        rules={[{ required: true, type: 'number', min: 0.01, message: LABELS.priceRequired }]}
      >
        <MoneyInput aria-label={LABELS.unitPrice} currency={false} style={{ width: '100%' }} />
      </Form.Item>
      <Typography.Text style={{ lineHeight: '32px', ...RIGHT }}>
        {formatCurrency(purchaseOrderTotal([{ orderedQty: qty, unitPrice: price }]))}
      </Typography.Text>
      <Button
        type="text"
        icon={<DeleteOutlined />}
        aria-label={MESSAGES.common.delete}
        onClick={onRemove}
        disabled={!canRemove}
      />
    </div>
  );
}
