import { Form, Modal, message } from 'antd';
import { useFormErrors } from '@/hooks/useFormErrors';
import { OrderSelect } from '@/components/common/OrderSelect';
import { MESSAGES } from '@/constants/messages';
import { fill } from '@/utils/format';
import { PRODUCTION_TEXT } from '../constants';
import { useCopyAssignments } from '../hooks/useAssignments';
import { HintTip } from '@/components/common/HintTip';

const text = PRODUCTION_TEXT.assignments;
const required = [{ required: true, message: PRODUCTION_TEXT.required }];

export function CopyModal({
  open,
  toOrderId,
  onClose,
}: {
  open: boolean;
  toOrderId: number;
  onClose: () => void;
}) {
  const [form] = Form.useForm<{ fromOrderId: number }>();
  const formErrors = useFormErrors(form);
  const copy = useCopyAssignments();

  return (
    <Modal
      open={open}
      title={text.copyTitle}
      okText={MESSAGES.common.save}
      cancelText={MESSAGES.common.cancel}
      confirmLoading={copy.isPending}
      onOk={() => form.submit()}
      okButtonProps={{ disabled: formErrors.hasError }}
      onCancel={onClose}
      destroyOnHidden
    >
      <HintTip text={text.copyHint} />
      <Form
        onFieldsChange={formErrors.onFieldsChange}
        form={form}
        layout="vertical"
        preserve={false}
        onFinish={(values) =>
          copy.mutate(
            { fromOrderId: values.fromOrderId, toOrderId },
            {
              onSuccess: (count) => {
                if (count === 0) void message.info(text.done.noneCopied);
                else void message.success(fill(text.done.copied, count));
                onClose();
              },
            },
          )
        }
      >
        <Form.Item
          name="fromOrderId"
          label={text.copyFrom}
          rules={[
            ...required,
            {
              validator: (_, value) =>
                value === toOrderId
                  ? Promise.reject(new Error(text.copySameOrder))
                  : Promise.resolve(),
            },
          ]}
        >
          <OrderSelect width="100%" />
        </Form.Item>
      </Form>
    </Modal>
  );
}
