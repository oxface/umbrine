import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { formatAbsenceDates } from '../leave/leave-presentation';
import { UnavailableTask } from './UnavailableTask';
import { useExpertInboxTask, type ExpertResponse } from './useExpertInboxTask';

export function InboxExpertTask({
  organizationSlug,
  id,
  refreshInbox,
  onResolved,
}: {
  organizationSlug: string;
  id: string;
  refreshInbox: () => Promise<unknown>;
  onResolved: (status: ExpertResponse) => Promise<void>;
}) {
  const { t } = useTranslation('projects');
  const locale = useLocale();
  const { workspaceQuery, unavailable, answer } = useExpertInboxTask({
    organizationSlug,
    id,
    refreshInbox,
    onResolved,
  });

  if (unavailable) return <UnavailableTask />;

  return (
    <QueryContent state={workspaceQuery} loading={t(($) => $.loadingExpertRequests)}>
      {(item) => (
        <div className="grid gap-5">
          <dl className="m-0 grid gap-4 rounded-xl border border-border p-4">
            <div>
              <dt className="text-sm text-muted-foreground">{t(($) => $.expertRequestedDates)}</dt>
              <dd className="m-0">
                {formatAbsenceDates(locale, { startOn: item.startsOn, endOn: item.endsOn })}
              </dd>
            </div>
            {item.expectedEffort && (
              <div>
                <dt className="text-sm text-muted-foreground">
                  {t(($) => $.expertExpectedEffort)}
                </dt>
                <dd className="m-0">
                  {t(
                    ($) =>
                      $[
                        item.expectedEffort?.cadence === 'Weekly'
                          ? 'expertEffortWeekly'
                          : 'expertEffortTotal'
                      ],
                    {
                      duration: new Intl.NumberFormat(locale, {
                        style: 'unit',
                        unit: 'hour',
                        unitDisplay: 'long',
                        maximumFractionDigits: 20,
                      }).format(Number(item.expectedEffort.hours)),
                    },
                  )}
                </dd>
              </div>
            )}
            {item.criteria.technologies.length > 0 && (
              <div>
                <dt className="text-sm text-muted-foreground">{t(($) => $.expertCriteria)}</dt>
                <dd className="m-0 wrap-break-word">
                  {[
                    item.criteria.technologies.join(', '),
                    item.criteria.deploymentContext,
                    item.criteria.preferredProvider &&
                      t(($) => $.expertPreferredProviderValue, {
                        provider: item.criteria.preferredProvider,
                      }),
                  ]
                    .filter(Boolean)
                    .join(' · ')}
                </dd>
              </div>
            )}
            <div>
              <dt className="text-sm text-muted-foreground">
                {t(($) => $.expertRequestDescription)}
              </dt>
              <dd className="m-0 wrap-break-word whitespace-pre-wrap">{item.description}</dd>
            </div>
          </dl>
          <ErrorMessage error={answer.error} />
          <div className="flex flex-wrap gap-2">
            <Button disabled={answer.isPending} onClick={() => answer.mutate('Accept')}>
              {t(($) => $.acceptExpertInvitation)}
            </Button>
            <Button
              variant="outline"
              disabled={answer.isPending}
              onClick={() => answer.mutate('Decline')}
            >
              {t(($) => $.declineExpertInvitation)}
            </Button>
          </div>
        </div>
      )}
    </QueryContent>
  );
}
