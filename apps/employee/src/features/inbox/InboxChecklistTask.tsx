import { useMutation } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { confirmExternalChecklistActivity } from './api';
import type { ChecklistInboxItem } from './inbox-item';

const personnelOrigin = (import.meta.env.VITE_PERSONNEL_ORIGIN as string | undefined)?.replace(
  /\/+$/,
  '',
);

export function InboxChecklistTask({
  organizationSlug,
  item,
  process,
  onResolved,
  refreshInbox,
}: {
  organizationSlug: string;
  item: ChecklistInboxItem['checklist'];
  process: ChecklistInboxItem['process'];
  onResolved: () => Promise<void>;
  refreshInbox: () => Promise<unknown>;
}) {
  const { t } = useTranslation('employee');
  const locale = useLocale();
  const confirm = useMutation({
    mutationFn: () => confirmExternalChecklistActivity(organizationSlug, item.activityId, process),
    onSuccess: onResolved,
    onError: (error) => {
      if (error instanceof ApiError && [403, 404, 409].includes(error.status)) void refreshInbox();
    },
    meta: { errorDisplay: 'inline' },
  });
  const dueOn = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(
    new Date(`${item.dueOn}T00:00:00Z`),
  );
  const managerHref = `${personnelOrigin ?? ''}/organizations/${encodeURIComponent(organizationSlug)}/people/${encodeURIComponent(item.personSlug)}?tab=managers`;

  return (
    <div className="grid gap-3">
      <p className="m-0 text-sm text-muted-foreground">
        {t(($) => $.onboardingDue, { date: dueOn })}
      </p>
      {item.kind === 'External' ? (
        <>
          <p className="m-0 text-sm">
            {t(
              ($) =>
                $[process === 'offboarding' ? 'offboardingConfirmHelp' : 'onboardingConfirmHelp'],
            )}
          </p>
          <ErrorMessage error={confirm.error} />
          <Button className="w-fit" disabled={confirm.isPending} onClick={() => confirm.mutate()}>
            {t(($) => $.confirmExternalOnboarding)}
          </Button>
        </>
      ) : (
        <>
          <p className="m-0 text-sm">{t(($) => $.onboardingManagerHelp)}</p>
          {personnelOrigin && (
            <a className={buttonVariants({ className: 'w-fit' })} href={managerHref}>
              {t(($) => $.openPersonnelManagers)}
            </a>
          )}
        </>
      )}
    </div>
  );
}
