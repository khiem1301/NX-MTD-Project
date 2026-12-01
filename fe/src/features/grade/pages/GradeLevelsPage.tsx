import { Card } from 'antd';
import { GR_LABELS } from '../constants';
import { GradeLevelTable } from '../components/GradeLevelTable';

/** UC16, DEV-ALL-214: Admin cấu hình bậc thợ và mức tiền bậc (menu Hệ thống). */
export function GradeLevelsPage() {
  return (
    <Card title={GR_LABELS.levelsTitle}>
      <GradeLevelTable />
    </Card>
  );
}
