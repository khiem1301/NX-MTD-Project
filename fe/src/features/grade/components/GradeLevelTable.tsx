import { useState } from 'react';
import { PlusOutlined } from '@ant-design/icons';
import { Button, Space } from 'antd';
import { DataTable } from '@/components/common/DataTable';
import { DebouncedSearch } from '@/components/common/DebouncedSearch';
import { FilterSelect } from '@/components/common/FilterSelect';
import { QueryError } from '@/components/common/QueryError';
import { TableToolbar } from '@/components/common/TableToolbar';
import { normalizeText } from '@/utils/text';
import { GR_LABELS } from '../constants';
import {
  useDeleteGradeCode,
  useGradeCodes,
  useGradeLevels,
  useUpdateGradeCode,
} from '../hooks/useGrade';
import { useGradeCriteriaEditor } from '../hooks/useGradeCriteriaEditor';
import type { GradeCode } from '../types';
import { ChangeAmountModal } from './ChangeAmountModal';
import { gradeCodeColumns } from './gradeCodeColumns';
import { GradeCodeFormModal } from './GradeCodeFormModal';
import { LevelHistoryModal } from './LevelHistoryModal';
import { HintTip } from '@/components/common/HintTip';
import { MESSAGES } from '@/constants/messages';

/** Admin: bậc thợ và mức tiền bậc trong một bảng (mỗi dòng một bậc). Thêm bậc kèm luôn mức tiền đầu tiên. */
export function GradeLevelTable() {
  const codes = useGradeCodes();
  const levels = useGradeLevels();
  const update = useUpdateGradeCode();
  const remove = useDeleteGradeCode();
  const criteria = useGradeCriteriaEditor();
  const [adding, setAdding] = useState(false);
  const [changing, setChanging] = useState<GradeCode | null>(null);
  const [viewing, setViewing] = useState<GradeCode | null>(null);
  const [keyword, setKeyword] = useState('');
  const [statusFilter, setStatusFilter] = useState<GradeCode['status']>();
  const all = levels.data ?? [];
  const needle = normalizeText(keyword.trim());
  const visible = (codes.data ?? []).filter(
    (c) =>
      (statusFilter === undefined || c.status === statusFilter) &&
      (needle === '' || normalizeText(c.gradeCode).includes(needle)),
  );

  const columns = gradeCodeColumns({
    levels: all,
    onView: setViewing,
    onChangeAmount: setChanging,
    onToggleStatus: (row) =>
      update.mutate({
        code: row.gradeCode,
        body: { status: row.status === 'Active' ? 'Inactive' : 'Active' },
      }),
    onRemove: (row) => remove.mutate(row.gradeCode),
  });
  // Cột mốc % đứng trước cột thao tác.
  columns.splice(columns.length - 1, 0, ...criteria.columns);

  return (
    <>
      <TableToolbar
        filters={
          <>
            <DebouncedSearch
              allowClear
              placeholder={GR_LABELS.searchGrade}
              onSearch={(k) => setKeyword(k)}
              style={{ width: 260 }}
            />
            <FilterSelect
              value={statusFilter}
              placeholder={GR_LABELS.status}
              options={[
                { value: 'Active', label: GR_LABELS.active },
                { value: 'Inactive', label: GR_LABELS.inactive },
              ]}
              onChange={(v?: GradeCode['status']) => setStatusFilter(v)}
              style={{ width: 160 }}
            />
          </>
        }
        actions={
          <Space>
            <Button
              disabled={!criteria.isDirty}
              loading={criteria.isSaving}
              onClick={criteria.save}
            >
              {MESSAGES.gradeCriteria.save}
            </Button>
            <Button type="primary" icon={<PlusOutlined />} onClick={() => setAdding(true)}>
              {GR_LABELS.addCode}
            </Button>
          </Space>
        }
      />
      <QueryError
        error={codes.error ?? levels.error ?? criteria.error}
        onRetry={() => void codes.refetch()}
      />
      <DataTable
        rowKey="gradeCode"
        columns={columns}
        dataSource={visible}
        loading={codes.isFetching || levels.isFetching}
        pagination={false}
      />
      <div style={{ marginTop: 12 }}>
        <HintTip text={GR_LABELS.codeHint} />
        <HintTip text={MESSAGES.gradeCriteria.hint} />
      </div>
      <GradeCodeFormModal open={adding} onClose={() => setAdding(false)} />
      <ChangeAmountModal code={changing} rows={all} onClose={() => setChanging(null)} />
      <LevelHistoryModal code={viewing} rows={all} onClose={() => setViewing(null)} />
    </>
  );
}
