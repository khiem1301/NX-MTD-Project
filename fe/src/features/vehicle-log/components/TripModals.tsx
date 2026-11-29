import { Form, Input, Modal, Select } from 'antd';
import { useFormErrors } from '@/hooks/useFormErrors';
import { QtyInput } from '@/components/common/QtyInput';
import { FORM_HINT_BELOW_CLASS } from '@/components/common/formHint';
import dayjs, { type Dayjs } from 'dayjs';
import { MESSAGES } from '@/constants/messages';
import { MAX_PAGE_SIZE } from '@/constants/pagination';
import { VEHICLE_LIMITS, VL_LABELS } from '../constants';
import { useStartTrip, useVehicles } from '../hooks/useVehicleLog';
import { API_DATE, fill, formatQty } from '@/utils/format';
import { AppDatePicker } from '@/components/common/DateInputs';

const required = [{ required: true, message: MESSAGES.common.required }];

type StartForm = {
  vehicleId: number;
  tripDate: Dayjs;
  driverName: string;
  purpose?: string;
  odometerStart: number;
};

/**
 * UC35: ghi chuyến mới. Km cuối chuyến trước hiện thành gợi ý dưới ô km đầu, người dùng tự nhập số trên đồng hồ (DEV-ALL-194).
 * Km đầu không liền với km cuối chuyến trước vẫn lưu được nhưng bị cảnh báo (MSG30).
 */
export function TripStartModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  const [form] = Form.useForm<StartForm>();
  const formErrors = useFormErrors(form);
  const vehicles = useVehicles({ status: 'ACTIVE', page: 1, pageSize: MAX_PAGE_SIZE });
  const start = useStartTrip();
  const vehicleId = Form.useWatch('vehicleId', form);
  const lastOdometer = vehicles.data?.items.find((x) => x.vehicleId === vehicleId)?.lastOdometer;

  return (
    <Modal
      open={open}
      title={VL_LABELS.startTrip}
      okText={MESSAGES.common.save}
      cancelText={MESSAGES.common.cancel}
      confirmLoading={start.isPending}
      onOk={() => form.submit()}
      okButtonProps={{ disabled: formErrors.hasError }}
      onCancel={onClose}
      destroyOnHidden
    >
      <Form
        onFieldsChange={formErrors.onFieldsChange}
        form={form}
        layout="vertical"
        disabled={start.isPending}
        initialValues={{ tripDate: dayjs() }}
        onFinish={(v) =>
          start.mutate(
            {
              vehicleId: v.vehicleId,
              tripDate: v.tripDate.format(API_DATE),
              driverName: v.driverName.trim(),
              purpose: v.purpose?.trim() || undefined,
              odometerStart: v.odometerStart,
            },
            { onSuccess: onClose },
          )
        }
      >
        <Form.Item name="vehicleId" label={VL_LABELS.vehicle} rules={required}>
          <Select
            placeholder={VL_LABELS.selectVehicle}
            loading={vehicles.isLoading}
            // Đổi xe thì bỏ số đã gõ: số đó là của đồng hồ xe trước.
            onChange={() => form.resetFields(['odometerStart'])}
            options={(vehicles.data?.items ?? []).map((x) => ({
              value: x.vehicleId,
              label: `${x.plateNumber} · ${x.vehicleType}`,
            }))}
          />
        </Form.Item>
        <Form.Item name="tripDate" label={VL_LABELS.date} rules={required}>
          <AppDatePicker disabledDate={(d) => d.isAfter(dayjs(), 'day')} />
        </Form.Item>
        <Form.Item
          name="driverName"
          label={VL_LABELS.driver}
          rules={[{ required: true, whitespace: true, message: MESSAGES.common.required }]}
        >
          <Input maxLength={100} />
        </Form.Item>
        <Form.Item name="purpose" label={VL_LABELS.purpose}>
          <Input maxLength={300} />
        </Form.Item>
        <Form.Item
          name="odometerStart"
          label={VL_LABELS.odometerStart}
          rules={[
            ...required,
            {
              validator: async (_rule, value?: number | null) => {
                if (
                  lastOdometer !== null &&
                  lastOdometer !== undefined &&
                  value !== null &&
                  value !== undefined &&
                  value < lastOdometer
                )
                  throw new Error(
                    fill(VL_LABELS.odometerStartBelowPrevious, formatQty(lastOdometer)),
                  );
              },
            },
          ]}
          className={FORM_HINT_BELOW_CLASS}
          extra={
            lastOdometer === null || lastOdometer === undefined
              ? undefined
              : fill(VL_LABELS.odometerStartHint, formatQty(lastOdometer))
          }
        >
          <QtyInput min={0} max={VEHICLE_LIMITS.maxOdometer} style={{ width: 200 }} />
        </Form.Item>
      </Form>
    </Modal>
  );
}
