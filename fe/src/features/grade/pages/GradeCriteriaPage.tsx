import { Skeleton, Typography } from 'antd';
import { PageCard } from '@/components/common/PageCard';
import { QueryError } from '@/components/common/QueryError';
import { MESSAGES } from '@/constants/messages';
import { GradeCriteriaForm } from '../components/GradeCriteriaForm';
import { useGradeCriteria, useSaveGradeCriteria } from '../hooks/useGradeCriteria';

const text = MESSAGES.gradeCriteria;

/** DEV-ALL-229: Admin đặt mốc % của từng bậc để AI xét bậc theo % của từng người. */
export function GradeCriteriaPage() {
  const criteria = useGradeCriteria();
  const save = useSaveGradeCriteria();

  return (
    <PageCard title={text.title} style={{ maxWidth: 720 }}>
      <Typography.Paragraph type="secondary">{text.hint}</Typography.Paragraph>
      <QueryError error={criteria.error} onRetry={() => void criteria.refetch()} />
      {criteria.isLoading && <Skeleton active />}
      {criteria.data && (
        <GradeCriteriaForm
          // Danh sách bậc đổi thì dựng lại bảng, không giữ dòng của bậc đã ngừng.
          key={criteria.data.map((c) => c.gradeCode).join()}
          initial={criteria.data}
          isSaving={save.isPending}
          onSave={(items) => save.mutate(items)}
        />
      )}
    </PageCard>
  );
}
