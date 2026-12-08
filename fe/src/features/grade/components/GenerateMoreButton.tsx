import { UserAddOutlined } from '@ant-design/icons';
import { Button, Tooltip } from 'antd';
import { fill } from '@/utils/format';
import { AI_LABELS } from '../constants';

type GenerateMoreButtonProps = {
  missing: number;
  loading: boolean;
  disabled: boolean;
  onClick: () => void;
};

/** Gợi ý thêm cho công nhân chưa có trong bảng; không còn ai thiếu thì mờ đi. */
export function GenerateMoreButton({
  missing,
  loading,
  disabled,
  onClick,
}: GenerateMoreButtonProps) {
  return (
    <Tooltip title={missing > 0 ? AI_LABELS.generateMoreHint : AI_LABELS.noMissing}>
      <Button
        icon={<UserAddOutlined />}
        loading={loading}
        disabled={disabled || missing === 0}
        onClick={onClick}
      >
        {fill(AI_LABELS.generateMore, missing)}
      </Button>
    </Tooltip>
  );
}
