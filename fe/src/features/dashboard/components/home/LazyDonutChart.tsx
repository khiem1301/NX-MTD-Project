import { Suspense, lazy, type ComponentProps } from 'react';

const Chart = lazy(() => import('./DonutChart').then((m) => ({ default: m.DonutChart })));

/** Tải recharts khi cần vẽ, để thư viện biểu đồ không nằm trong file JS chính. */
export function LazyDonutChart(props: ComponentProps<typeof Chart>) {
  return (
    <Suspense fallback={<div style={{ width: 96, height: 96, flex: 'none' }} />}>
      <Chart {...props} />
    </Suspense>
  );
}
