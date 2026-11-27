import type { ReactNode } from 'react';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button, buttonVariants } from '@umbrine/ui/components/button';

export function NotificationCard({
  source,
  activityAt,
  label,
  title,
  action,
  isRead,
  onRead,
  saving,
  children,
}: {
  source: string;
  activityAt?: string | null;
  label: string;
  title?: string | null;
  action?: { href: string; label: string };
  isRead: boolean;
  onRead: () => void;
  saving: boolean;
  children?: ReactNode;
}) {
  const { t } = useTranslation('employee');
  const locale = useLocale();
  const day = activityAt
    ? new Intl.DateTimeFormat(locale, { dateStyle: 'medium' }).format(new Date(activityAt))
    : null;
  return (
    <li className="grid gap-4 rounded-xl border border-border bg-card p-4 sm:flex sm:items-center sm:justify-between">
      <div className="min-w-0 space-y-1 wrap-break-word">
        <p className="m-0 text-xs text-muted-foreground">
          {source}
          {day && activityAt && (
            <>
              {' '}
              · <time dateTime={activityAt}>{day}</time>
            </>
          )}
        </p>
        {title ? (
          <>
            <p className="m-0 text-sm font-medium text-primary">{label}</p>
            <h2 className="m-0 text-base font-semibold">{title}</h2>
          </>
        ) : (
          <h2 className="m-0 text-base font-semibold">{label}</h2>
        )}
        {children}
        <div className="mt-2" aria-live="polite">
          <Badge variant={isRead ? 'outline' : 'default'}>
            {t(($) => $[isRead ? 'notificationRead' : 'notificationUnread'])}
          </Badge>
        </div>
      </div>
      <div className="flex shrink-0 flex-wrap items-center gap-2">
        {action && (
          <a className={buttonVariants({ size: 'sm' })} href={action.href}>
            {action.label}
          </a>
        )}
        {!isRead && (
          <Button variant="outline" size="sm" onClick={onRead} disabled={saving}>
            {t(($) => $.markNotificationRead)}
          </Button>
        )}
      </div>
    </li>
  );
}
