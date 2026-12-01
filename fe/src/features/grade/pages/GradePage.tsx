import { Card } from 'antd';
import { GR_LABELS } from '../constants';
import { EvaluationsTab } from '../components/EvaluationsTab';

/** UC15 / UC50: tổ trưởng đề xuất bậc; Admin / Quản đốc quyết định. Mức tiền bậc cấu hình ở menu Hệ thống. */
export function GradePage() {
  return (
    <Card title={GR_LABELS.title}>
      <EvaluationsTab />
    </Card>
  );
}
