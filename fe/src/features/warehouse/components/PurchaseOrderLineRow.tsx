import { MoneyInput } from '@/components/common/MoneyInput';
import { Button, Form, Input, Space, Typography } from 'antd';
import { DeleteOutlined } from '@ant-design/icons';
import { MESSAGES } from '@/constants/messages';
import { QtyInput } from '@/components/common/QtyInput';
import { fill, formatQty } from '@/utils/format';
import { MATERIAL_QTY_DECIMALS, MAX_MATERIAL_QTY } from '@/constants/quantity';
import { LABELS } from '../constants';
import type { OrderMaterial } from '../types';
import { PurchaseLineInfo } from './PurchaseLineInfo';
import { isNewMaterial } from '../utils/newMaterial';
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

/** Một dòng NVL của đơn mua; NVL chưa có trong danh mục thì nhập thêm đơn vị và màu. */
export function PurchaseOrderLineRow({
  name,
  linked,
  info,
  canRemove,
  onRemove,
}: PurchaseOrderLineRowProps) {
  // DEV-ALL-232: mua quá số còn cần chỉ cảnh báo, vẫn cho lưu.
  const qty = Form.useWatch<number | undefined>(['lines', name, 'orderedQty']);
  const isOver = info !== undefined && (qty ?? 0) > info.toBuyQty;
  return (
    <Space align="start" wrap style={{ display: 'flex' }}>
      <Form.Item name={[name, 'material']} rules={required}>
        <MaterialFreeSelect disabled={linked} />
      </Form.Item>
      {linked && <PurchaseLineInfo info={info} />}
      <Form.Item noStyle shouldUpdate>
        {({ getFieldValue }) =>
          isNewMaterial(getFieldValue(['lines', name, 'material'])) && (
            <Space align="start">
              <Form.Item name={[name, 'unit']} rules={required}>
                <Input placeholder={LABELS.unit} maxLength={20} style={{ width: 110 }} />
              </Form.Item>
              <Form.Item name={[name, 'newMaterialColor']}>
                <Input placeholder={LABELS.color} maxLength={50} style={{ width: 130 }} />
              </Form.Item>
            </Space>
          )
        }
      </Form.Item>
      <Form.Item
        name={[name, 'orderedQty']}
        rules={required}
        style={{ width: 170 }}
        extra={
          isOver && (
            <Typography.Text type="warning" style={{ fontSize: 12 }}>
              {fill(LABELS.overToBuy, formatQty(info.toBuyQty))}
            </Typography.Text>
          )
        }
      >
        <QtyInput
          status={isOver ? 'warning' : undefined}
          decimals={MATERIAL_QTY_DECIMALS}
          max={MAX_MATERIAL_QTY}
          addonBefore={LABELS.orderedQty}
          min={0.001}
          style={{ width: 170 }}
        />
      </Form.Item>
      <Form.Item
        name={[name, 'unitPrice']}
        rules={[{ required: true, type: 'number', min: 0.01, message: LABELS.priceRequired }]}
      >
        <MoneyInput addonBefore={LABELS.unitPrice} currency={false} style={{ width: 190 }} />
      </Form.Item>
      <Button icon={<DeleteOutlined />} onClick={onRemove} disabled={!canRemove} />
    </Space>
  );
}
