import type { ReactNode } from 'react';
import { Toast } from '@base-ui/react/toast';
import { XIcon } from 'lucide-react';
import { i18n, useTranslation } from '@umbrine/i18n';
import { Button } from './button';
import { describeError } from '../lib/error-message';

const notifications = Toast.createToastManager();

export function notifyRequestError(error: unknown) {
  notifications.add({
    id: 'request-error',
    title: i18n.t(($) => $['feedback.requestFailed']),
    description: describeError(error),
    priority: 'low',
    timeout: 0,
  });
}

export function NotificationsProvider({ children }: { children: ReactNode }) {
  return (
    <Toast.Provider toastManager={notifications}>
      <>
        {children}
        <NotificationViewport />
      </>
    </Toast.Provider>
  );
}
function NotificationViewport() {
  const { t } = useTranslation('common');
  const { toasts } = Toast.useToastManager();
  return (
    <Toast.Portal>
      <Toast.Viewport className="fixed bottom-4 right-4 z-[100] flex max-h-[80dvh] w-[min(24rem,calc(100vw-2rem))] flex-col gap-3">
        {toasts.map((toast) => (
          <Toast.Root
            key={toast.id}
            toast={toast}
            className="relative rounded-xl border border-border bg-popover p-4 pr-12 text-popover-foreground shadow-lg data-limited:hidden"
          >
            <Toast.Title className="text-sm font-semibold" />
            <Toast.Description className="mt-1 wrap-break-word text-sm text-muted-foreground" />
            <Toast.Close
              aria-label={t(($) => $['feedback.dismiss'])}
              render={<Button variant="ghost" size="icon-sm" className="absolute right-2 top-2" />}
            >
              <XIcon aria-hidden="true" />
            </Toast.Close>
          </Toast.Root>
        ))}
      </Toast.Viewport>
    </Toast.Portal>
  );
}
