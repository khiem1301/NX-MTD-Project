import type { ReactNode } from 'react';
import { Checkbox, Flex, Select, Typography } from 'antd';
import dayjs, { type Dayjs } from 'dayjs';
import { AppDatePicker } from '@/components/common/DateInputs';
import { QtyInput } from '@/components/common/QtyInput';
import { PIECE_RATE_LIMITS, PRODUCTION_TEXT } from '../constants';
import { RateBudgetAlert } from './RateBudgetAlert';
import type { OperationImportPreview } from '../types';

const text = PRODUCTION_TEXT.operations.import;

/** Hạ ô chọn xuống ngang các ô nhập (chiều cao nhãn cộng nửa chênh lệch). */
const CHECKBOX_OFFSET_TOP = 31;

type FieldProps = {
  id: string;
  label: string;
  isRequired?: boolean;
  error?: string;
  children: ReactNode;
};

/** Một ô tùy chọn: nhãn nằm trên ô nhập để các ô xếp thẳng một hàng; ô bắt buộc có dấu * và lỗi ngay dưới ô. */
function Field({ id, label, isRequired, error, children }: FieldProps) {
  return (
    <Flex vertical gap={4}>
      <span>
        {isRequired && (
          <Typography.Text type="danger" aria-hidden>
            {'* '}
          </Typography.Text>
        )}
        <Typography.Text id={id}>{label}</Typography.Text>
      </span>
      {children}
      {error && (
        <Typography.Text type="danger" role="alert">
          {error}
        </Typography.Text>
      )}
    </Flex>
  );
}

type OperationImportOptionsProps = {
  data: OperationImportPreview;
  productId: number;
  totalPrice: number | null;
  effectiveDate: Dayjs;
  submitRates: boolean;
  finalStt: number | undefined;
  finalOptions: { value: number; label: string }[];
  onSheetChange: (sheetName: string) => void;
  onFinalSttChange: (value: number | undefined) => void;
  onTotalPriceChange: (value: number | null) => void;
  onEffectiveDateChange: (date: Dayjs) => void;
  onSubmitRatesChange: (checked: boolean) => void;
};

/**
 * Tùy chọn nhập: giá tổng (DEV-ALL-213, chia thành đơn giá từng công đoạn), ngày hiệu lực, gửi duyệt luôn; chọn sheet chỉ khi
 * file có nhiều bảng, công đoạn cuối luôn hiện (DEV-ALL-238), bắt buộc khi mã hàng chưa có
 * (DEV-ALL-237).
 */
export function OperationImportOptions(props: OperationImportOptionsProps) {
  const { data, finalStt, finalOptions } = props;
  const isTotalMissing = props.totalPrice === null || props.totalPrice <= 0;
  const isFinalMissing = !data.productHasFinalStep && finalStt === undefined;
  return (
    <Flex wrap gap={16} align="flex-start">
      <Field
        id="operation-import-total"
        label={text.totalPrice}
        isRequired
        error={isTotalMissing ? text.totalPriceRequired : undefined}
      >
        <QtyInput
          aria-labelledby="operation-import-total"
          aria-required
          status={isTotalMissing ? 'error' : undefined}
          style={{ width: 220 }}
          decimals={2}
          max={PIECE_RATE_LIMITS.max}
          placeholder={text.totalPricePlaceholder}
          value={props.totalPrice}
          onChange={props.onTotalPriceChange}
        />
        <RateBudgetAlert productId={props.productId} totalPrice={props.totalPrice} />
      </Field>
      <Field id="operation-import-date" label={text.effectiveDate}>
        <AppDatePicker
          aria-labelledby="operation-import-date"
          allowClear={false}
          value={props.effectiveDate}
          onChange={(v) => props.onEffectiveDateChange(v ?? dayjs())}
        />
      </Field>
      {data.sheetNames.length > 1 && (
        <Field id="operation-import-sheet" label={text.sheet}>
          <Select
            aria-labelledby="operation-import-sheet"
            style={{ width: 200 }}
            value={data.sheetName}
            options={data.sheetNames.map((s) => ({ value: s, label: s }))}
            onChange={props.onSheetChange}
          />
        </Field>
      )}
      <Field
        id="operation-import-final"
        label={text.finalStep}
        isRequired
        error={isFinalMissing ? text.finalStepRequired : undefined}
      >
        <Select
          aria-labelledby="operation-import-final"
          aria-required
          status={isFinalMissing ? 'error' : undefined}
          allowClear
          showSearch
          optionFilterProp="label"
          style={{ width: 260 }}
          placeholder={data.currentFinalStep ?? text.finalStepPlaceholder}
          value={finalStt}
          options={finalOptions}
          onChange={props.onFinalSttChange}
        />
      </Field>
      <Checkbox
        style={{ marginTop: CHECKBOX_OFFSET_TOP }}
        checked={props.submitRates}
        onChange={(e) => props.onSubmitRatesChange(e.target.checked)}
      >
        {text.submitRates}
      </Checkbox>
    </Flex>
  );
}
