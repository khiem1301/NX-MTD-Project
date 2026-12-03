/** DEV-ALL-224: các field tỷ lệ % của đơn, nhập ở thanh đáy form. */
export const BUDGET_FIELD_NAMES = ['materialBudgetPercent', 'laborBudgetPercent'] as const;

export type BudgetErrors = Partial<Record<(typeof BUDGET_FIELD_NAMES)[number], string>>;
