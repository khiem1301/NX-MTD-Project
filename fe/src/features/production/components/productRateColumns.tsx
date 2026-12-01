import { Space } from 'antd';
import type { ColumnsType } from 'antd/es/table';
import {
  CheckCircleOutlined,
  CloseCircleOutlined,
  EyeOutlined,
  SendOutlined,
} from '@ant-design/icons';
import { ConfirmAction } from '@/components/common/ConfirmAction';
import { IconAction } from '@/components/common/IconAction';
import { StatusTag } from '@/components/common/StatusTag';
import { MESSAGES } from '@/constants/messages';
import { formatCurrency, formatDate, formatQty } from '@/utils/format';
import { PRODUCTION_TEXT } from '../constants';
import type { ProductRate } from '../types';

const text = PRODUCTION_TEXT.productRates;
const rateText = PRODUCTION_TEXT.pieceRates;

type ProductRateColumnsOptions = {
  onView: (batch: ProductRate) => void;
  /** Admin: duyệt / từ chối bảng đang chờ. */
  onApprove?: (batch: ProductRate) => void;
  onReject?: (batch: ProductRate) => void;
  /** Kế toán: gửi duyệt bảng Nháp. */
  onSubmit?: (batch: ProductRate) => void;
};

/** DEV-ALL-215: cột bảng giá theo mã hàng; thao tác tùy vai trò theo hàm được truyền vào. */
export const productRateColumns = ({
  onView,
  onApprove,
  onReject,
  onSubmit,
}: ProductRateColumnsOptions): ColumnsType<ProductRate> => [
  { title: text.columns.product, dataIndex: 'productCode' },
  {
    title: text.columns.effectiveDate,
    dataIndex: 'effectiveDate',
    render: (v: string) => formatDate(v),
  },
  {
    title: text.columns.operationCount,
    dataIndex: 'operationCount',
    align: 'right',
    render: (v: number) => formatQty(v),
  },
  {
    title: text.columns.totalRate,
    dataIndex: 'totalRate',
    align: 'right',
    render: (v: number) => formatCurrency(v),
  },
  {
    title: text.columns.status,
    dataIndex: 'status',
    render: (v: string) => <StatusTag status={v} labels={rateText.status} />,
  },
  {
    title: text.columns.note,
    key: 'note',
    render: (_, r) => r.rejectReason ?? r.approvalNote ?? '—',
  },
  {
    title: MESSAGES.common.actions,
    key: 'action',
    render: (_, row) => (
      <Space size={0} wrap>
        <IconAction title={text.view} icon={<EyeOutlined />} onClick={() => onView(row)} />
        {onApprove && row.status === 'PendingApproval' && (
          <IconAction
            title={rateText.approve}
            icon={<CheckCircleOutlined />}
            onClick={() => onApprove(row)}
          />
        )}
        {onReject && row.status === 'PendingApproval' && (
          <IconAction
            title={rateText.reject}
            icon={<CloseCircleOutlined />}
            danger
            onClick={() => onReject(row)}
          />
        )}
        {onSubmit && row.status === 'Draft' && (
          <ConfirmAction title={text.submitConfirm} onConfirm={() => onSubmit(row)}>
            <IconAction title={rateText.submit} icon={<SendOutlined />} />
          </ConfirmAction>
        )}
      </Space>
    ),
  },
];
