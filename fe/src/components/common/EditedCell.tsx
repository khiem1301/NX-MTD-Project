import type { ReactNode } from 'react';
import { EditOutlined } from '@ant-design/icons';
import { Tooltip } from 'antd';
import { MESSAGES } from '@/constants/messages';
import { fill } from '@/utils/format';

/** Tím: màu chưa dùng trong các bảng nhập Excel (đỏ = lỗi, vàng / cam = cảnh báo, xanh lá = hợp lệ, xanh dương = đang chọn). */
const EDITED_COLOR = '#9254de';
/** Cách mép phải ô nhập: chừa chỗ cho mũi tên ô chọn, nút tăng giảm ô số và biểu tượng cảnh báo lỗi. */
const BADGE_RIGHT = 30;
const BADGE_FONT_SIZE = 12;
/** Cao hơn ô nhập: antd nâng ô nhập lên z-index 1 khi rê chuột / focus, che mất biểu tượng nếu thấp hơn. */
const BADGE_Z_INDEX = 2;
/** Chờ một chút trước khi ẩn để rê chuột từ biểu tượng sang tooltip không làm tooltip biến mất. */
const TOOLTIP_LEAVE_DELAY_S = 0.3;

type EditedCellProps = { edited: boolean; original: string; children: ReactNode };

/**
 * Ô nhập của bảng nhập Excel: đã sửa so với file thì nền trong ô nhập màu tím nhạt (styles/global.css, theo `data-edited`) và có
 * biểu tượng bút trong ô nhập; rê chuột vào biểu tượng mới hiện tooltip giá trị gốc, rê vào chính tooltip thì không ẩn (như
 * cảnh báo lỗi). Tooltip hiện phía dưới để không chồng lên tooltip lỗi (phía trên).
 * Ô nhập luôn là phần tử con đầu tiên, biểu tượng thêm sau: đổi cấu trúc quanh ô nhập làm React dựng lại ô, mất con trỏ khi gõ.
 */
export function EditedCell({ edited, original, children }: EditedCellProps) {
  return (
    <span
      data-edited={edited ? 'true' : undefined}
      style={{ display: 'block', position: 'relative' }}
    >
      {children}
      {edited && (
        <Tooltip
          title={fill(MESSAGES.common.editedCell.hint, original)}
          color={EDITED_COLOR}
          placement="bottom"
          mouseLeaveDelay={TOOLTIP_LEAVE_DELAY_S}
        >
          <EditOutlined
            style={{
              position: 'absolute',
              top: '50%',
              right: BADGE_RIGHT,
              transform: 'translateY(-50%)',
              fontSize: BADGE_FONT_SIZE,
              color: EDITED_COLOR,
              cursor: 'help',
              zIndex: BADGE_Z_INDEX,
            }}
          />
        </Tooltip>
      )}
    </span>
  );
}
