import { useProductComponents } from '@/hooks/useOrderLookups';

/** Chi tiết vải (PANEL) của mã hàng để chọn ở cột Chi tiết; phụ liệu (TRIM) không gắn được vào công đoạn. */
export function usePanelComponentOptions(productId: number | undefined) {
  const productComponents = useProductComponents(productId);
  return (productComponents.data ?? [])
    .filter((c) => c.componentType === 'Panel')
    .map((c) => ({ value: c.componentName, label: c.componentName }));
}
