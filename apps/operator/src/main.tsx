import { configureStaffSession } from '@umbrine/auth/staff';
import '@umbrine/i18n';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { QueryClientProvider } from '@tanstack/react-query';
import { RouterProvider } from '@tanstack/react-router';
import { createPortalRouter } from './app/router';
import { createPortalQueryClient } from '@umbrine/app-shell/query-client';
import { NotificationsProvider } from '@umbrine/ui/components/notifications';
import './style.css';

const queryClient = createPortalQueryClient();
configureStaffSession(queryClient);
const router = createPortalRouter(queryClient);

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <NotificationsProvider>
      <QueryClientProvider client={queryClient}>
        <RouterProvider router={router} />
      </QueryClientProvider>
    </NotificationsProvider>
  </StrictMode>,
);
