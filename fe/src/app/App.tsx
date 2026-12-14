import { RouterProvider } from 'react-router-dom';
import { OfflineBanner } from '@/components/common/OfflineBanner';
import { Providers } from './providers';
import { router } from './router';

export function App() {
  return (
    <Providers>
      <OfflineBanner />
      <RouterProvider router={router} />
    </Providers>
  );
}
