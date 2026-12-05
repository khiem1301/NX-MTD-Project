import { REASON_MAX_LENGTH } from '@/constants/limits';
import { useFormErrors } from '@/hooks/useFormErrors';
import { Form, Input, Modal, Select, Typography } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { MESSAGES } from '@/constants/messages';
import { useTeamLookup } from '@/hooks/useHrLookups';
import { toApiDate } from '@/utils/format';
import { useTransferIn } from '../hooks/useTeams';
import { AppDatePicker } from '@/components/common/DateInputs';
import { optionalLabel } from '@/utils/optionalLabel';

type TransferModalProps = {
  open: boolean;
  /** Tổ hiện tại: bị loại khỏi danh sách tổ đích. */
  fromTeamId: number;
  employeeIds: number[];
  onClose: () => void;
};

type FormValues = { targetTeamId: number; effectiveDate: Dayjs; reason?: string };

/**
 * D32 / DEV-KH-10-1: ngày hiệu lực ≤ hôm nay; TeamId đổi ngay khi lưu.
 * DEV-KH-10-3: tổ may — hệ thống chốt sản lượng đã báo và thu hồi phần chưa làm xong ở tổ cũ trước khi đổi tổ.
 */
export function TransferModal({ open, fromTeamId, employeeIds, onClose }: TransferModalProps) {
  const [form] = Form.useForm<FormValues>();
  const formErrors = useFormErrors(form);
  const teams = useTeamLookup();
  const transfer = useTransferIn();

  const handleFinish = (v: FormValues) =>
    transfer.mutate(
      {
        id: v.targetTeamId,
        body: {
          employeeIds,
          effectiveDate: toApiDate(v.effectiveDate),
          reason: v.reason?.trim() || null,
        },
      },
      { onSuccess: onClose },
    );

  return (
    <Modal
      open={open}
      title={`${MESSAGES.hr.transfer} (${employeeIds.length})`}
      okText={MESSAGES.common.confirm}
      cancelText={MESSAGES.common.cancel}
      confirmLoading={transfer.isPending}
      onOk={() => form.submit()}
      okButtonProps={{ disabled: formErrors.hasError }}
      onCancel={onClose}
      destroyOnHidden
    >
      <Form
        onFieldsChange={formErrors.onFieldsChange}
        form={form}
        layout="vertical"
        preserve={false}
        initialValues={{ effectiveDate: dayjs() }}
        onFinish={handleFinish}
      >
        <Form.Item
          name="targetTeamId"
          label={MESSAGES.hr.transferTarget}
          rules={[{ required: true, message: MESSAGES.common.required }]}
        >
          <Select
            showSearch
            optionFilterProp="label"
            options={(teams.data ?? [])
              .filter((t) => t.teamId !== fromTeamId)
              .map((t) => ({ value: t.teamId, label: t.teamCode }))}
          />
        </Form.Item>
        <Form.Item
          name="effectiveDate"
          label={MESSAGES.hr.effectiveDate}
          rules={[{ required: true, message: MESSAGES.common.required }]}
        >
          <AppDatePicker disabledDate={(d) => d.isAfter(dayjs(), 'day')} />
        </Form.Item>
        <Form.Item
          name="reason"
          label={optionalLabel(MESSAGES.hr.transferReason)}
          rules={[{ max: REASON_MAX_LENGTH }]}
        >
          <Input.TextArea rows={2} maxLength={REASON_MAX_LENGTH} showCount />
        </Form.Item>
        <Typography.Text type="secondary">{MESSAGES.hr.transferSettleHint}</Typography.Text>
      </Form>
    </Modal>
  );
}
