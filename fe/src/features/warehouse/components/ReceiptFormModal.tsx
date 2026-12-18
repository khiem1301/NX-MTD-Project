import { Button, Col, Form, Input, Modal, Radio, Row, Select, Space, Typography } from 'antd';
import { useFormErrors } from '@/hooks/useFormErrors';
import { DeleteOutlined } from '@ant-design/icons';
import { AttachmentGallery } from '@/components/common/attachments';
import { OptionalNoteField } from '@/components/common/OptionalNoteField';
import { PhotoPicker } from '@/components/common/attachments';
import { ATTACHMENT_OWNER, ATTACHMENT_PURPOSE } from '@/types/attachment';
import { OrderSelect } from '@/components/common/OrderSelect';
import { MESSAGES } from '@/constants/messages';
import { LABELS, MATERIAL_SOURCE, MAX_RECEIPT_PHOTOS, SOURCE_LABEL } from '../constants';
import type { MaterialReceipt, ReceiptPreset } from '../types';
import { MODAL_WIDTH } from '@/components/common/modalSize';
import { AppDatePicker } from '@/components/common/DateInputs';
import { QtyInput } from '@/components/common/QtyInput';
import { MATERIAL_QTY_DECIMALS, MAX_MATERIAL_QTY } from '@/constants/quantity';
import { useReceiptForm } from '../hooks/useReceiptForm';
import { optionalLabel } from '@/utils/optionalLabel';
import { formatQty } from '@/utils/format';
import { maxQtyRule } from '@/utils/qtyLimit';

export type ReceiptFormModalProps = {
  open: boolean;
  receipt: MaterialReceipt | null;
  /** Điền sẵn khi lập từ màn NVL chờ nhận (bỏ qua khi sửa phiếu). */
  preset?: ReceiptPreset | null;
  onClose: () => void;
};

/** Bề rộng các cột của dòng NVL (lưới 24 phần); nút xóa ở cột cuối tự co theo nội dung. */
const COL = {
  material: { flex: '1 1 0', style: { minWidth: 0 } },
  outstanding: { flex: '0 0 120px' },
  accepted: { flex: '0 0 150px' },
  unit: { flex: '0 0 80px' },
};

const SOURCE_OPTIONS = [MATERIAL_SOURCE.CUSTOMER, MATERIAL_SOURCE.SUPPLIER].map((value) => ({
  value,
  label: SOURCE_LABEL[value],
}));

/**
 * UC37: Thủ kho lập / sửa phiếu nhập NVL. Khách cấp: chọn đơn hàng rồi NVL của đơn. Nhà cung cấp (TH-12): chọn đơn mua đã đặt,
 * mỗi dòng là một dòng đơn mua (đơn giá lấy từ đơn mua), số nhập không vượt số còn phải nhận. Thủ kho chỉ nhập số đạt: hàng thiếu
 * do hệ thống tự tính khi nhận đủ số lần giao dự kiến.
 */
export function ReceiptFormModal({ open, receipt, preset = null, onClose }: ReceiptFormModalProps) {
  const {
    save,
    isSupplier,
    purchaseOrders,
    resetLines,
    handleFinish,
    rowOptions,
    purchaseOrderOptions,
    addableOptions,
    optionOfRow,
    handleClose,
    required,
    photoRule,
    form,
  } = useReceiptForm({ open, receipt, preset, onClose });
  const formErrors = useFormErrors(form);

  return (
    <Modal
      open={open}
      width={MODAL_WIDTH.lg}
      title={receipt ? `${MESSAGES.common.edit} ${receipt.receiptCode}` : LABELS.receiptsTitle}
      okText={MESSAGES.common.save}
      cancelText={MESSAGES.common.cancel}
      confirmLoading={save.isPending}
      onOk={() => form.submit()}
      okButtonProps={{ disabled: formErrors.hasError }}
      onCancel={handleClose}
      destroyOnHidden
    >
      <Form
        form={form}
        onFieldsChange={formErrors.onFieldsChange}
        layout="vertical"
        onFinish={handleFinish}
        disabled={save.isPending}
      >
        <Space wrap align="start">
          <Form.Item name="source" label={LABELS.receiptSource} rules={required}>
            <Radio.Group
              options={SOURCE_OPTIONS}
              optionType="button"
              disabled={receipt !== null}
              onChange={resetLines}
            />
          </Form.Item>
          {isSupplier ? (
            <Form.Item name="purchaseOrderId" label={LABELS.purchaseOrder} rules={required}>
              <Select
                showSearch
                optionFilterProp="label"
                placeholder={LABELS.selectPurchaseOrder}
                options={purchaseOrderOptions}
                loading={purchaseOrders.isFetching}
                style={{ width: 420 }}
                onChange={resetLines}
              />
            </Form.Item>
          ) : (
            <Form.Item name="orderId" label={LABELS.order} rules={required}>
              <OrderSelect onChange={resetLines} />
            </Form.Item>
          )}
          <Form.Item name="receiptDate" label={LABELS.receiptDate} rules={required}>
            <AppDatePicker />
          </Form.Item>
        </Space>
        <Form.List name="lines">
          {(fields, { add, remove }) => (
            <>
              <Row gutter={8} style={{ marginBottom: 4 }}>
                <Col {...COL.material}>
                  <Typography.Text strong>{LABELS.receiptLineMaterial}</Typography.Text>
                </Col>
                <Col {...COL.outstanding}>
                  <Typography.Text strong>{LABELS.receiptLineOutstanding}</Typography.Text>
                </Col>
                <Col {...COL.accepted}>
                  <Typography.Text strong>{LABELS.acceptedQty}</Typography.Text>
                </Col>
                <Col {...COL.unit}>
                  <Typography.Text strong>{LABELS.receiptLineUnit}</Typography.Text>
                </Col>
              </Row>
              {fields.map((field) => {
                const option = optionOfRow(field.name);
                return (
                  <Row key={field.key} gutter={8} align="top">
                    <Col {...COL.material}>
                      <Form.Item
                        name={[field.name, isSupplier ? 'purchaseOrderLineId' : 'orderMaterialId']}
                        rules={required}
                      >
                        {/* Ô chọn chỉ hiện NVL; tình trạng nhận (còn phải nhận / đã đủ) nằm trong danh sách thả xuống. */}
                        <Select
                          placeholder={isSupplier ? LABELS.purchaseLine : LABELS.material}
                          options={rowOptions(field.name).map((o) => ({ ...o, text: o.material }))}
                          optionLabelProp="text"
                          showSearch
                          optionFilterProp="label"
                        />
                      </Form.Item>
                    </Col>
                    <Col {...COL.outstanding}>
                      <Input
                        readOnly
                        aria-label={LABELS.receiptLineOutstanding}
                        value={option ? formatQty(Math.max(0, option.outstanding)) : ''}
                        style={{ textAlign: 'right' }}
                      />
                    </Col>
                    <Col {...COL.accepted}>
                      {/* Vượt số còn phải nhận chỉ cảnh báo, không chặn lưu (BE vẫn kiểm khi lưu / xác nhận). */}
                      <Form.Item
                        name={[field.name, 'acceptedQty']}
                        rules={[
                          ...required,
                          maxQtyRule(option ? Math.max(0, option.outstanding) : undefined, {
                            message: LABELS.overOutstandingQty,
                            warningOnly: true,
                          }),
                        ]}
                      >
                        <QtyInput
                          decimals={MATERIAL_QTY_DECIMALS}
                          max={MAX_MATERIAL_QTY}
                          min={0}
                          style={{ width: '100%' }}
                        />
                      </Form.Item>
                    </Col>
                    <Col {...COL.unit}>
                      <Input readOnly aria-label={LABELS.receiptLineUnit} value={option?.unit ?? ''} />
                    </Col>
                    <Col flex="none">
                      <Button
                        icon={<DeleteOutlined />}
                        aria-label={MESSAGES.common.delete}
                        onClick={() => remove(field.name)}
                        disabled={fields.length === 1}
                      />
                    </Col>
                  </Row>
                );
              })}
              <Select
                placeholder={LABELS.addReceiptLine}
                value={null}
                disabled={addableOptions.length === 0}
                style={{ width: 420 }}
                options={addableOptions.map(({ value, label }) => ({ value, label }))}
                onChange={(value: number) => {
                  const option = addableOptions.find((o) => o.value === value);
                  if (!option) return;
                  add({
                    [isSupplier ? 'purchaseOrderLineId' : 'orderMaterialId']: value,
                    acceptedQty: option.outstanding,
                  });
                }}
              />
            </>
          )}
        </Form.List>
        <Form.Item
          name="photos"
          required
          label={LABELS.documentPhotos}
          extra={LABELS.documentPhotosHint}
          rules={[photoRule]}
          style={{ marginTop: 16 }}
        >
          {receipt ? (
            <AttachmentGallery
              ownerType={ATTACHMENT_OWNER.MaterialReceipt}
              ownerId={receipt.materialReceiptId}
              canEdit
              maxFiles={MAX_RECEIPT_PHOTOS}
              purpose={ATTACHMENT_PURPOSE.DocumentPhoto}
            />
          ) : (
            <PhotoPicker maxFiles={MAX_RECEIPT_PHOTOS} />
          )}
        </Form.Item>
        <OptionalNoteField label={optionalLabel(LABELS.note)}>
          <Input.TextArea rows={2} maxLength={1000} showCount />
        </OptionalNoteField>
      </Form>
    </Modal>
  );
}
