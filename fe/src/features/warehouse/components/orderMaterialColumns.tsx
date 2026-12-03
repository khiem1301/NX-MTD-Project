import { DeleteOutlined, EditOutlined } from '@ant-design/icons';
import { Space, Typography, type TableColumnsType } from 'antd';
import { IconAction } from '@/components/common/IconAction';
import { ConfirmAction } from '@/components/common/ConfirmAction';
import { MESSAGES } from '@/constants/messages';
import { formatQty } from '@/utils/format';
import { LABELS } from '../constants';
import type { OrderMaterial } from '../types';
import { MaterialIdentityCell } from './MaterialIdentityCell';

type OrderMaterialColumnsOptions = {
  onEdit: (om: OrderMaterial) => void;
  onDelete: (om: OrderMaterial) => void;
};

const qtyWithUnit = (v: number, om: OrderMaterial) => `${formatQty(v)} ${om.unit}`;

const actionColumn = ({
  onEdit,
  onDelete,
}: OrderMaterialColumnsOptions): TableColumnsType<OrderMaterial>[number] => ({
  title: MESSAGES.common.actions,
  key: 'actions',
  fixed: 'right',
  render: (_, om) => (
    <Space size={0} wrap>
      <IconAction title={MESSAGES.common.edit} icon={<EditOutlined />} onClick={() => onEdit(om)} />
      <ConfirmAction
        title={MESSAGES.warehouse.confirmDeleteOrderMaterial}
        onConfirm={() => onDelete(om)}
      >
        <IconAction title={MESSAGES.common.delete} icon={<DeleteOutlined />} danger />
      </ConfirmAction>
    </Space>
  ),
});

/** Cột bảng NVL của đơn: NVL, số lượng theo nguồn cấp, tiến độ nhập kho; không truyền thao tác (đơn đã đóng) thì không có cột thao tác. */
export const orderMaterialColumns = (
  actions?: OrderMaterialColumnsOptions,
): TableColumnsType<OrderMaterial> => [
  {
    title: LABELS.material,
    key: 'material',
    render: (_, om) => (
      <MaterialIdentityCell
        code={om.materialCode}
        name={om.materialName}
        color={om.materialColor}
      />
    ),
  },
  { title: LABELS.requiredQty, dataIndex: 'requiredQty', align: 'right', render: qtyWithUnit },
  { title: LABELS.customerQty, dataIndex: 'customerQty', align: 'right', render: qtyWithUnit },
  { title: LABELS.purchaseQty, dataIndex: 'purchaseQty', align: 'right', render: qtyWithUnit },
  // DEV-ALL-119: đã nhập tách theo nguồn; còn thiếu đỏ khi > 0, xanh khi đã đủ.
  {
    title: LABELS.customerReceivedQty,
    dataIndex: 'customerReceivedQty',
    align: 'right',
    render: qtyWithUnit,
  },
  {
    title: LABELS.purchasedReceivedQty,
    dataIndex: 'purchasedReceivedQty',
    align: 'right',
    render: qtyWithUnit,
  },
  {
    title: LABELS.shortQty,
    dataIndex: 'shortQty',
    align: 'right',
    render: (v: number, om) => (
      <Typography.Text type={v > 0 ? 'danger' : om.requiredQty > 0 ? 'success' : undefined}>
        {qtyWithUnit(v, om)}
      </Typography.Text>
    ),
  },
  {
    title: LABELS.usedQty,
    dataIndex: 'usedQty',
    align: 'right',
    // Đã sử dụng / tổng số cần của NVL.
    render: (v: number, om) => `${formatQty(v)} / ${qtyWithUnit(om.requiredQty, om)}`,
  },
  ...(actions ? [actionColumn(actions)] : []),
];
