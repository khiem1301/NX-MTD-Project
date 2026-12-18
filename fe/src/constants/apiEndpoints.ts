/** Tiền tố role trong URL BE: /api/v1/<role>/<resource>. */
export type ProductScope = 'admin' | 'accountant';
export type RolePath = 'admin' | 'manager' | 'warehouse-keeper' | 'team-leader' | 'accountant';

const v1 = (path: string): string => `/api/v1/${path}`;

export const API = {
  auth: {
    login: '/api/v1/common/auth/login',
    refresh: '/api/v1/common/auth/refresh',
    logout: '/api/v1/common/auth/logout',
    me: '/api/v1/common/auth/me',
  },
  attendance: {
    syncHealth: '/api/v1/accountant/attendance/sync-health',
    syncSessions: '/api/v1/accountant/attendance/sync-sessions',
    unmappedCodes: '/api/v1/accountant/attendance/unmapped-codes',
    mapCode: '/api/v1/accountant/attendance/map-code',
    rjEmployees: '/api/v1/accountant/attendance/rj-employees',
    syncRjEmployees: '/api/v1/accountant/attendance/rj-employees/sync',
    timesheets: '/api/v1/accountant/attendance/timesheets',
    timesheetSummary: '/api/v1/accountant/attendance/timesheets/summary',
    adjustments: '/api/v1/accountant/attendance/adjustments',
    adjustmentsBatch: '/api/v1/accountant/attendance/adjustments/batch',
    correctionRequest: (requestId: number) =>
      `/api/v1/accountant/attendance/correction-requests/${requestId}`,
    importPreview: '/api/v1/accountant/attendance/import/preview',
    import: '/api/v1/accountant/attendance/import',
  },
  rjEmployees: '/api/v1/common/rj-employees',
  /** Kênh thời gian thực (Server-Sent Events), DEV-ALL-202. */
  realtime: '/api/v1/common/realtime/stream',
  teamAttendance: {
    timesheets: '/api/v1/team-leader/attendance/timesheets',
    timesheetSummary: '/api/v1/team-leader/attendance/timesheets/summary',
  },
  myAttendance: {
    timesheets: '/api/v1/common/my-attendance/timesheets',
    timesheetSummary: '/api/v1/common/my-attendance/timesheets/summary',
  },
  profile: { base: v1('common/profile'), changePassword: v1('common/profile/change-password') },
  employees: {
    base: (role: RolePath) => v1(`${role}/employees`),
    byId: (role: RolePath, id: number) => v1(`${role}/employees/${id}`),
    fromRj: (role: RolePath) => v1(`${role}/employees/from-rj`),
    /** Admin / Quản đốc đặt bậc trực tiếp cho công nhân (DEV-ALL-222). */
    setGrade: (role: RolePath) => v1(`${role}/grade-evaluations/set`),
    resign: (role: RolePath, id: number) => v1(`${role}/employees/${id}/resign`),
    lock: (role: RolePath, id: number) => v1(`${role}/employees/${id}/account/lock`),
    unlock: (role: RolePath, id: number) => v1(`${role}/employees/${id}/account/unlock`),
    resetPassword: (role: RolePath, id: number) =>
      v1(`${role}/employees/${id}/account/reset-password`),
    import: (role: RolePath) => v1(`${role}/employee-import`),
  },
  teams: {
    base: (role: RolePath) => v1(`${role}/teams`),
    byId: (role: RolePath, id: number) => v1(`${role}/teams/${id}`),
    candidates: (role: RolePath) => v1(`${role}/teams/candidates`),
    action: (
      role: RolePath,
      id: number,
      action:
        | 'discontinue'
        | 'reactivate'
        | 'transfer-in'
        | 'appoint'
        | 'dismiss'
        | 'add-members'
        | 'remove-members',
    ) => v1(`${role}/teams/${id}/${action}`),
  },
  hrLookups: {
    teams: v1('common/hr-lookups/teams'),
    teamMembers: v1('common/hr-lookups/team-members'),
    /** Bậc thợ đang dùng (DEV-ALL-222: chọn bậc khi tạo / sửa công nhân). */
    gradeCodes: v1('common/grade-code-options'),
  },
  orderLimits: v1('admin/order-limits'),
  gradeCriteria: v1('admin/grade-criteria'),
  customers: {
    base: v1('admin/customers'),
    options: v1('admin/customers/options'),
    byId: (id: number) => v1(`admin/customers/${id}`),
    discontinue: (id: number) => v1(`admin/customers/${id}/discontinue`),
    reactivate: (id: number) => v1(`admin/customers/${id}/reactivate`),
  },
  /** File mẫu nhập Excel theo từng chức năng (dữ liệu thật nếu có, ví dụ nếu chưa có). */
  importTemplate: (kind: string) => v1(`common/import-templates/${kind}`),
  /** Mã hàng: Admin đầy đủ; Kế toán chỉ xem danh sách và sửa định mức (scope = 'accountant'). */
  products: {
    base: (scope: ProductScope = 'admin') => v1(`${scope}/products`),
    sampleImage: (scope: ProductScope = 'admin') => v1(`${scope}/products/sample-image`),
    byId: (id: number) => v1(`admin/products/${id}`),
    discontinue: (id: number) => v1(`admin/products/${id}/discontinue`),
    reactivate: (id: number) => v1(`admin/products/${id}/reactivate`),
    spec: (id: number, scope: ProductScope = 'admin') => v1(`${scope}/products/${id}/spec`),
    /** DEV-ALL-115: nhập Excel định mức (Admin), ?orderId= để nhập kèm bìa của đơn. */
    importPreview: (id: number) => v1(`admin/products/${id}/import/preview`),
    /** DEV-ALL-120: tạo mã hàng hàng loạt từ Excel. */
    import: (id: number) => v1(`admin/products/${id}/import`),
    /** DEV-ALL-122: popup kiểm tra Excel nhiều sheet — đọc file, kiểm bản đã sửa, xem trước / nhập từ JSON. */
    excelParse: v1('admin/products/excel/parse'),
    excelCheck: v1('admin/products/excel/check'),
    importPreviewData: (id: number) => v1(`admin/products/${id}/import/preview-data`),
    importData: (id: number) => v1(`admin/products/${id}/import-data`),
  },
  customerOrders: {
    base: v1('admin/customer-orders'),
    nextCode: v1('admin/customer-orders/next-code'),
    /** DEV-ALL-118: xem trước dòng hàng của đơn từ Excel (không ghi gì). */
    importPreview: v1('admin/customer-orders/import/preview'),
    /** Kiểm lại dòng hàng đã sửa trên popup nhập Excel (body JSON, không ghi gì). */
    importPreviewData: v1('admin/customer-orders/import/preview-data'),
    byId: (id: number) => v1(`admin/customer-orders/${id}`),
    cancel: (id: number) => v1(`admin/customer-orders/${id}/cancel`),
    stop: (id: number) => v1(`admin/customer-orders/${id}/stop`),
    startProduction: (id: number) => v1(`admin/customer-orders/${id}/start-production`),
    /** Quản đốc chỉ xem, không có đơn giá (GBR-02). */
    overviews: v1('manager/customer-orders'),
    overviewById: (id: number) => v1(`manager/customer-orders/${id}`),
    /** DEV-ALL-220: tiến độ cắt – may – QC – giao của một đơn (Admin dùng chung API Quản đốc). */
    progressById: (id: number) => v1(`manager/order-progress/${id}`),
  },
  /** Bìa cắt của đơn (DEV-ALL-85): Admin và Quản đốc dùng chung API manager. */
  orderMarkers: {
    byOrder: (orderId: number) => v1(`manager/order-markers/${orderId}`),
    byProduct: (orderId: number, productId: number) =>
      v1(`manager/order-markers/${orderId}/products/${productId}`),
    /** DEV-ALL-115: nhập Excel định mức + bìa của đơn cho một mã hàng của đơn (Admin, Quản đốc). */
    importPreview: (orderId: number, productId: number) =>
      v1(`manager/order-markers/${orderId}/products/${productId}/import/preview`),
    import: (orderId: number, productId: number) =>
      v1(`manager/order-markers/${orderId}/products/${productId}/import`),
    /** Popup kiểm tra Excel (sửa ô trước khi nhập) cho Quản đốc: đọc file, kiểm lại, nhập từ bảng đã sửa. */
    productSpec: (productId: number) => v1(`manager/order-markers/product-spec/${productId}`),
    excelParse: v1('manager/order-markers/excel/parse'),
    excelCheck: v1('manager/order-markers/excel/check'),
    importData: (orderId: number, productId: number) =>
      v1(`manager/order-markers/${orderId}/products/${productId}/import-data`),
  },
  /** Tra cứu cho luồng khác: không có đơn giá (D26). */
  orderLookups: {
    orders: v1('common/order-lookups/orders'),
    orderLines: (orderId: number) => v1(`common/order-lookups/orders/${orderId}/lines`),
    products: v1('common/order-lookups/products'),
    productColors: v1('common/order-lookups/product-colors'),
  },
  requests: {
    base: v1('common/requests'),
    types: v1('common/requests/types'),
    byId: (id: number) => v1(`common/requests/${id}`),
    cancel: (id: number) => v1(`common/requests/${id}/cancel`),
    inbox: v1('common/request-inbox'),
    approve: (id: number) => v1(`common/request-inbox/${id}/approve`),
    reject: (id: number) => v1(`common/request-inbox/${id}/reject`),
    complete: (id: number) => v1(`common/request-inbox/${id}/complete`),
    notComplete: (id: number) => v1(`common/request-inbox/${id}/not-complete`),
  },
  orderPayment: {
    list: v1('accountant/order-payments'),
    detail: (id: number) => v1(`accountant/order-payments/${id}`),
    finalAmount: (id: number) => v1(`accountant/order-payments/${id}/final-amount`),
    payments: (id: number) => v1(`accountant/order-payments/${id}/payments`),
    payment: (id: number, paymentId: number) =>
      v1(`accountant/order-payments/${id}/payments/${paymentId}`),
  },
  purchase: {
    suppliers: v1('admin/suppliers'),
    supplier: (id: number) => v1(`admin/suppliers/${id}`),
    supplierPurchaseOrders: (id: number) => v1(`admin/suppliers/${id}/purchase-orders`),
    supplierDiscontinue: (id: number) => v1(`admin/suppliers/${id}/discontinue`),
    supplierReactivate: (id: number) => v1(`admin/suppliers/${id}/reactivate`),
    supplierOptions: v1('manager/suppliers'),
    orders: v1('manager/purchase-order-tracking'),
    order: (id: number) => v1(`manager/purchase-order-tracking/${id}`),
    place: (id: number) => v1(`manager/purchase-order-tracking/${id}/place`),
    cancel: (id: number) => v1(`manager/purchase-order-tracking/${id}/cancel`),
    reprice: (id: number) => v1(`manager/purchase-order-tracking/${id}/reprice`),
    payments: v1('accountant/purchase-payments'),
    payment: (id: number) => v1(`accountant/purchase-payments/${id}`),
    confirmPayment: (id: number) => v1(`accountant/purchase-payments/${id}/confirm`),
    setActualAmount: (id: number) => v1(`accountant/purchase-payments/${id}/actual-amount`),
    updatePayment: (id: number, paymentId: number) =>
      v1(`accountant/purchase-payments/${id}/payments/${paymentId}`),
    returnPayment: (id: number) => v1(`accountant/purchase-payments/${id}/return`),
  },
  attachments: {
    base: v1('common/attachments'),
    content: (id: number) => v1(`common/attachments/${id}/content`),
    byId: (id: number) => v1(`common/attachments/${id}`),
  },
  meal: {
    teamSuggestion: '/api/v1/team-leader/meals/suggestion',
    teamMembers: '/api/v1/team-leader/meals/members',
    teamConfirmation: '/api/v1/team-leader/meals/confirmation',
    teamMemberMeal: '/api/v1/team-leader/meals/members',
    myToday: '/api/v1/common/my-meals/today',
    summary: '/api/v1/accountant/meals/summary',
    guestCount: '/api/v1/accountant/meals/guest-count',
    price: '/api/v1/accountant/meals/price',
    settings: '/api/v1/admin/meal-settings',
  },
  payroll: {
    accountant: '/api/v1/accountant/payrolls',
    export: '/api/v1/accountant/payrolls/export',
    importPreview: '/api/v1/accountant/payrolls/import/preview',
    import: '/api/v1/accountant/payrolls/import',
    submit: (id: number) => `/api/v1/accountant/payrolls/${id}/submit`,
    withdraw: (id: number) => `/api/v1/accountant/payrolls/${id}/withdraw`,
    accountantFile: (id: number) => `/api/v1/accountant/payrolls/${id}/file`,
    admin: '/api/v1/admin/payrolls',
    adminDetail: (id: number) => `/api/v1/admin/payrolls/${id}`,
    adminFile: (id: number) => `/api/v1/admin/payrolls/${id}/file`,
    approve: (id: number) => `/api/v1/admin/payrolls/${id}/approve`,
    reject: (id: number) => `/api/v1/admin/payrolls/${id}/reject`,
    reopen: (id: number) => `/api/v1/admin/payrolls/${id}/reopen`,
    myPayslips: '/api/v1/common/my-payslips',
    myPayslip: (periodMonth: string) => `/api/v1/common/my-payslips/${periodMonth}`,
    myEstimatedPay: '/api/v1/common/my-estimated-pay',
    myEstimatedPayDay: (date: string) => `/api/v1/common/my-estimated-pay/days/${date}`,
  },
  monthlyCost: {
    base: '/api/v1/accountant/monthly-costs',
    template: '/api/v1/accountant/monthly-costs/template',
    importPreview: '/api/v1/accountant/monthly-costs/import/preview',
    import: '/api/v1/accountant/monthly-costs/import',
    importRowsPreview: '/api/v1/accountant/monthly-costs/import/rows/preview',
    importRows: '/api/v1/accountant/monthly-costs/import/rows',
  },
  lookups: {
    orders: v1('common/lookups/orders'),
    orderLines: (orderId: number) => v1(`common/lookups/orders/${orderId}/lines`),
    orderLineComponents: (orderLineId: number) =>
      v1(`common/lookups/order-lines/${orderLineId}/components`),
    teams: v1('common/lookups/teams'),
    materials: v1('common/lookups/materials'),
    scrapMaterials: v1('common/lookups/scrap-materials'),
    requisitionMaterials: v1('common/lookups/requisition-materials'),
    requisitionPieces: (orderId: number) =>
      v1(`common/lookups/orders/${orderId}/requisition-pieces`),
  },
  warehouse: {
    materials: (role: RolePath) => v1(`${role}/materials`),
    orderMaterials: (role: RolePath) => v1(`${role}/order-materials`),
    incomingMaterials: v1('warehouse-keeper/incoming-materials'),
    materialReceipts: (role: RolePath) => v1(`${role}/material-receipts`),
    purchaseOrders: (role: RolePath) => v1(`${role}/purchase-orders`),
    shortDeliveries: (role: RolePath) => v1(`${role}/short-deliveries`),
    stocktakes: (role: RolePath) => v1(`${role}/stocktakes`),
    materialIssues: (role: RolePath) => v1(`${role}/material-issues`),
    inventories: (role: RolePath) => v1(`${role}/inventories`),
    pieceHoldings: (role: RolePath) => v1(`${role}/piece-holdings`),
  },
  cutting: {
    workOrders: (role: RolePath) => v1(`${role}/work-orders`),
    cuttingLays: (role: RolePath) => v1(`${role}/cutting-lays`),
    cutHandovers: (role: RolePath) => v1(`${role}/cut-handovers`),
  },
  kpi: {
    targets: '/api/v1/manager/kpi-targets',
    teamTargets: '/api/v1/team-leader/kpi-targets',
    orderCapacity: '/api/v1/manager/kpi-targets/order-capacity',
    lineCapacity: '/api/v1/manager/kpi-targets/line-capacity',
    allottedTeams: '/api/v1/manager/order-line-teams/teams',
    calendar: (kpiTargetId: number) => `/api/v1/manager/kpi-targets/${kpiTargetId}/calendar`,
    teamCalendar: (kpiTargetId: number) =>
      `/api/v1/team-leader/kpi-targets/${kpiTargetId}/calendar`,
    dailyPlan: (kpiTargetId: number) => `/api/v1/manager/kpi-targets/${kpiTargetId}/daily-plan`,
    finishResult: (kpiTargetId: number) =>
      `/api/v1/team-leader/kpi-targets/${kpiTargetId}/finish-result`,
    finishPreview: (kpiTargetId: number) =>
      `/api/v1/manager/kpi-targets/${kpiTargetId}/finish-preview`,
    finish: (kpiTargetId: number) => `/api/v1/manager/kpi-targets/${kpiTargetId}/finish`,
    dailyResults: (kpiTargetId: number) =>
      `/api/v1/manager/kpi-targets/${kpiTargetId}/daily-results`,
    cancel: (kpiTargetId: number) => `/api/v1/manager/kpi-targets/${kpiTargetId}/cancel`,
  },
  revenue: {
    accountant: '/api/v1/accountant/revenue',
    accountantExport: '/api/v1/accountant/revenue/export',
    accountantFilterOptions: '/api/v1/accountant/revenue/filter-options',
    admin: '/api/v1/admin/revenue',
    adminExport: '/api/v1/admin/revenue/export',
    adminFilterOptions: '/api/v1/admin/revenue/filter-options',
  },
  breakEven: {
    base: '/api/v1/admin/break-even',
    calculate: '/api/v1/admin/break-even/calculate',
    inputs: '/api/v1/admin/break-even/inputs',
    export: '/api/v1/admin/break-even/export',
  },
  costSummary: {
    base: '/api/v1/admin/cost-summary',
    export: '/api/v1/admin/cost-summary/export',
  },
  accountingReports: {
    workdays: '/api/v1/accountant/accounting-reports/workdays',
    meals: '/api/v1/accountant/accounting-reports/meals',
    vehicles: '/api/v1/accountant/accounting-reports/vehicles',
    export: '/api/v1/accountant/accounting-reports/export',
  },
  production: {
    operations: (role: 'accountant' | 'admin') => v1(`${role}/operations`),
    operationImportPreview: (role: 'accountant' | 'admin') =>
      v1(`${role}/operations/import/preview`),
    operationImport: (role: 'accountant' | 'admin') => v1(`${role}/operations/import`),
    /** DEV-ALL-213: hệ số quy đổi TGQĐ theo bậc, chỉ Admin. */
    skillFactors: v1('admin/skill-factors'),
    /** Xem trước / nhập từ bảng công đoạn đã sửa trên popup (body JSON). */
    operationImportPreviewData: (role: 'accountant' | 'admin') =>
      v1(`${role}/operations/import/preview-data`),
    operationImportData: (role: 'accountant' | 'admin') => v1(`${role}/operations/import-data`),
    operation: (role: 'accountant' | 'admin', id: number) => v1(`${role}/operations/${id}`),
    operationDiscontinue: (role: 'accountant' | 'admin', id: number) =>
      v1(`${role}/operations/${id}/discontinue`),
    operationReactivate: (role: 'accountant' | 'admin', id: number) =>
      v1(`${role}/operations/${id}/reactivate`),
    operationGroups: (role: 'accountant' | 'admin') => v1(`${role}/operation-groups`),
    operationGroup: (role: 'accountant' | 'admin', id: number) =>
      v1(`${role}/operation-groups/${id}`),
    operationGroupMembers: (role: 'accountant' | 'admin') =>
      v1(`${role}/operation-groups/operations`),
    pieceRates: (role: 'accountant' | 'admin') => v1(`${role}/piece-rates`),
    /** DEV-ALL-215: bảng giá theo mã hàng. */
    productRates: (role: 'accountant' | 'admin') => v1(`${role}/product-rates`),
    productRateItems: (role: 'accountant' | 'admin') => v1(`${role}/product-rates/items`),
    productRateSubmit: v1('accountant/product-rates/submit'),
    productRateApprove: v1('admin/product-rates/approve'),
    productRateReject: v1('admin/product-rates/reject'),
    assignments: v1('team-leader/operation-assignments'),
    assignmentsBulk: v1('team-leader/operation-assignments/bulk'),
    assignmentOperations: v1('team-leader/operation-assignments/operations'),
    assignmentReplace: (id: number) => v1(`team-leader/operation-assignments/${id}/replace`),
    assignmentClose: (id: number) => v1(`team-leader/operation-assignments/${id}/close`),
    assignmentCopy: v1('team-leader/operation-assignments/copy'),
    orderLineTeams: v1('manager/order-line-teams'),
    orderLineTeamsBulk: v1('manager/order-line-teams/bulk'),
    outputGrid: (role: 'team-leader' | 'manager') => v1(`${role}/output-records/grid`),
    output: (role: 'team-leader' | 'manager') => v1(`${role}/output-records`),
    defects: (role: 'team-leader' | 'manager') => v1(`${role}/defect-records`),
    defectUpdate: (role: 'team-leader' | 'manager', id: number) =>
      v1(`${role}/defect-records/${id}`),
    defectLimit: (role: 'team-leader' | 'manager') => v1(`${role}/defect-records/limit`),
    defectCancel: (role: 'team-leader' | 'manager', id: number) =>
      v1(`${role}/defect-records/${id}/cancel`),
    qcBatches: (role: 'qa-qc' | 'manager') => v1(`${role}/qc-batches`),
    qcBatch: (role: 'qa-qc' | 'manager', id: number) => v1(`${role}/qc-batches/${id}`),
    qcBatchDelete: (role: 'qa-qc' | 'manager', id: number) => v1(`${role}/qc-batches/${id}/delete`),
    qcOnLine: v1('qa-qc/qc-batches/on-line'),
    myDefects: v1('common/my-defects'),
  },
} as const;
