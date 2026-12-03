import { Checkbox, Form, Modal, Typography } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { AppDatePicker } from '@/components/common/DateInputs';
import { MODAL_WIDTH } from '@/components/common/modalSize';
import { QtyInput } from '@/components/common/QtyInput';
import { MESSAGES } from '@/constants/messages';
import { useFormErrors } from '@/hooks/useFormErrors';
import { fill, toApiDate } from '@/utils/format';
import { PIECE_RATE_LIMITS, PRODUCTION_TEXT } from '../constants';
import { useConfirmRateBudget } from '../hooks/useConfirmRateBudget';
import { useSetProductRate } from '../hooks/useProductRates';

const text = PRODUCTION_TEXT.productRates;

type FormValues = { totalPrice: number; effectiveDate: Dayjs; submit: boolean };

type ProductRateModalProps = { productId: number; productLabel: string; onClose: () => void };

/**
 * DEV-ALL-215: Kế toán đặt giá tổng của mã hàng; máy chủ chia cho mọi công đoạn đang dùng theo TGQĐ. Trang chỉ gắn hộp thoại
 * khi đang mở nên form tự reset mỗi lần mở.
 */
export function ProductRateModal({ productId, productLabel, onClose }: ProductRateModalProps) {
  const [form] = Form.useForm<FormValues>();
  const formErrors = useFormErrors(form);
  const save = useSetProductRate();
  const confirmBudget = useConfirmRateBudget();

  const handleFinish = (values: FormValues) =>
    confirmBudget(productId, values.totalPrice, () =>
      save.mutate(
        {
          body: {
            productId,
            totalPrice: values.totalPrice,
            effectiveDate: toApiDate(values.effectiveDate),
            submit: values.submit,
          },
        },
        { onSuccess: onClose },
      ),
    );

  return (
    <Modal
      open
      width={MODAL_WIDTH.sm}
      title={fill(text.setTitle, productLabel)}
      okText={MESSAGES.common.save}
      cancelText={MESSAGES.common.cancel}
      confirmLoading={save.isPending}
      okButtonProps={{ disabled: formErrors.hasError }}
      onOk={() => form.submit()}
      onCancel={onClose}
    >
      <Typography.Paragraph type="secondary">{text.setHint}</Typography.Paragraph>
      <Form
        form={form}
        layout="vertical"
        disabled={save.isPending}
        onFieldsChange={formErrors.onFieldsChange}
        initialValues={{ effectiveDate: dayjs(), submit: true }}
        onFinish={handleFinish}
      >
        <Form.Item
          name="totalPrice"
          label={text.totalPrice}
          rules={[
            {
              required: true,
              type: 'number',
              min: PIECE_RATE_LIMITS.min,
              message: text.totalPriceRequired,
            },
            { type: 'number', max: PIECE_RATE_LIMITS.max, message: text.totalPriceMax },
          ]}
        >
          <QtyInput style={{ width: '100%' }} decimals={2} max={PIECE_RATE_LIMITS.max} />
        </Form.Item>
        <Form.Item
          name="effectiveDate"
          label={text.effectiveDate}
          rules={[{ required: true, message: PRODUCTION_TEXT.required }]}
        >
          <AppDatePicker allowClear={false} />
        </Form.Item>
        <Form.Item name="submit" valuePropName="checked" style={{ marginBottom: 0 }}>
          <Checkbox>{text.submitNow}</Checkbox>
        </Form.Item>
      </Form>
    </Modal>
  );
}
