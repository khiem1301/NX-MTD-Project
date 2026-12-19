import { useEffect } from 'react';
import { Button, Form, Input, Modal, Select, Space, Typography, message } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { AppDatePicker, AppTimePicker } from '@/components/common/DateInputs';
import { HintTip } from '@/components/common/HintTip';
import { MODAL_WIDTH } from '@/components/common/modalSize';
import { MESSAGES } from '@/constants/messages';
import { REASON_MAX_LENGTH } from '@/constants/limits';
import { REQUEST_TYPE } from '@/constants/requestTypes';
import { useAuth } from '@/hooks/useAuth';
import { useFormErrors } from '@/hooks/useFormErrors';
import { useTeamMemberLookup } from '@/hooks/useHrLookups';
import { useCreateRequest, useUpdateRequest } from '@/hooks/useRequests';
import type { RequestDetail } from '@/types/request';
import { applyFieldErrors } from '@/utils/apiError';
import type { ApiError } from '@/types/api';
import { fill, formatDate, toApiDate } from '@/utils/format';
import {
  buildCorrectionContent,
  CORRECTION_MAX_EMPLOYEES,
  parseCorrectionContent,
} from '../utils/attendanceCorrection';

type Props = {
  open: boolean;
  /** Có đơn thì sửa đơn đó (đơn còn chờ duyệt), không có thì tạo mới. */
  editing?: RequestDetail;
  onClose: () => void;
  onSaved: (requestId: number) => void;
};

type FormValues = {
  workDate: Dayjs;
  employeeCodes: string[];
  checkIn?: Dayjs;
  checkOut?: Dayjs;
  note: string;
};

const text = MESSAGES.requests.correction;
const TIME_FORMAT = 'HH:mm';
const DEFAULT_CHECK_IN = '07:30';
const DEFAULT_CHECK_OUT = '16:30';

const toTime = (value: string | null | undefined): Dayjs | undefined =>
  value ? dayjs(value, TIME_FORMAT) : undefined;

/**
 * DEV-ALL-249 — tổ trưởng / tổ phó tạo đơn xin chấm công bù cho nhiều nhân viên cùng ngày. Mã nhân viên và giờ vào / ra chung được
 * ghi vào nội dung đơn (BE kiểm nhân viên thuộc tổ, còn làm việc); Kế toán mở đơn đã duyệt thì hệ thống tự điền danh sách để chấm hộ.
 */
export function AttendanceCorrectionFormModal({ open, editing, onClose, onSaved }: Props) {
  const [form] = Form.useForm<FormValues>();
  const formErrors = useFormErrors(form);
  const { user } = useAuth();
  // Trang luôn gắn hộp thoại này nhưng chỉ tổ trưởng / tổ phó có nút mở: chỉ tải danh sách tổ khi mở, kẻo vai trò khác (Công nhân) gọi API bị 403.
  const members = useTeamMemberLookup(open ? (user?.teamId ?? null) : null);
  const create = useCreateRequest();
  const update = useUpdateRequest(editing?.requestId ?? 0);
  const codes = Form.useWatch('employeeCodes', form) ?? [];
  const options = (members.data ?? []).map((m) => ({
    value: m.employeeCode,
    label: `${m.employeeCode} - ${m.fullName}`,
  }));

  useEffect(() => {
    if (!open) return;
    form.resetFields();
    const parsed = editing ? parseCorrectionContent(editing.content) : null;
    form.setFieldsValue({
      workDate: editing?.targetDate ? dayjs(editing.targetDate) : dayjs(),
      employeeCodes: parsed?.employeeCodes ?? [],
      checkIn: toTime(parsed ? parsed.checkIn : DEFAULT_CHECK_IN),
      checkOut: toTime(parsed ? parsed.checkOut : DEFAULT_CHECK_OUT),
      // Đơn viết tay kiểu cũ: giữ nguyên chữ làm ghi chú để người sửa thấy và chọn lại nhân viên.
      note: parsed ? parsed.note : (editing?.content ?? ''),
    });
  }, [open, editing, form]);

  const handleFinish = async (values: FormValues) => {
    const workDate = toApiDate(values.workDate);
    const body = {
      title: fill(text.title, formatDate(workDate), values.employeeCodes.length),
      content: buildCorrectionContent({
        employeeCodes: values.employeeCodes,
        checkIn: values.checkIn?.format(TIME_FORMAT) ?? null,
        checkOut: values.checkOut?.format(TIME_FORMAT) ?? null,
        note: values.note,
      }),
      targetDate: workDate,
      lines: [],
    };
    try {
      if (editing) {
        await update.mutateAsync({ ...body, rowVer: editing.rowVer });
        onSaved(editing.requestId);
      } else {
        const id = await create.mutateAsync({
          ...body,
          requestType: REQUEST_TYPE.AttendanceCorrection,
        });
        void message.success(MESSAGES.requests.created);
        onSaved(id);
      }
    } catch (e) {
      // useApiMutation đã hiện thông báo; lỗi theo ô thì gắn thêm vào form.
      applyFieldErrors(form, e as ApiError);
    }
  };

  return (
    <Modal
      open={open}
      width={MODAL_WIDTH.md}
      title={editing ? text.edit : text.create}
      okText={MESSAGES.common.save}
      cancelText={MESSAGES.common.cancel}
      confirmLoading={create.isPending || update.isPending}
      onOk={() => form.submit()}
      okButtonProps={{ disabled: formErrors.hasError }}
      onCancel={onClose}
      destroyOnHidden
    >
      <HintTip text={text.hint} />
      <Form
        form={form}
        layout="vertical"
        onFieldsChange={formErrors.onFieldsChange}
        onFinish={handleFinish}
        disabled={create.isPending || update.isPending}
      >
        <Form.Item
          name="workDate"
          label={text.workDate}
          rules={[{ required: true, message: text.workDateRequired }]}
        >
          <AppDatePicker
            allowClear={false}
            style={{ width: '100%' }}
            disabledDate={(d) => d.isAfter(dayjs(), 'day')}
          />
        </Form.Item>
        <Form.Item
          label={text.employees}
          required
          extra={<Typography.Text type="secondary">{fill(text.selectedCount, codes.length)}</Typography.Text>}
        >
          <Space direction="vertical" style={{ width: '100%' }}>
            <Form.Item
              name="employeeCodes"
              noStyle
              rules={[
                { required: true, type: 'array', min: 1, message: text.employeesRequired },
                {
                  type: 'array',
                  max: CORRECTION_MAX_EMPLOYEES,
                  message: fill(text.employeesMax, CORRECTION_MAX_EMPLOYEES),
                },
              ]}
            >
              <Select<string[]>
                mode="multiple"
                allowClear
                optionFilterProp="label"
                placeholder={text.employeesPlaceholder}
                loading={members.isLoading}
                options={options}
                maxTagCount="responsive"
                aria-label={text.employees}
              />
            </Form.Item>
            <Space>
              <Button
                size="small"
                disabled={options.length === 0}
                onClick={() =>
                  form.setFieldValue(
                    'employeeCodes',
                    options.map((o) => o.value),
                  )
                }
              >
                {text.selectAll}
              </Button>
              <Button
                size="small"
                disabled={codes.length === 0}
                onClick={() => form.setFieldValue('employeeCodes', [])}
              >
                {text.clearAll}
              </Button>
            </Space>
          </Space>
        </Form.Item>
        <Form.Item
          label={text.timeLabel}
          required
          extra={text.needTime}
          style={{ marginBottom: 12 }}
        >
          <Form.Item name="checkIn" noStyle>
            <AppTimePicker placeholder={text.checkIn} style={{ marginRight: 12 }} />
          </Form.Item>
          <Form.Item
            name="checkOut"
            noStyle
            dependencies={['checkIn']}
            rules={[
              ({ getFieldValue }) => ({
                validator: (_, value?: Dayjs) => {
                  const checkIn = getFieldValue('checkIn') as Dayjs | undefined;
                  const noTime = !checkIn && !value;
                  if (noTime) return Promise.reject(new Error(text.needTime));
                  if (checkIn && value && !value.isAfter(checkIn, 'minute'))
                    return Promise.reject(new Error(text.timeOrder));
                  return Promise.resolve();
                },
              }),
            ]}
          >
            <AppTimePicker placeholder={text.checkOut} />
          </Form.Item>
        </Form.Item>
        <Form.Item
          name="note"
          label={text.note}
          rules={[
            { required: true, whitespace: true, message: text.noteRequired },
            { max: REASON_MAX_LENGTH },
          ]}
        >
          <Input.TextArea rows={3} maxLength={REASON_MAX_LENGTH} showCount />
        </Form.Item>
      </Form>
    </Modal>
  );
}
