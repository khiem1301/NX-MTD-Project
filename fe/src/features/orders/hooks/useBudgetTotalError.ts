import { Form, type FormInstance } from 'antd';
import { budgetTotalError } from '../utils/budgetTotal';
import type { HeaderValues } from './useOrderForm';

/** Lỗi tổng của hai ô tỷ lệ đang nhập. */
export const useBudgetTotalError = (form: FormInstance<HeaderValues>) => {
  const material = Form.useWatch('materialBudgetPercent', { form, preserve: true });
  const labor = Form.useWatch('laborBudgetPercent', { form, preserve: true });
  return budgetTotalError(material, labor);
};
