import { useEffect } from 'react';
import { useFormErrors } from '@/hooks/useFormErrors';
import { Col, Form, Input, Modal, Row, Select } from 'antd';
import { MESSAGES } from '@/constants/messages';
import { useTeamMemberLookup } from '@/hooks/useHrLookups';
import { MODAL_WIDTH } from '@/components/common/modalSize';
import {
  DEFECT_REASON_OPTIONS,
  DEFECT_TEXT_MAX,
  PRODUCTION_TEXT,
  SHIFT_OPTIONS,
  toShiftCode,
} from '../constants';
import { useAssignableOperations } from '../hooks/useAssignments';
import { useDefectLimit, useUpdateDefect } from '../hooks/useDefects';
import { DefectQuantityField } from './DefectQuantityField';
import type { Defect, DefectReason, DefectType, OutputRole, ShiftCode } from '../types';
import { HintTip } from '@/components/common/HintTip';
import { optionalLabel } from '@/utils/optionalLabel';

type DefectEditModalProps = {
  role: OutputRole;
  defect: Defect | null;
  onClose: () => void;
};

type FormValues = {
  shiftCode?: ShiftCode;
  operationId: number;
  responsibleWorkerId: number;
  defectType: DefectType;
  quantity: number;
  reasonCode: DefectReason;
  reasonNote?: string;
  reason?: string;
};

const text = PRODUCTION_TEXT.defects;
const required = [{ required: true, message: PRODUCTION_TEXT.required }];

/**
 * Sửa phiếu lỗi: không đổi được ngày và dòng đơn (ghi sai thì hủy rồi ghi lại). Tổ trưởng sửa trong 24 giờ kể từ lúc lập;
 * Quản đốc sửa được sau đó nhưng bắt buộc nhập lý do. Các ràng buộc khác (kỳ lương khóa, đơn đóng, đã có đơn cắt bù) do BE báo.
 */
export function DefectEditModal({ role, defect, onClose }: DefectEditModalProps) {
  const [form] = Form.useForm<FormValues>();
  const formErrors = useFormErrors(form);
  const isManager = role === 'manager';
  const update = useUpdateDefect(role);
  const defectType = Form.useWatch('defectType', form);
  const reasonCode = Form.useWatch('reasonCode', form);
  const isOutputError = defectType === 'OutputErr';
  // Phiếu QA/QC làm mất không đổi sang loại khác (và ngược lại): BE trừ SP hoàn thiện bằng dòng QC âm gắn với phiếu.
  const isQcLoss = defect?.defectType === 'QcLoss';
  const needsNote = isOutputError || isQcLoss;
  const operationId = Form.useWatch('operationId', form);
  const workerId = Form.useWatch('responsibleWorkerId', form);
  const limit = useDefectLimit(
    role,
    defect && defectType
      ? {
          orderLineId: defect.orderLineId,
          defectType,
          operationId: isQcLoss ? undefined : operationId,
          responsibleWorkerId: workerId,
          workDate: defect.workDate,
          exceptDefectId: defect.defectRecordId,
        }
      : null,
  );
  const operations = useAssignableOperations(defect?.orderId ?? null);
  const members = useTeamMemberLookup(defect?.sewingTeamId ?? null);

  useEffect(() => {
    if (!defect) return;
    form.resetFields();
    form.setFieldsValue({
      shiftCode: defect.shiftCode ? toShiftCode(defect.shiftCode) : undefined,
      operationId: defect.operationId ?? undefined,
      responsibleWorkerId: defect.responsibleWorkerId,
      defectType: defect.defectType,
      quantity: defect.quantity,
      reasonCode: defect.defectReasonCode,
      reasonNote: defect.reasonNote ?? undefined,
    });
  }, [defect, form]);

  const handleFinish = (values: FormValues) => {
    if (!defect) return;
    update.mutate(
      {
        id: defect.defectRecordId,
        body: {
          shiftCode: values.shiftCode,
          operationId: isQcLoss ? 0 : values.operationId,
          responsibleWorkerId: values.responsibleWorkerId,
          defectType: values.defectType,
          quantity: values.quantity,
          reasonCode: needsNote ? 'Other' : values.reasonCode,
          reasonNote: values.reasonNote?.trim() || undefined,
          reason: values.reason?.trim() || undefined,
          rowVer: defect.rowVer,
        },
      },
      { onSuccess: onClose },
    );
  };

  return (
    <Modal
      open={defect !== null}
      width={MODAL_WIDTH.md}
      title={`${text.editTitle}${defect ? ` · ${defect.defectCode}` : ''}`}
      okText={MESSAGES.common.save}
      cancelText={MESSAGES.common.cancel}
      confirmLoading={update.isPending}
      onOk={() => form.submit()}
      okButtonProps={{ disabled: formErrors.hasError }}
      onCancel={onClose}
      destroyOnHidden
    >
      <HintTip text={text.editHint} />
      <Form
        onFieldsChange={formErrors.onFieldsChange}
        form={form}
        layout="vertical"
        onFinish={handleFinish}
        disabled={update.isPending}
      >
        {/* Cùng thứ tự với form ghi phiếu: loại phiếu, ca, công đoạn, người gây lỗi + số lượng, lý do, ghi chú. */}
        <Row gutter={12}>
          <Col xs={24} sm={14}>
            <Form.Item name="defectType" label={text.form.type} rules={required}>
              <Select
                disabled={isQcLoss}
                options={(Object.keys(text.type) as DefectType[])
                  .filter((value) => isQcLoss || value !== 'QcLoss')
                  .map((value) => ({ value, label: text.type[value].text }))}
              />
            </Form.Item>
          </Col>
          <Col xs={24} sm={10}>
            <Form.Item name="shiftCode" label={text.form.shift}>
              <Select allowClear options={SHIFT_OPTIONS} />
            </Form.Item>
          </Col>
        </Row>
        {isQcLoss ? (
          <Form.Item label={text.form.operation}>
            <Input value={text.form.qcLossOperation} disabled />
          </Form.Item>
        ) : (
          <Form.Item name="operationId" label={text.form.operation} rules={required}>
            <Select
              showSearch
              optionFilterProp="label"
              loading={operations.isLoading}
              options={(operations.data ?? []).map((o) => ({
                value: o.operationId,
                label: `${o.productCode} · ${o.operationCode} - ${o.operationName}`,
              }))}
            />
          </Form.Item>
        )}
        <Row gutter={12}>
          <Col xs={24} sm={16}>
            <Form.Item
              name="responsibleWorkerId"
              label={isQcLoss ? text.form.qcLossWorker : text.form.worker}
              rules={required}
            >
              <Select
                showSearch
                optionFilterProp="label"
                loading={members.isLoading}
                options={(members.data ?? [])
                  .filter((m) => m.role === (isQcLoss ? 'QaQc' : 'Worker'))
                  .map((m) => ({
                    value: m.employeeId,
                    label: `${m.employeeCode} - ${m.fullName}`,
                  }))}
              />
            </Form.Item>
          </Col>
          <Col xs={24} sm={8}>
            <DefectQuantityField form={form} limit={limit.data} />
          </Col>
        </Row>
        {!needsNote && (
          <Form.Item name="reasonCode" label={text.form.reason} rules={required}>
            <Select options={DEFECT_REASON_OPTIONS} />
          </Form.Item>
        )}
        <Form.Item
          name="reasonNote"
          label={
            needsNote || reasonCode === 'Other'
              ? isQcLoss
                ? text.form.qcLossNote
                : isOutputError
                  ? text.form.outputErrorNote
                  : text.form.note
              : optionalLabel(
                  isQcLoss
                    ? text.form.qcLossNote
                    : isOutputError
                      ? text.form.outputErrorNote
                      : text.form.note,
                )
          }
          rules={[
            {
              required: needsNote || reasonCode === 'Other',
              whitespace: true,
              message: isQcLoss
                ? text.form.qcLossNoteRequired
                : isOutputError
                  ? text.form.outputErrorNoteRequired
                  : text.form.noteRequired,
            },
          ]}
        >
          <Input.TextArea rows={2} maxLength={DEFECT_TEXT_MAX} showCount />
        </Form.Item>
        <Form.Item
          name="reason"
          label={isManager ? text.editReason : optionalLabel(text.editReason)}
          rules={[{ required: isManager, whitespace: true, message: text.editReasonRequired }]}
        >
          <Input.TextArea rows={2} maxLength={DEFECT_TEXT_MAX} showCount />
        </Form.Item>
      </Form>
    </Modal>
  );
}
