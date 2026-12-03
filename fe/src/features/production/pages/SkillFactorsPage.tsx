import { Alert, Button, Flex, Form, InputNumber, Skeleton, Typography } from 'antd';
import { DeleteOutlined, PlusOutlined, UndoOutlined } from '@ant-design/icons';
import { PageCard } from '@/components/common/PageCard';
import { QueryError } from '@/components/common/QueryError';
import { fill } from '@/utils/format';
import { PRODUCTION_TEXT } from '../constants';
import { MAX_SKILL_FACTOR, SKILL_FACTOR_DECIMALS } from '../constants/operationText';
import { useSkillFactorDraft } from '../hooks/useSkillFactorDraft';
import { useSaveSkillFactors, useSkillFactors } from '../hooks/useSkillFactors';

const text = PRODUCTION_TEXT.operations.skillFactors;

/**
 * DEV-ALL-213, DEV-ALL-214: Admin cấu hình hệ số nhân TGQĐ của từng bậc thợ (menu Hệ thống). DEV-ALL-217: thêm / xóa bậc,
 * xóa thì các bậc phía sau đánh số lại.
 */
export function SkillFactorsPage() {
  const query = useSkillFactors();
  const save = useSaveSkillFactors();
  const draft = useSkillFactorDraft(query.data?.factors);

  return (
    <PageCard title={text.title} style={{ maxWidth: 560 }}>
      <Typography.Paragraph type="secondary">{text.hint}</Typography.Paragraph>
      <QueryError error={query.error} onRetry={() => void query.refetch()} />
      {query.isLoading && <Skeleton active />}
      {query.data && (
        <Form
          layout="horizontal"
          labelCol={{ flex: '70px' }}
          disabled={save.isPending}
          onFinish={() => save.mutate({ factors: draft.factors }, { onSuccess: draft.reset })}
        >
          {draft.rows.map((row, index) => (
            <Form.Item
              key={row.id}
              label={fill(text.level, index + 1)}
              htmlFor={`skill-factor-${row.id}`}
              style={{ marginBottom: 8 }}
            >
              <Flex gap={8}>
                <InputNumber<number>
                  id={`skill-factor-${row.id}`}
                  style={{ flex: 1 }}
                  min={0}
                  max={MAX_SKILL_FACTOR}
                  step={0.01}
                  decimalSeparator=","
                  placeholder={text.factorPlaceholder}
                  status={row.factor === 0 ? 'error' : undefined}
                  value={row.factor}
                  onChange={(v) =>
                    draft.change(
                      row.id,
                      v === null ? null : Number(v.toFixed(SKILL_FACTOR_DECIMALS)),
                    )
                  }
                />
                <Button
                  type="text"
                  danger
                  icon={<DeleteOutlined />}
                  aria-label={fill(text.remove, index + 1)}
                  disabled={!draft.canRemove || save.isPending}
                  onClick={() => draft.remove(row.id)}
                />
              </Flex>
            </Form.Item>
          ))}
          <Button
            block
            type="dashed"
            icon={<PlusOutlined />}
            disabled={!draft.canAdd || save.isPending}
            onClick={draft.add}
            style={{ marginBottom: 12 }}
          >
            {text.add}
          </Button>
          {draft.isRenumbered && (
            <Alert type="warning" showIcon message={text.renumbered} style={{ marginBottom: 12 }} />
          )}
          <Flex gap={8}>
            <Button
              type="primary"
              htmlType="submit"
              loading={save.isPending}
              disabled={!draft.canSave}
            >
              {text.save}
            </Button>
            {draft.isDirty && (
              <Button icon={<UndoOutlined />} onClick={draft.reset}>
                {text.reset}
              </Button>
            )}
          </Flex>
        </Form>
      )}
    </PageCard>
  );
}
