import { useState } from 'react';
import { useFormErrors } from '@/hooks/useFormErrors';
import { Button, Form, Input, Select, Space } from 'antd';
import { QtyInput } from '@/components/common/QtyInput';
import dayjs from 'dayjs';
import { MESSAGES } from '@/constants/messages';
import { RjEmployeePickerModal } from '@/components/common/RjEmployeePickerModal';
import { normalizePhone, phoneRule } from '@/utils/phone';
import {
  CODE_PATTERN,
  normalizeCode,
  normalizePersonName,
  PERSON_NAME_PATTERN,
} from '@/utils/textInput';
import { PAY_TYPE_LABEL, type PayType } from '@/constants/hr';
import type { TempPassword } from '@/types/auth';
import type { EmployeeDetail } from '../types';
import { DetailModal } from '@/components/common/DetailModal';
import { AppDatePicker } from '@/components/common/DateInputs';
import { useGradeCodeLookup } from '@/hooks/useHrLookups';
import { useEmployeeForm } from '../hooks/useEmployeeForm';

export type EmployeeDraft = {
  fullName?: string;
  attendanceCode?: number;
};

export type EmployeeFormModalProps = {
  open: boolean;
  employee: EmployeeDetail | null;
  /** Prefill khi tạo mới (vd chọn từ RJ). */
  draft?: EmployeeDraft | null;
  /** Admin sửa đủ trường; Quản đốc sửa được hồ sơ, tổ và vai trò (trừ Admin / Quản đốc / Kế toán) nhưng không đổi kiểu lương (UC16). */
  isAdmin: boolean;
  onClose: () => void;
  onCreated: (password: TempPassword) => void;
};

const PAY_OPTIONS = (Object.keys(PAY_TYPE_LABEL) as PayType[]).map((p) => ({
  value: p,
  label: PAY_TYPE_LABEL[p],
}));

/** UC16 / UC17: thêm (luôn kèm tài khoản) và sửa nhân viên. Công nhân: Admin / Quản đốc đổi bậc ngay trên form (DEV-ALL-222). */
export function EmployeeFormModal({
  open,
  employee,
  draft,
  isAdmin,
  onClose,
  onCreated,
}: EmployeeFormModalProps) {
  const [rjOpen, setRjOpen] = useState(false);
  const {
    teams,
    saving,
    roleOptions,
    roleLocked,
    canEditGrade,
    suggest,
    handleFinish,
    initialValues,
    form,
  } = useEmployeeForm({ employee, isAdmin, onClose, onCreated, draft });
  const grades = useGradeCodeLookup();
  const gradeCode = Form.useWatch('gradeCode', form);
  const gradeChanged = canEditGrade && !!gradeCode && gradeCode !== employee?.currentGradeCode;
  const formErrors = useFormErrors(form);

  return (
    <DetailModal
      open={open}
      title={
        employee ? `${MESSAGES.hr.editEmployee} ${employee.employeeCode}` : MESSAGES.hr.addEmployee
      }
      onClose={onClose}
      extra={
        <Space>
          <Button onClick={onClose}>{MESSAGES.common.cancel}</Button>
          <Button
            type="primary"
            loading={saving}
            disabled={formErrors.hasError}
            onClick={() => form.submit()}
          >
            {MESSAGES.common.save}
          </Button>
        </Space>
      }
      size="sm"
    >
      <Form
        form={form}
        onFieldsChange={formErrors.onFieldsChange}
        layout="vertical"
        preserve={false}
        initialValues={initialValues}
        onFinish={handleFinish}
        disabled={saving}
      >
        <Form.Item
          name="employeeCode"
          label={MESSAGES.hr.employeeCode}
          normalize={normalizeCode}
          rules={[
            { required: true, whitespace: true, message: MESSAGES.common.required },
            { max: 20 },
            { pattern: CODE_PATTERN, message: MESSAGES.hr.codeInvalid },
          ]}
        >
          <Input disabled={employee !== null} />
        </Form.Item>
        {employee?.account ? (
          <Form.Item label={MESSAGES.hr.username}>
            <Input disabled value={employee.account.username} />
          </Form.Item>
        ) : (
          <Form.Item label={MESSAGES.hr.username}>
            <Input disabled placeholder={MESSAGES.hr.usernameAutoHint} />
          </Form.Item>
        )}
        <Form.Item
          name="fullName"
          label={MESSAGES.hr.fullName}
          normalize={normalizePersonName}
          rules={[
            { required: true, whitespace: true, message: MESSAGES.common.required },
            { max: 100 },
            { pattern: PERSON_NAME_PATTERN, message: MESSAGES.hr.fullNameInvalid },
          ]}
        >
          <Input />
        </Form.Item>
        <Space wrap>
          <Form.Item name="gender" label={MESSAGES.hr.gender}>
            <Select
              allowClear
              style={{ width: 120 }}
              options={[
                { value: 'M', label: MESSAGES.hr.male },
                { value: 'F', label: MESSAGES.hr.female },
              ]}
            />
          </Form.Item>
          <Form.Item name="dateOfBirth" label={MESSAGES.hr.dateOfBirth}>
            <AppDatePicker disabledDate={(d) => d.isAfter(dayjs(), 'day')} />
          </Form.Item>
          <Form.Item
            name="phone"
            normalize={normalizePhone}
            label={MESSAGES.hr.phone}
            rules={[phoneRule]}
          >
            <Input maxLength={12} style={{ width: 160 }} />
          </Form.Item>
        </Space>
        <Form.Item
          name="role"
          label={MESSAGES.hr.role}
          rules={[{ required: true, message: MESSAGES.common.required }]}
        >
          <Select options={roleOptions} onChange={suggest} disabled={roleLocked} />
        </Form.Item>
        <Form.Item name="teamId" label={MESSAGES.hr.team}>
          <Select
            allowClear
            showSearch
            optionFilterProp="label"
            options={(teams.data ?? []).map((t) => ({ value: t.teamId, label: t.teamCode }))}
            onChange={suggest}
          />
        </Form.Item>
        <Form.Item
          name="payType"
          label={MESSAGES.hr.payType}
          rules={[{ required: true, message: MESSAGES.common.required }]}
        >
          <Select options={PAY_OPTIONS} />
        </Form.Item>
        {employee && canEditGrade && (
          <Form.Item name="gradeCode" label={MESSAGES.hr.grade} extra={MESSAGES.hr.gradeHint}>
            <Select options={grades.options} loading={grades.isLoading} />
          </Form.Item>
        )}
        {gradeChanged && (
          <Form.Item
            name="gradeReason"
            label={MESSAGES.hr.gradeReason}
            rules={[
              { required: true, whitespace: true, message: MESSAGES.hr.gradeReasonRequired },
              { max: 500 },
            ]}
          >
            <Input.TextArea rows={2} maxLength={500} showCount />
          </Form.Item>
        )}
        {employee && !canEditGrade && (
          <Form.Item label={MESSAGES.hr.grade}>
            <Input disabled value={employee.currentGradeCode ?? '—'} />
          </Form.Item>
        )}
        <Space wrap align="start">
          <Form.Item name="attendanceCode" label={MESSAGES.hr.attendanceCode}>
            <QtyInput min={1} max={99999999} grouping={false} controls={false} />
          </Form.Item>
          {!employee ? (
            <Form.Item label=" ">
              <Button onClick={() => setRjOpen(true)}>{MESSAGES.hr.rj.pick}</Button>
            </Form.Item>
          ) : null}
          <Form.Item
            name="startDate"
            label={MESSAGES.hr.startDate}
            rules={[{ required: true, message: MESSAGES.common.required }]}
          >
            <AppDatePicker />
          </Form.Item>
        </Space>
      </Form>
      <RjEmployeePickerModal
        open={rjOpen}
        onClose={() => setRjOpen(false)}
        onPick={(row) => {
          form.setFieldsValue({
            fullName: row.fullName,
            attendanceCode: row.attendanceCode,
          });
        }}
      />
    </DetailModal>
  );
}
