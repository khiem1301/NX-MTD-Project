import { API, type RolePath } from '@/constants/apiEndpoints';
import { MAX_PAGE_SIZE } from '@/constants/pagination';
import { apiClient } from '@/services/apiClient';
import type { ApiResponse, Paginated } from '@/types/api';
import { downloadBlob } from '@/utils/downloadFile';
import type { FabricRequirement, WorkOrderListItem } from '@/types/workOrder';
import type {
  FabricNeed,
  WorkOrderLineInfo,
  ConfirmIssuePayload,
  CreateIssuePayload,
  Material,
  MaterialIssue,
  MaterialIssueListItem,
  MaterialIssueQuery,
  MaterialQuery,
  MaterialReceipt,
  MaterialReceiptListItem,
  MaterialReceiptQuery,
  CreatePurchaseOrderPayload,
  IncomingMaterials,
  CreateOrderMaterialsPayload,
  OrderCustomerDelivery,
  OrderMaterial,
  OrderMaterialImportPreview,
  OrderMaterialPageQuery,
  OrderProductMaterials,
  PurchaseOrder,
  PurchaseOrderListItem,
  PurchaseOrderQuery,
  ResolveShortDeliveryPayload,
  SaveMaterialPayload,
  SaveOrderCustomerDeliveryPayload,
  SaveOrderMaterialPayload,
  SaveReceiptPayload,
  SaveSupplementaryPayload,
  ShortDelivery,
  ShortDeliveryListItem,
  ShortDeliveryQuery,
  StockCardEntry,
  StockCardQuery,
  NxtReportQuery,
  NxtSummary,
  TeamPieceHolding,
} from '../types';

const fileForm = (file: File) => {
  const form = new FormData();
  form.append('file', file);
  return form;
};

const get = async <T>(url: string, params?: object): Promise<T> =>
  (await apiClient.get<ApiResponse<T>>(url, { params })).data.data;
const post = async <T>(url: string, body?: unknown): Promise<T> =>
  (await apiClient.post<ApiResponse<T>>(url, body)).data.data;
const put = async <T>(url: string, body: unknown): Promise<T> =>
  (await apiClient.put<ApiResponse<T>>(url, body)).data.data;

export const warehouseApi = {
  getMaterials: (role: RolePath, q: MaterialQuery) =>
    get<Paginated<Material>>(API.warehouse.materials(role), q),
  createMaterial: (role: RolePath, body: SaveMaterialPayload) =>
    post<Material>(API.warehouse.materials(role), body),
  updateMaterial: (role: RolePath, id: number, body: SaveMaterialPayload) =>
    put<Material>(`${API.warehouse.materials(role)}/${id}`, body),
  changeMaterialStatus: async (role: RolePath, id: number, status: string): Promise<void> => {
    await apiClient.patch(`${API.warehouse.materials(role)}/${id}/status`, { status });
  },

  getOrderMaterials: (role: RolePath, orderId: number) =>
    get<OrderMaterial[]>(API.warehouse.orderMaterials(role), { orderId }),
  /** Admin / Quản đốc: bảng NVL của đơn có tìm kiếm, lọc, phân trang. */
  getOrderMaterialPage: (role: RolePath, params: OrderMaterialPageQuery) =>
    get<Paginated<OrderMaterial>>(`${API.warehouse.orderMaterials(role)}/paged`, params),
  /** Thủ kho: NVL khách sẽ cấp và đơn mua đã đặt mà kho chưa nhận đủ. */
  getIncomingMaterials: () => get<IncomingMaterials>(API.warehouse.incomingMaterials),
  getOrderProductMaterials: (role: RolePath, orderId: number) =>
    get<OrderProductMaterials[]>(`${API.warehouse.orderMaterials(role)}/product-materials`, {
      orderId,
    }),
  createOrderMaterial: (role: RolePath, body: SaveOrderMaterialPayload) =>
    post<OrderMaterial>(API.warehouse.orderMaterials(role), body),
  /** DEV-ALL-119: xem trước file Excel NVL của đơn (không ghi gì). */
  previewOrderMaterialImport: (role: RolePath, orderId: number, file: File, replace = false) =>
    apiClient
      .post<ApiResponse<OrderMaterialImportPreview>>(
        `${API.warehouse.orderMaterials(role)}/import/preview`,
        fileForm(file),
        { params: { orderId, replace: replace || undefined } },
      )
      .then((r) => r.data.data),
  /** Trả cả message (số dòng đã nhập). */
  importOrderMaterials: async (role: RolePath, orderId: number, file: File, replace = false) =>
    (
      await apiClient.post<ApiResponse<unknown>>(
        `${API.warehouse.orderMaterials(role)}/import`,
        fileForm(file),
        { params: { orderId, replace: replace || undefined } },
      )
    ).data,
  createOrderMaterials: (role: RolePath, body: CreateOrderMaterialsPayload) =>
    post<OrderMaterial[]>(`${API.warehouse.orderMaterials(role)}/batch`, body),
  updateOrderMaterial: (role: RolePath, id: number, body: SaveOrderMaterialPayload) =>
    put<OrderMaterial>(`${API.warehouse.orderMaterials(role)}/${id}`, body),
  /** Lịch khách giao NVL của cả đơn (DEV-ALL-95). */
  getCustomerDelivery: (role: RolePath, orderId: number) =>
    get<OrderCustomerDelivery>(
      `${API.warehouse.orderMaterials(role)}/customer-delivery/${orderId}`,
    ),
  saveCustomerDelivery: (role: RolePath, orderId: number, body: SaveOrderCustomerDeliveryPayload) =>
    put<OrderCustomerDelivery>(
      `${API.warehouse.orderMaterials(role)}/customer-delivery/${orderId}`,
      body,
    ),
  deleteOrderMaterial: async (role: RolePath, id: number): Promise<void> => {
    await apiClient.delete(`${API.warehouse.orderMaterials(role)}/${id}`);
  },

  getPurchaseOrders: (role: RolePath, q: PurchaseOrderQuery) =>
    get<Paginated<PurchaseOrderListItem>>(API.warehouse.purchaseOrders(role), q),
  getPurchaseOrder: (role: RolePath, id: number) =>
    get<PurchaseOrder>(`${API.warehouse.purchaseOrders(role)}/${id}`),
  /** Nhà cung cấp đang hợp tác cho ô chọn khi Quản đốc tạo đơn mua. */
  getSupplierOptions: () =>
    get<{ supplierId: number; supplierName: string }[]>(API.purchase.supplierOptions),
  /** DEV-ALL-224: mua thêm số tiền này có vượt ngưỡng NVL của đơn hàng không. */
  checkPurchaseBudget: (role: RolePath, orderId: number, amount: number) =>
    get<{ isOverBudget: boolean }>(`${API.warehouse.purchaseOrders(role)}/budget-check`, {
      orderId,
      amount,
    }),
  createPurchaseOrder: (role: RolePath, body: CreatePurchaseOrderPayload) =>
    post<PurchaseOrder>(API.warehouse.purchaseOrders(role), body),

  getReceipts: (role: RolePath, q: MaterialReceiptQuery) =>
    get<Paginated<MaterialReceiptListItem>>(API.warehouse.materialReceipts(role), q),
  /** TH-16: tải Excel phiếu nhập để in. */
  downloadReceipt: (role: RolePath, id: number, code: string) =>
    downloadBlob(`${API.warehouse.materialReceipts(role)}/${id}/excel`, `PhieuNhap_${code}.xlsx`),
  getReceipt: (role: RolePath, id: number) =>
    get<MaterialReceipt>(`${API.warehouse.materialReceipts(role)}/${id}`),
  createReceipt: (role: RolePath, body: SaveReceiptPayload) =>
    post<MaterialReceipt>(API.warehouse.materialReceipts(role), body),
  updateReceipt: (role: RolePath, id: number, body: SaveReceiptPayload) =>
    put<MaterialReceipt>(`${API.warehouse.materialReceipts(role)}/${id}`, body),
  confirmReceipt: (role: RolePath, id: number) =>
    post<null>(`${API.warehouse.materialReceipts(role)}/${id}/confirm`),
  returnReceipt: (role: RolePath, id: number, reason: string) =>
    post<null>(`${API.warehouse.materialReceipts(role)}/${id}/return`, { reason }),
  createSupplementary: (role: RolePath, body: SaveSupplementaryPayload) =>
    post<MaterialReceipt>(`${API.warehouse.materialReceipts(role)}/supplementary`, body),

  getShortDeliveries: (role: RolePath, q: ShortDeliveryQuery) =>
    get<Paginated<ShortDeliveryListItem>>(API.warehouse.shortDeliveries(role), q),
  getShortDelivery: (role: RolePath, id: number) =>
    get<ShortDelivery>(`${API.warehouse.shortDeliveries(role)}/${id}`),
  resolveShortDelivery: (role: RolePath, id: number, body: ResolveShortDeliveryPayload) =>
    post<null>(`${API.warehouse.shortDeliveries(role)}/${id}/resolve`, body),

  getIssues: (role: RolePath, q: MaterialIssueQuery) =>
    get<Paginated<MaterialIssueListItem>>(API.warehouse.materialIssues(role), q),
  /** TH-16: tải Excel phiếu cấp để in. */
  downloadIssue: (role: RolePath, id: number, code: string) =>
    downloadBlob(`${API.warehouse.materialIssues(role)}/${id}/excel`, `PhieuCap_${code}.xlsx`),
  getIssue: (role: RolePath, id: number) =>
    get<MaterialIssue>(`${API.warehouse.materialIssues(role)}/${id}`),
  createIssue: (role: RolePath, body: CreateIssuePayload) =>
    post<MaterialIssue>(API.warehouse.materialIssues(role), body),
  confirmIssue: (role: RolePath, id: number, body: ConfirmIssuePayload) =>
    post<null>(`${API.warehouse.materialIssues(role)}/${id}/confirm`, body),
  rejectIssue: (role: RolePath, id: number, reason: string) =>
    post<null>(`${API.warehouse.materialIssues(role)}/${id}/reject`, { reason }),

  /** Lệnh cắt gần nhất để Thủ kho chọn khi cấp vải (UC40); lọc trạng thái ở hook. */
  getRecentWorkOrders: (role: RolePath) =>
    get<Paginated<WorkOrderListItem>>(API.cutting.workOrders(role), { pageSize: MAX_PAGE_SIZE }),
  getWorkOrderLines: (role: RolePath, workOrderId: number) =>
    get<WorkOrderLineInfo>(`${API.cutting.workOrders(role)}/${workOrderId}`),
  getFabricNeeds: (role: RolePath, workOrderId: number, q: { color?: string; sizeCode?: string }) =>
    get<FabricNeed[]>(`${API.cutting.workOrders(role)}/${workOrderId}/fabric-needs`, q),
  getWorkOrderFabrics: (role: RolePath, workOrderId: number) =>
    get<FabricRequirement[]>(`${API.cutting.workOrders(role)}/${workOrderId}/fabrics`),

  getStockCard: (role: RolePath, q: StockCardQuery) =>
    get<StockCardEntry[]>(`${API.warehouse.inventories(role)}/stock-card`, q),
  getNxtReport: (role: RolePath, q: NxtReportQuery) =>
    get<Paginated<NxtSummary>>(`${API.warehouse.inventories(role)}/nxt-report`, q),
  getTeamHoldings: (role: RolePath, orderId?: number) =>
    role === 'team-leader'
      ? get<TeamPieceHolding[]>(API.warehouse.pieceHoldings(role), { orderId })
      : get<TeamPieceHolding[]>(`${API.warehouse.inventories(role)}/team-holdings`, { orderId }),
};
