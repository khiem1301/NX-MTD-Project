import { useState } from 'react';
import { Button, Flex, InputNumber, Typography } from 'antd';
import { DataTable } from '@/components/common/DataTable';
import { MESSAGES } from '@/constants/messages';
import type { GradeCriterion } from '../api/gradeCriteriaApi';
import { gradeCriterionWarning, type PercentField } from '../utils/gradeCriteriaWarnings';

const text = MESSAGES.gradeCriteria;

const FIELDS: { field: PercentField; max: number }[] = [
  { field: 'minEfficiencyPercent', max: 1000 },
  { field: 'maxDefectRatePercent', max: 100 },
  { field: 'maxAbsenceRatePercent', max: 100 },
];

type GradeCriteriaFormProps = {
  initial: GradeCriterion[];
  isSaving: boolean;
  onSave: (items: GradeCriterion[]) => void;
};

export function GradeCriteriaForm({ initial, isSaving, onSave }: GradeCriteriaFormProps) {
  const [items, setItems] = useState(initial);
  const change = (gradeCode: string, field: PercentField, value: number | null) =>
    setItems((rows) =>
      rows.map((r) => (r.gradeCode === gradeCode ? { ...r, [field]: value } : r)),
    );

  return (
    <Flex vertical gap={12} align="flex-start">
      <DataTable<GradeCriterion>
        rowKey="gradeCode"
        pagination={false}
        dataSource={items}
        columns={[
          { title: text.grade, dataIndex: 'gradeCode', sorter: false },
          ...FIELDS.map(({ field, max }) => ({
            title: text[field],
            key: field,
            render: (_: unknown, row: GradeCriterion, index: number) => {
              const warning = gradeCriterionWarning(items, index, field);
              return (
                <>
                  <InputNumber<number>
                    aria-label={`${text[field]} ${row.gradeCode}`}
                    min={0}
                    max={max}
                    suffix="%"
                    status={warning ? 'warning' : undefined}
                    disabled={isSaving}
                    value={row[field]}
                    onChange={(value) => change(row.gradeCode, field, value)}
                  />
                  {warning && (
                    <Typography.Text type="warning" style={{ display: 'block', fontSize: 12 }}>
                      {warning}
                    </Typography.Text>
                  )}
                </>
              );
            },
          })),
        ]}
      />
      <Button type="primary" loading={isSaving} onClick={() => onSave(items)}>
        {text.save}
      </Button>
    </Flex>
  );
}
