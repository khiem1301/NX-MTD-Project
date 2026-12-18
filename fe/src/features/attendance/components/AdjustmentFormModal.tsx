import { REASON_MAX_LENGTH } from '@/constants/limits';
import { useFormErrors } from '@/hooks/useFormErrors';
import { useEffect, useMemo } from 'react';
import { Alert, Form, Input, Modal, Select } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { MESSAGES } from '@/constants/messages';
import { REQUEST_TYPE } from '@/constants/requestTypes';
import { useRequestInbox } from '@/hooks/useRequests';
import { fill, formatDate, toApiDate } from '@/utils/format';
import { ATTENDANCE_TEXT } from '../constants';
import { useCorrectionRequest, useCreateAdjustment } from '../hooks/useAttendance';
import type { AdjustmentType } from '../types';
import { summarizeCorrectionRequest } from '../utils/correctionRequest';
import { EmployeeMultiPicker, type PickedEmployee } from './EmployeeMultiPicker';
import { MODAL_WIDTH } from '@/components/common/modalSize';
import { AppDatePicker, AppTimePicker } from '@/components/common/DateInputs';

/** Điền sẵn khi Kế toán bấm "Chấm hộ" trên một đơn xin chấm bù đã duyệt. */
export type AdjustmentPrefill = {
  requestId: number;
  workDate: string | null;
  reason: string | null;
};

type Props = {
  open: boolean;
  prefill: AdjustmentPrefill | null;
  onClose: () => void;
  /** Ngày công vừa lưu — panel mở rộng khoảng lọc nếu cần. */
  onSaved?: (workDate: string) => void;
};

type FormValues = {
  employees: PickedEmployee[];
  workDate: Dayjs;
  adjustmentType: AdjustmentType;
  requestId?: number;
  reason: string;
  checkIn?: Dayjs;
  checkOut?: Dayjs;
};

const text = ATTENDANCE_TEXT.adjust;
const required = [{ required: true, message: text.required }];
const TYPE_OPTIONS = (Object.keys(text.types) as AdjustmentType[]).map((value) => ({
  value,
  label: text.types[value],
}));
const TIME_FORMAT = 'HH:mm';
/** Khớp CreateAttendanceAdjustmentBatchDtoValidator ở BE (AttendanceCorrectionContent.MaxEmployees). */
const MAX_EMPLOYEES = 100;

const toTime = (value: string | null): Dayjs | undefined =>
  value ? dayjs(value, TIME_FORMAT) : undefined;

/**
 * GBR-25 — Kế toán chấm công hộ: bắt buộc lý do và ít nhất giờ vào hoặc giờ ra. Loại "Theo đơn xin chấm bù" phải chọn một
 * đơn đã được duyệt. BE chặn chấm trùng ngày và tháng đã khóa.
 * DEV-ALL-249: chấm được nhiều nhân viên một lúc (cùng ngày, giờ, lý do). Chọn đơn Chấm công bù đã duyệt thì hệ thống đọc nội dung
 * đơn và tự điền ngày, giờ vào / ra, lý do và danh sách nhân viên; người nghỉ việc hoặc đã có chấm bù ngày đó được nêu rõ và bỏ ra.
 */
export function AdjustmentFormModal({ open, prefill, onClose, onSaved }: Props) {
  const [form] = Form.useForm<FormValues>();
  const formErrors = useFormErrors(form);
  const create = useCreateAdjustment();
  const type = Form.useWatch('adjustmentType', form);
  const requestId = Form.useWatch('requestId', form);
  const requests = useRequestInbox({
    page: 1,
    pageSize: 50,
    requestType: REQUEST_TYPE.AttendanceCorrection,
    status: 'Approved',
  });
  const correction = useCorrectionRequest(type === 'APPROVED_REQUEST' ? requestId : undefined);
  const fromRequest = useMemo(
    () => (correction.data ? summarizeCorrectionRequest(correction.data) : null),
    [correction.data],
  );

  useEffect(() => {
    if (!open) return;
    form.resetFields();
    form.setFieldsValue({
      workDate: prefill?.workDate ? dayjs(prefill.workDate) : dayjs(),
      adjustmentType: prefill ? 'APPROVED_REQUEST' : 'FORGOT_PUNCH',
      requestId: prefill?.requestId,
      reason: prefill?.reason ?? undefined,
      checkIn: dayjs('07:30', TIME_FORMAT),
      checkOut: dayjs('16:30', TIME_FORMAT),
    });
  }, [open, prefill, form]);

  // Điền sẵn từ đơn Chấm công bù khi chọn / mở đơn; đơn viết tay kiểu cũ (không có danh sách) chỉ điền ngày và lý do.
  useEffect(() => {
    const data = correction.data;
    if (!open || !data || !fromRequest) return;
    const structured = data.employees.length > 0 || data.unknownCodes.length > 0;
    form.setFieldsValue({
      ...(data.workDate && { workDate: dayjs(data.workDate) }),
      ...(data.note && { reason: data.note.slice(0, REASON_MAX_LENGTH) }),
      ...(structured && {
        employees: fromRequest.usable,
        checkIn: toTime(data.checkIn),
        checkOut: toTime(data.checkOut),
      }),
    });
  }, [open, correction.data, fromRequest, form]);

  const handleFinish = (values: FormValues) => {
    const workDate = toApiDate(values.workDate);
    create.mutate(
      {
        employeeIds: values.employees.map((e) => e.employeeId),
        workDate,
        adjustmentType: values.adjustmentType,
        reason: values.reason.trim(),
        requestId: values.adjustmentType === 'APPROVED_REQUEST' ? values.requestId : undefined,
        checkIn: values.checkIn ? `${values.checkIn.format(TIME_FORMAT)}:00` : undefined,
        checkOut: values.checkOut ? `${values.checkOut.format(TIME_FORMAT)}:00` : undefined,
      },
      {
        onSuccess: () => {
          onSaved?.(workDate);
          onClose();
        },
      },
    );
  };

  return (
    <Modal
      open={open}
      width={MODAL_WIDTH.sm}
      title={text.addTitle}
      okText={MESSAGES.common.save}
      cancelText={MESSAGES.common.cancel}
      confirmLoading={create.isPending}
      onOk={() => form.submit()}
      okButtonProps={{ disabled: formErrors.hasError }}
      onCancel={onClose}
      destroyOnHidden
    >
      <Form
        onFieldsChange={formErrors.onFieldsChange}
        form={form}
        layout="vertical"
        onFinish={handleFinish}
        disabled={create.isPending}
      >
        <Form.Item
          name="employees"
          label={text.employee}
          rules={[
            {
              validator: (_, value?: PickedEmployee[]) => {
                if (!value || value.length === 0)
                  return Promise.reject(new Error(text.employeesRequired));
                if (value.length > MAX_EMPLOYEES)
                  return Promise.reject(new Error(fill(text.employeesMax, MAX_EMPLOYEES)));
                return Promise.resolve();
              },
            },
          ]}
        >
          <EmployeeMultiPicker />
        </Form.Item>
        <Form.Item name="workDate" label={text.workDate} rules={required}>
          <AppDatePicker allowClear={false} />
        </Form.Item>
        <Form.Item name="adjustmentType" label={text.type} rules={required}>
          <Select options={TYPE_OPTIONS} />
        </Form.Item>
        {type === 'APPROVED_REQUEST' && (
          <Form.Item
            name="requestId"
            label={text.request}
            rules={[{ required: true, message: text.requestRequired }]}
          >
            <Select
              showSearch
              optionFilterProp="label"
              loading={requests.isLoading}
              options={(requests.data?.items ?? []).map((r) => ({
                value: r.requestId,
                label: `${r.requestCode} - ${r.title ?? ''}${r.targetDate ? ` (${formatDate(r.targetDate)})` : ''}`,
              }))}
            />
          </Form.Item>
        )}
        {fromRequest && correction.data && (
          <Alert
            type={fromRequest.skipped.length > 0 ? 'warning' : 'info'}
            showIcon
            style={{ marginBottom: 12 }}
            message={
              correction.data.employees.length > 0 || correction.data.unknownCodes.length > 0
                ? fill(text.fromRequest, fromRequest.usable.length)
                : text.requestNoEmployees
            }
            description={
              fromRequest.skipped.length > 0
                ? fill(text.skippedFromRequest, fromRequest.skipped.join('; '))
                : undefined
            }
          />
        )}
        <Form.Item
          label={`${text.checkIn} / ${text.checkOut}`}
          required
          extra={text.needTime}
          style={{ marginBottom: 12 }}
        >
          <Form.Item name="checkIn" noStyle>
            <AppTimePicker placeholder={text.checkIn} style={{ marginRight: 12 }} />
          </Form.Item>
          <Form.Item name="checkOut" noStyle>
            <AppTimePicker placeholder={text.checkOut} />
          </Form.Item>
        </Form.Item>
        <Form.Item
          name="reason"
          label={text.reason}
          rules={[{ required: true, whitespace: true, message: text.required }]}
        >
          <Input.TextArea rows={3} maxLength={REASON_MAX_LENGTH} showCount />
        </Form.Item>
      </Form>
    </Modal>
  );
}
