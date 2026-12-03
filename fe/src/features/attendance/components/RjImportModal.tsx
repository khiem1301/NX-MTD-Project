import { useState } from 'react';
import { Form, Modal, Select, Typography } from 'antd';
import { MESSAGES } from '@/constants/messages';
import { useGradeCodeLookup } from '@/hooks/useHrLookups';
import type { RjEmployee } from '@/types/rjEmployee';
import { ATTENDANCE_TEXT } from '../constants';

const text = ATTENDANCE_TEXT.rj;

type RjImportModalProps = {
  /** Nhân viên RJ đang tạo; null = đóng. */
  row: RjEmployee | null;
  loading: boolean;
  onCancel: () => void;
  onConfirm: (row: RjEmployee, gradeCode: string | undefined) => void;
};

/** Tạo công nhân từ NV trên RJ; có thể đặt luôn bậc thợ (DEV-ALL-222), bỏ trống thì chưa có bậc. */
export function RjImportModal({ row, loading, onCancel, onConfirm }: RjImportModalProps) {
  const [gradeCode, setGradeCode] = useState<string | undefined>();
  const grades = useGradeCodeLookup();

  return (
    <Modal
      open={row !== null}
      title={text.import}
      okText={text.import}
      cancelText={MESSAGES.common.cancel}
      confirmLoading={loading}
      onCancel={onCancel}
      onOk={() => row && onConfirm(row, gradeCode)}
      afterClose={() => setGradeCode(undefined)}
      destroyOnHidden
    >
      <Typography.Paragraph>
        {row
          ? text.importConfirm
              .replace('{0}', row.fullName)
              .replace('{1}', String(row.attendanceCode))
          : null}
      </Typography.Paragraph>
      <Form layout="vertical">
        <Form.Item label={text.gradeLabel} style={{ marginBottom: 0 }}>
          <Select
            allowClear
            placeholder={text.gradePlaceholder}
            options={grades.options}
            loading={grades.isLoading}
            value={gradeCode}
            onChange={setGradeCode}
          />
        </Form.Item>
      </Form>
    </Modal>
  );
}
