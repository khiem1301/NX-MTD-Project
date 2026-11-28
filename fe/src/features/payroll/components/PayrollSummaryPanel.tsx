import { Alert, Button, Card, Descriptions, Space, Tag } from 'antd';
import { ConfirmAction } from '@/components/common/ConfirmAction';
import { DownloadOutlined } from '@ant-design/icons';
import { MESSAGES } from '@/constants/messages';
import { formatDateTime, formatMonth, formatCurrency } from '@/utils/format';
import { PAYROLL_STATUS_LABEL, PAYROLL_TEXT } from '../constants';
import { useDownloadImportedFile, useSubmitPayroll, useWithdrawPayroll } from '../hooks/usePayroll';
import type { PayrollSummary } from '../types';

type Props = { periodMonth: string; summary: PayrollSummary };

/** UC31 — tình trạng bảng lương tháng hiện tại của Kế toán + nút gửi duyệt (Nháp → Chờ duyệt). */
export function PayrollSummaryPanel({ periodMonth, summary }: Props) {
  const submit = useSubmitPayroll(periodMonth);
  const withdraw = useWithdrawPayroll(periodMonth);
  const downloadFile = useDownloadImportedFile('accountant');
  const canSubmit = summary.status === 'Draft' && summary.payslipCount > 0;
  // Chưa được duyệt (đang chờ duyệt) thì Kế toán hủy gửi duyệt được.
  const canWithdraw = summary.status === 'PendingApproval';

  return (
    <Card
      size="small"
      title={`${PAYROLL_TEXT.summary.periodMonth} ${formatMonth(summary.periodMonth)}`}
    >
      <Descriptions
        column={{ xs: 1, sm: 2, md: 3 }}
        bordered
        size="small"
        style={{ marginBottom: 16 }}
      >
        <Descriptions.Item label={PAYROLL_TEXT.summary.status}>
          <Tag color={PAYROLL_STATUS_LABEL[summary.status].color}>
            {PAYROLL_STATUS_LABEL[summary.status].text}
          </Tag>
        </Descriptions.Item>
        <Descriptions.Item label={PAYROLL_TEXT.summary.totalAmount}>
          {formatCurrency(summary.totalAmount)}
        </Descriptions.Item>
        <Descriptions.Item label={PAYROLL_TEXT.summary.payslipCount}>
          {summary.payslipCount}
        </Descriptions.Item>
        {summary.submittedAt ? (
          <Descriptions.Item label={PAYROLL_TEXT.summary.submittedAt}>
            {formatDateTime(summary.submittedAt)}
          </Descriptions.Item>
        ) : null}
        {summary.approvedAt ? (
          <Descriptions.Item label={PAYROLL_TEXT.summary.approvedAt}>
            {formatDateTime(summary.approvedAt)}
          </Descriptions.Item>
        ) : null}
      </Descriptions>

      {summary.rejectReason ? (
        <Alert
          type="warning"
          showIcon
          style={{ marginBottom: 16 }}
          message={`${PAYROLL_TEXT.summary.rejectReason}: ${summary.rejectReason}`}
        />
      ) : null}
      {summary.reopenReason ? (
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 16 }}
          message={`${PAYROLL_TEXT.summary.reopenReason}: ${summary.reopenReason}`}
        />
      ) : null}

      <Space>
        <ConfirmAction
          title={MESSAGES.payroll.confirmSubmit}
          disabled={!canSubmit}
          onConfirm={() => submit.mutate(summary.payrollId)}
        >
          <Button type="primary" disabled={!canSubmit} loading={submit.isPending}>
            {PAYROLL_TEXT.submit}
          </Button>
        </ConfirmAction>
        {canWithdraw ? (
          <ConfirmAction
            title={MESSAGES.payroll.confirmWithdraw}
            onConfirm={() => withdraw.mutate(summary.payrollId)}
          >
            <Button danger loading={withdraw.isPending}>
              {PAYROLL_TEXT.withdraw}
            </Button>
          </ConfirmAction>
        ) : null}
        {summary.hasImportedFile ? (
          <Button
            icon={<DownloadOutlined />}
            loading={downloadFile.isPending}
            onClick={() =>
              downloadFile.mutate({
                payrollId: summary.payrollId,
                periodMonth: summary.periodMonth,
              })
            }
          >
            {PAYROLL_TEXT.downloadImportedFile}
          </Button>
        ) : null}
      </Space>
    </Card>
  );
}
