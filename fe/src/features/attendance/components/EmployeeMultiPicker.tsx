import { useState } from 'react';
import { Button, Select, Space, Tag, Typography } from 'antd';
import { useTeamLookup, useTeamMemberLookup } from '@/hooks/useHrLookups';
import { fill } from '@/utils/format';
import { ATTENDANCE_TEXT } from '../constants';

/** Nhân viên đã chọn: giữ cả nhãn để hiện lại khi người dùng đổi sang tổ khác. */
export type PickedEmployee = { employeeId: number; label: string };

type Props = {
  value?: PickedEmployee[];
  onChange?: (employees: PickedEmployee[]) => void;
  disabled?: boolean;
};

const text = ATTENDANCE_TEXT.adjust;

/**
 * DEV-ALL-249 — chọn nhiều nhân viên để chấm hộ một lúc: chọn tổ rồi chọn (hoặc thêm cả tổ); người đã chọn ở tổ khác vẫn giữ lại và
 * hiện thành thẻ bên dưới, bấm x để bỏ.
 */
export function EmployeeMultiPicker({ value, onChange, disabled }: Props) {
  const [teamId, setTeamId] = useState<number | null>(null);
  const teams = useTeamLookup();
  const members = useTeamMemberLookup(teamId);
  const picked = value ?? [];

  const memberItems = (members.data ?? []).map((m) => ({
    employeeId: m.employeeId,
    label: `${m.employeeCode} - ${m.fullName}`,
  }));
  const memberIds = new Set(memberItems.map((m) => m.employeeId));
  const pickedInTeam = picked.filter((p) => memberIds.has(p.employeeId)).map((p) => p.employeeId);

  const setTeamSelection = (ids: number[]) => {
    const others = picked.filter((p) => !memberIds.has(p.employeeId));
    onChange?.([...others, ...memberItems.filter((m) => ids.includes(m.employeeId))]);
  };

  return (
    <Space direction="vertical" style={{ width: '100%' }}>
      <Space.Compact style={{ width: '100%' }}>
        <Select<number>
          style={{ width: '35%' }}
          placeholder={text.team}
          aria-label={text.team}
          loading={teams.isLoading}
          disabled={disabled}
          value={teamId ?? undefined}
          options={(teams.data ?? []).map((t) => ({ value: t.teamId, label: t.teamCode }))}
          onChange={setTeamId}
        />
        <Select<number[]>
          mode="multiple"
          showSearch
          style={{ width: '65%' }}
          optionFilterProp="label"
          maxTagCount="responsive"
          placeholder={text.memberPlaceholder}
          aria-label={text.employee}
          loading={members.isLoading}
          disabled={disabled || teamId === null}
          value={pickedInTeam}
          options={memberItems.map((m) => ({ value: m.employeeId, label: m.label }))}
          onChange={setTeamSelection}
        />
      </Space.Compact>
      <Space wrap>
        <Button
          size="small"
          disabled={disabled || memberItems.length === 0}
          onClick={() => setTeamSelection(memberItems.map((m) => m.employeeId))}
        >
          {text.addWholeTeam}
        </Button>
        <Button
          size="small"
          disabled={disabled || picked.length === 0}
          onClick={() => onChange?.([])}
        >
          {text.clearEmployees}
        </Button>
        <Typography.Text type="secondary">{fill(text.employeesPicked, picked.length)}</Typography.Text>
      </Space>
      {picked.length > 0 && (
        <div style={{ maxHeight: 120, overflowY: 'auto' }}>
          {picked.map((p) => (
            <Tag
              key={p.employeeId}
              closable={!disabled}
              onClose={(e) => {
                e.preventDefault();
                onChange?.(picked.filter((x) => x.employeeId !== p.employeeId));
              }}
              style={{ marginBottom: 4 }}
            >
              {p.label}
            </Tag>
          ))}
        </div>
      )}
    </Space>
  );
}
