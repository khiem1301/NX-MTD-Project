import { useEffect } from 'react';
import { useFormErrors } from '@/hooks/useFormErrors';
import { Alert, AutoComplete, Form, Input, Modal, Select } from 'antd';
import { MESSAGES } from '@/constants/messages';
import { useProductComponents } from '@/hooks/useOrderLookups';
import { OPERATION_LIMITS, PRODUCTION_TEXT } from '../constants';
import { useSaveOperation } from '../hooks/useOperations';
import type { Operation } from '../types';
import { MODAL_WIDTH } from '@/components/common/modalSize';
import { OperationFinalField } from './OperationFinalField';
import { OperationIdentityFields } from './OperationIdentityFields';
import { OperationLockedInfo } from './OperationLockedInfo';

type Props = {
  open: boolean;
  productId: number;
  operation: Operation | null;
  /** Nhóm đã có của mã hàng (gợi ý khi gõ). */
  groups: string[];
  /** Mã hàng có công đoạn cuối đang dùng khác công đoạn này (tick ở đây sẽ chuyển cờ sang đây). */
  hasOtherFinal: boolean;
  /** Thứ tự và mã gợi ý khi thêm mới. */
  defaults: { stationSequence: number; operationCode: string };
  onClose: () => void;
  /** Gọi sau khi thêm công đoạn mới thành công: màn hình mở tiếp ô nhập giá tổng để gửi Admin duyệt lại. */
  onCreated?: () => void;
};

type FormValues = {
  /** Mã, thứ tự, bậc, TG chuẩn chỉ có ô nhập khi thêm mới (DEV-ALL-216). */
  operationCode: string;
  operationName: string;
  stationSequence: number;
  skillLevel?: number | null;
  standardTimeSec?: number | null;
  isFinalStep: boolean;
  groupName?: string;
  componentIds: number[];
};

const text = PRODUCTION_TEXT.operations;
/** DEV-ALL-86: công đoạn chỉ gắn chi tiết cắt (đúng giá trị API định mức trả về); mỗi chi tiết cắt một vải nên gắn chi tiết là biết vải. */
const COMPONENT_TYPE_PANEL = 'Panel';
const required = [{ required: true, whitespace: true, message: PRODUCTION_TEXT.required }];

/**
 * UC25 — Kế toán thêm hoặc sửa công đoạn (vd. đánh dấu công đoạn cuối). Mỗi mã hàng đúng một công đoạn cuối đang dùng (BE kiểm).
 * DEV-ALL-216: sửa thì mã, thứ tự, bậc, TG chuẩn chỉ xem, đổi bằng nhập Excel.
 */
export function OperationFormModal({
  open,
  productId,
  operation,
  groups,
  hasOtherFinal,
  defaults,
  onClose,
  onCreated,
}: Props) {
  const [form] = Form.useForm<FormValues>();
  const formErrors = useFormErrors(form);
  const save = useSaveOperation(operation?.operationId ?? null);
  const components = useProductComponents(open ? productId : undefined);

  useEffect(() => {
    if (!open) return;
    form.resetFields();
    form.setFieldsValue(
      operation
        ? {
            operationName: operation.operationName,
            isFinalStep: operation.isFinalStep,
            groupName: operation.groupName ?? undefined,
            componentIds: operation.componentIds,
          }
        : { ...defaults, isFinalStep: false, componentIds: [] },
    );
    // Chỉ điền lúc mở hộp thoại; danh sách tải lại sau đó không được ghi đè chỗ đang nhập.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, operation, form]);

  const handleFinish = (values: FormValues) => {
    save.mutate(
      {
        productId,
        operationName: values.operationName.trim(),
        ...(operation
          ? {
              operationCode: operation.operationCode,
              stationSequence: operation.stationSequence,
              skillLevel: operation.skillLevel,
              standardTimeSec: operation.standardTimeSec,
            }
          : {
              operationCode: values.operationCode.trim(),
              stationSequence: values.stationSequence,
              skillLevel: values.skillLevel ?? null,
              standardTimeSec: values.standardTimeSec ?? null,
            }),
        teamType: operation?.teamType ?? 'Sewing',
        isFinalStep: values.isFinalStep,
        groupName: values.groupName?.trim() || null,
        componentIds: values.componentIds,
      },
      {
        onSuccess: () => {
          onClose();
          if (!operation) onCreated?.();
        },
      },
    );
  };

  return (
    <Modal
      open={open}
      width={MODAL_WIDTH.sm}
      title={operation ? text.edit : text.addTitle}
      okText={MESSAGES.common.save}
      cancelText={MESSAGES.common.cancel}
      confirmLoading={save.isPending}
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
        disabled={save.isPending}
      >
        {!operation && (
          <Alert
            type="warning"
            showIcon
            style={{ marginBottom: 16 }}
            message={text.form.newPriceWarning}
          />
        )}
        {operation ? <OperationLockedInfo operation={operation} /> : <OperationIdentityFields />}
        <Form.Item name="operationName" label={text.form.name} rules={required}>
          <Input maxLength={OPERATION_LIMITS.maxName} />
        </Form.Item>
        <Form.Item name="groupName" label={text.form.group} extra={text.form.groupHint}>
          <AutoComplete
            allowClear
            options={groups.map((g) => ({ value: g }))}
            filterOption
            maxLength={OPERATION_LIMITS.maxGroupName}
          />
        </Form.Item>
        <Form.Item
          name="componentIds"
          label={text.form.components}
          extra={text.form.componentsHint}
        >
          <Select
            mode="multiple"
            allowClear
            optionFilterProp="label"
            loading={components.isLoading}
            options={(components.data ?? [])
              .filter((c) => c.componentType === COMPONENT_TYPE_PANEL)
              .map((c) => ({ value: c.productComponentId, label: c.componentName }))}
          />
        </Form.Item>
        <OperationFinalField hasOtherFinal={hasOtherFinal} />
      </Form>
    </Modal>
  );
}
