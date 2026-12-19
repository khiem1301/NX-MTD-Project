export type OrderOption = {
  orderId: number;
  orderCode: string;
  status: string;
  materialStatus: string;
  dueDate: string;
  /** Ngày nhận đơn = ngày bắt đầu của đơn. */
  receivedDate: string;
  /** Địa chỉ giao hàng khai khi tạo đơn (gợi ý cho phiếu xuất). */
  deliveryAddress: string;
};

export type OrderLineOption = {
  orderLineId: number;
  productId: number;
  productCode: string;
  color: string;
  sizeCode: string;
  orderedQty: number;
  /** Tổng kế hoạch cắt cả bộ của các lệnh cắt thường chưa hủy (không tính lệnh cắt bù). */
  plannedQty: number;
};

/** Chi tiết cắt (PANEL) của mã hàng, để chọn khi xin cắt bù. */
export type ComponentOption = {
  productComponentMaterialId: number;
  componentName: string;
  piecesPerGarment: number;
  /** Chi tiết thuộc công đoạn được hỏi (khi gọi kèm operationId), để tự điền khi cắt bù từ phiếu lỗi. */
  ofOperation?: boolean;
};

export type TeamOption = { teamId: number; teamCode: string; teamType: string };

export type MaterialOption = {
  materialId: number;
  materialCode: string;
  materialName: string;
  materialType: string;
  unit: string;
  /** Màu NVL (26/10); '' = không phân màu. */
  color: string;
};
