import type { CSSProperties } from 'react';

/** Cột của bảng NVL trong form đơn mua: mua theo đơn hàng có thêm đơn vị, số đơn cần và số còn cần mua. */
const LINKED_COLUMNS = 'minmax(240px, 1fr) 64px 84px 100px 130px 150px 130px 32px';
const STOCK_COLUMNS = 'minmax(240px, 1fr) 130px 150px 130px 32px';

/** Lưới dùng chung cho hàng tiêu đề và từng dòng NVL, để các cột thẳng hàng. */
export const purchaseLineGridStyle = (linked: boolean): CSSProperties => ({
  display: 'grid',
  gridTemplateColumns: linked ? LINKED_COLUMNS : STOCK_COLUMNS,
  columnGap: 8,
  alignItems: 'start',
});

/** Cột số căn phải cho khớp ô nhập số bên dưới. */
export const RIGHT: CSSProperties = { textAlign: 'right' };
