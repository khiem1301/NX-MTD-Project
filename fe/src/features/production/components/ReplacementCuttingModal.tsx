import { useEffect, useRef } from 'react';
import { useFormErrors } from '@/hooks/useFormErrors';
import { Button, Descriptions, Form, Input, Modal, Select, Space, message } from 'antd';
import { MinusCircleOutlined, PlusOutlined } from '@ant-design/icons';
import { useQueryClient } from '@tanstack/react-query';
import { MESSAGES } from '@/constants/messages';
import { REQUEST_TYPE } from '@/constants/requestTypes';
import { useCreateRequest } from '@/hooks/useRequests';
import { useOrderLineComponents } from '@/hooks/useLookups';
import { formatDate } from '@/utils/format';
import { withoutPicked } from '@/utils/pickedOptions';
import { PRODUCTION_TEXT } from '../constants';
import { PRODUCTION_KEY } from '../hooks/productionKeys';
import type { Defect } from '../types';
import { MODAL_WIDTH } from '@/components/common/modalSize';
import { QtyInput } from '@/components/common/QtyInput';
import { HintTip } from '@/components/common/HintTip';
import { optionalLabel } from '@/utils/optionalLabel';

type Props = { defect: Defect | null; onClose: () => void };

type FormValues = {
  panels: { productComponentMaterialId?: number; quantity: number }[];
  content?: string;
};

const text = PRODUCTION_TEXT.replacement;

/**
 * KI-09 (UC56, UC07 "cắt bù") — tổ trưởng / tổ phó tạo đơn cắt bù từ một phiếu hàng hỏng Scrap, gửi Quản đốc duyệt.
 * Mỗi chi tiết là một dòng đơn (chi tiết cắt của mã hàng + số lượng); BE kiểm phiếu, tổ, dòng đơn, chi tiết và số lượng.
 * Chi tiết thuộc công đoạn bị lỗi (OperationComponent) được điền sẵn với số lượng = số hàng đã hủy; tổ trưởng bỏ bớt hoặc chọn thêm.
 * Đơn không có ngày cần (DEV-ALL-250).
 */
export function ReplacementCuttingModal({ defect, onClose }: Props) {
  const [form] = Form.useForm<FormValues>();
  const formErrors = useFormErrors(form);
  const panels = Form.useWatch('panels', form);
  const create = useCreateRequest();
  const queryClient = useQueryClient();
  const components = useOrderLineComponents(defect?.orderLineId, defect?.operationId);
  /** Phiếu đã được điền sẵn chi tiết: điền một lần cho mỗi lần mở, không đè lên chỗ tổ trưởng đã sửa. */
  const filledFor = useRef<number | null>(null);

  useEffect(() => {
    if (defect) {
      filledFor.current = null;
      form.resetFields();
      form.setFieldsValue({
        panels: [{ productComponentMaterialId: undefined, quantity: Math.min(1, defect.quantity) }],
      });
    }
  }, [defect, form]);

  useEffect(() => {
    if (!defect || !components.data || filledFor.current === defect.defectRecordId) return;
    filledFor.current = defect.defectRecordId;
    const ofOperation = components.data.filter((c) => c.ofOperation);
    if (ofOperation.length === 0) return;
    form.setFieldsValue({
      panels: ofOperation.map((c) => ({
        productComponentMaterialId: c.productComponentMaterialId,
        quantity: defect.quantity,
      })),
    });
  }, [defect, components.data, form]);

  const handleFinish = (values: FormValues) => {
    if (!defect) return;
    create.mutate(
      {
        requestType: REQUEST_TYPE.ReplacementCutting,
        title: `Cắt bù ${defect.defectCode}`,
        content: values.content?.trim() || null,
        orderId: defect.orderId,
        defectRecordId: defect.defectRecordId,
        lines: values.panels.map((p) => ({
          orderLineId: defect.orderLineId,
          productComponentMaterialId: p.productComponentMaterialId ?? null,
          quantity: p.quantity,
        })),
      },
      {
        onSuccess: () => {
          void message.success(text.done);
          void queryClient.invalidateQueries({ queryKey: PRODUCTION_KEY });
          onClose();
        },
      },
    );
  };

  return (
    <Modal
      open={defect !== null}
      width={MODAL_WIDTH.sm}
      title={text.title}
      okText={text.submit}
      cancelText={MESSAGES.common.cancel}
      confirmLoading={create.isPending}
      onOk={() => form.submit()}
      okButtonProps={{ disabled: formErrors.hasError }}
      onCancel={onClose}
      destroyOnHidden
    >
      {defect && (
        <Descriptions size="small" column={1} style={{ marginBottom: 12 }}>
          <Descriptions.Item label={text.defect}>
            {`${defect.defectCode} · ${defect.orderCode} · ${defect.productCode} · ${defect.quantity} sản phẩm hủy (${formatDate(defect.workDate)})`}
          </Descriptions.Item>
        </Descriptions>
      )}
      <HintTip text={text.hint} />

      <Form
        onFieldsChange={formErrors.onFieldsChange}
        form={form}
        layout="vertical"
        onFinish={handleFinish}
        disabled={create.isPending}
      >
        <Form.Item label={text.panels} required style={{ marginBottom: 8 }}>
          <Form.List name="panels">
            {(fields, { add, remove }) => (
              <Space direction="vertical" style={{ width: '100%' }}>
                {fields.map((field) => (
                  <Space key={field.key} align="baseline" style={{ display: 'flex' }}>
                    <Form.Item
                      name={[field.name, 'productComponentMaterialId']}
                      rules={[{ required: true, message: text.panelRequired }]}
                      style={{ marginBottom: 0 }}
                    >
                      <Select
                        placeholder={text.panelName}
                        loading={components.isLoading}
                        style={{ width: 280 }}
                        options={withoutPicked(
                          (components.data ?? []).map((c) => ({
                            value: c.productComponentMaterialId,
                            label:
                              c.piecesPerGarment > 1
                                ? `${c.componentName} (×${c.piecesPerGarment}${/tay/i.test(c.componentName) && c.piecesPerGarment === 2 ? ': gồm tay trái + tay phải' : ''})`
                                : c.componentName,
                          })),
                          (panels ?? []).map((p) => p?.productComponentMaterialId),
                          panels?.[field.name]?.productComponentMaterialId,
                        )}
                      />
                    </Form.Item>
                    <Form.Item
                      name={[field.name, 'quantity']}
                      rules={[
                        {
                          required: true,
                          type: 'number',
                          min: 1,
                          max: defect?.quantity,
                          message: text.qtyRange,
                        },
                      ]}
                      style={{ marginBottom: 0 }}
                    >
                      <QtyInput min={1} placeholder={text.quantity} />
                    </Form.Item>
                    {fields.length > 1 && (
                      <MinusCircleOutlined onClick={() => remove(field.name)} />
                    )}
                  </Space>
                ))}
                <Button
                  type="dashed"
                  icon={<PlusOutlined />}
                  onClick={() => add({ productComponentMaterialId: undefined, quantity: 1 })}
                >
                  {text.addPanel}
                </Button>
              </Space>
            )}
          </Form.List>
        </Form.Item>
        <Form.Item name="content" label={optionalLabel(text.content)}>
          <Input.TextArea rows={2} maxLength={500} showCount />
        </Form.Item>
      </Form>
    </Modal>
  );
}
