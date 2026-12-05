import { useEffect } from 'react';
import { useFormErrors } from '@/hooks/useFormErrors';
import { Col, Form, Input, Modal, Row, Select } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { useWorkDateRange } from '@/hooks/useLookups';
import { OrderSelect } from '@/components/common/OrderSelect';
import { MESSAGES } from '@/constants/messages';
import { useAuth } from '@/hooks/useAuth';
import { useTeamMemberLookup } from '@/hooks/useHrLookups';
import { useOrderLineLookup } from '@/hooks/useOrderLookups';
import { toApiDate } from '@/utils/format';
import {
  DEFECT_REASON_OPTIONS,
  DEFECT_TEXT_MAX,
  currentShiftCode,
  PRODUCTION_TEXT,
  SHIFT_OPTIONS,
} from '../constants';
import { useAssignableOperations } from '../hooks/useAssignments';
import { useCreateDefect, useDefectLimit } from '../hooks/useDefects';
import { DefectQuantityField } from './DefectQuantityField';
import type { DefectReason, DefectType, ShiftCode } from '../types';
import { AppDatePicker } from '@/components/common/DateInputs';
import { MODAL_WIDTH } from '@/components/common/modalSize';
import { HintTip } from '@/components/common/HintTip';
import { optionalLabel } from '@/utils/optionalLabel';

/** onCreated: báo phiếu vừa ghi (id + loại) để trang mở luôn form đơn cắt bù khi là hàng hủy (Scrap). */
type Props = {
  open: boolean;
  onClose: () => void;
  onCreated?: (defectId: number, defectType: DefectType) => void;
};

type FormValues = {
  workDate: Dayjs;
  shiftCode?: ShiftCode;
  orderId: number;
  orderLineId: number;
  operationId: number;
  responsibleWorkerId: number;
  defectType: DefectType;
  quantity: number;
  reasonCode: DefectReason;
  reasonNote?: string;
};

const text = PRODUCTION_TEXT.defects.form;
const required = [{ required: true, message: PRODUCTION_TEXT.required }];

/**
 * UC56 — tổ trưởng / tổ phó may ghi phiếu lỗi: sửa lại (Rework), hủy (Scrap, khóa đơn giá để trừ lương tạm tính) hoặc nhập sai sản lượng
 * (OutputErr, trừ khỏi sản lượng và tiền của công nhân; chỉ cần ghi chú lý do, DEV-ALL-79).
 */
export function DefectFormModal({ open, onClose, onCreated }: Props) {
  const [form] = Form.useForm<FormValues>();
  const formErrors = useFormErrors(form);
  const { user } = useAuth();
  const create = useCreateDefect();
  const orderId = Form.useWatch('orderId', form) ?? null;
  const disabledWorkDate = useWorkDateRange(orderId ?? undefined);
  const reasonCode = Form.useWatch('reasonCode', form);
  const defectType = Form.useWatch('defectType', form);
  const isOutputError = defectType === 'OutputErr';
  const isQcLoss = defectType === 'QcLoss';
  const needsNote = isOutputError || isQcLoss;
  const orderLineId = Form.useWatch('orderLineId', form);
  const operationId = Form.useWatch('operationId', form);
  const workerId = Form.useWatch('responsibleWorkerId', form);
  const workDate = Form.useWatch('workDate', form);
  const limit = useDefectLimit(
    'team-leader',
    open && orderLineId && defectType
      ? {
          orderLineId,
          defectType,
          operationId,
          responsibleWorkerId: workerId,
          workDate: workDate ? toApiDate(workDate) : undefined,
        }
      : null,
  );
  const lines = useOrderLineLookup(orderId);
  const operations = useAssignableOperations(orderId);
  const members = useTeamMemberLookup(user?.teamId ?? null);

  useEffect(() => {
    if (!open) return;
    form.resetFields();
    form.setFieldsValue({
      workDate: dayjs(),
      shiftCode: currentShiftCode(),
      defectType: 'Rework',
      quantity: 1,
    });
  }, [open, form]);

  const handleFinish = (values: FormValues) => {
    create.mutate(
      {
        workDate: toApiDate(values.workDate),
        shiftCode: values.shiftCode,
        orderLineId: values.orderLineId,
        operationId: isQcLoss ? 0 : values.operationId,
        responsibleWorkerId: values.responsibleWorkerId,
        defectType: values.defectType,
        quantity: values.quantity,
        reasonCode: needsNote ? 'Other' : values.reasonCode,
        reasonNote: values.reasonNote?.trim() || undefined,
      },
      {
        onSuccess: (defectId) => {
          onClose();
          onCreated?.(defectId, values.defectType);
        },
      },
    );
  };

  return (
    <Modal
      open={open}
      width={MODAL_WIDTH.md}
      title={PRODUCTION_TEXT.defects.addTitle}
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
        {/* Loại phiếu đứng đầu vì nó quyết định các ô bên dưới (công đoạn, người gây lỗi, lý do). */}
        <Form.Item name="defectType" label={text.type} rules={required}>
          <Select
            onChange={() => form.setFieldsValue({ responsibleWorkerId: undefined })}
            options={(Object.keys(PRODUCTION_TEXT.defects.type) as DefectType[]).map((value) => ({
              value,
              label: PRODUCTION_TEXT.defects.type[value].text,
            }))}
          />
        </Form.Item>
        {needsNote && <HintTip text={isQcLoss ? text.qcLossHint : text.outputErrorHint} />}
        <Row gutter={12}>
          <Col xs={24} sm={12}>
            <Form.Item name="workDate" label={text.date} rules={required}>
              <AppDatePicker
                allowClear={false}
                disabledDate={disabledWorkDate}
                style={{ width: '100%' }}
              />
            </Form.Item>
          </Col>
          <Col xs={24} sm={12}>
            <Form.Item name="shiftCode" label={text.shift}>
              <Select allowClear options={SHIFT_OPTIONS} />
            </Form.Item>
          </Col>
        </Row>
        <Row gutter={12}>
          <Col xs={24} sm={12}>
            <Form.Item name="orderId" label={PRODUCTION_TEXT.selectOrder} rules={required}>
              <OrderSelect
                width="100%"
                onChange={() =>
                  form.setFieldsValue({ orderLineId: undefined, operationId: undefined })
                }
              />
            </Form.Item>
          </Col>
          <Col xs={24} sm={12}>
            <Form.Item name="orderLineId" label={text.line} rules={required}>
              <Select
                showSearch
                optionFilterProp="label"
                disabled={orderId === null}
                loading={lines.isLoading}
                options={(lines.data ?? []).map((l) => ({
                  value: l.orderLineId,
                  label: `${l.productCode} - ${l.color} - ${l.sizeCode}`,
                }))}
              />
            </Form.Item>
          </Col>
        </Row>
        {isQcLoss ? (
          <Form.Item label={text.operation}>
            <Input value={text.qcLossOperation} disabled />
          </Form.Item>
        ) : (
          <Form.Item name="operationId" label={text.operation} rules={required}>
            <Select
              showSearch
              optionFilterProp="label"
              disabled={orderId === null}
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
              label={isQcLoss ? text.qcLossWorker : text.worker}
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
          <Form.Item name="reasonCode" label={text.reason} rules={required}>
            <Select options={DEFECT_REASON_OPTIONS} />
          </Form.Item>
        )}
        <Form.Item
          name="reasonNote"
          label={
            needsNote || reasonCode === 'Other'
              ? isQcLoss
                ? text.qcLossNote
                : isOutputError
                  ? text.outputErrorNote
                  : text.note
              : optionalLabel(
                  isQcLoss ? text.qcLossNote : isOutputError ? text.outputErrorNote : text.note,
                )
          }
          rules={[
            {
              required: needsNote || reasonCode === 'Other',
              whitespace: true,
              message: isQcLoss
                ? text.qcLossNoteRequired
                : isOutputError
                  ? text.outputErrorNoteRequired
                  : text.noteRequired,
            },
          ]}
        >
          <Input.TextArea rows={2} maxLength={DEFECT_TEXT_MAX} showCount />
        </Form.Item>
      </Form>
    </Modal>
  );
}
