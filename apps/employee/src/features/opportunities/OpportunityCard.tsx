import { useMutation } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useId, useState } from 'react';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Textarea } from '@umbrine/ui/components/textarea';
import { opportunitiesApi, type Opportunity } from './api';

export function OpportunityCard({
  item,
  organizationSlug,
  refresh,
}: {
  item: Opportunity;
  organizationSlug: string;
  refresh: () => Promise<unknown>;
}) {
  const { t } = useTranslation('projects');
  const locale = useLocale();
  const noteId = useId();
  const titleId = useId();
  const [note, setNote] = useState('');
  const respond = useMutation({
    mutationFn: () =>
      item.myStatus === 'Interested'
        ? opportunitiesApi.withdraw(organizationSlug, item.id)
        : opportunitiesApi.express(organizationSlug, item.id, note),
    onSuccess: refresh,
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409) return refresh();
    },
    meta: { errorDisplay: 'inline' },
  });
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const criteria = [
    item.criteria.technologies.join(', '),
    item.criteria.deploymentContext,
    item.criteria.preferredProvider &&
      t(($) => $.expertPreferredProviderValue, { provider: item.criteria.preferredProvider }),
  ]
    .filter(Boolean)
    .join(' · ');
  const duration =
    item.expectedEffort &&
    new Intl.NumberFormat(locale, {
      style: 'unit',
      unit: 'hour',
      unitDisplay: 'long',
      maximumFractionDigits: 20,
    }).format(Number(item.expectedEffort.hours));

  return (
    <article
      aria-labelledby={titleId}
      className="grid gap-4 rounded-xl border border-border bg-card p-4"
    >
      <header className="grid gap-1">
        <h2 id={titleId} className="m-0 text-lg font-semibold wrap-break-word">
          {item.title}
        </h2>
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $.expertOpportunityOwner, { name: item.requestedBy })}
        </p>
      </header>
      <p className="m-0 wrap-break-word whitespace-pre-wrap">{item.description}</p>
      <dl className="m-0 grid gap-3 sm:grid-cols-2">
        <div>
          <dt className="text-sm text-muted-foreground">{t(($) => $.expertRequestedDates)}</dt>
          <dd className="m-0">
            {dates.formatRange(new Date(item.startsOn), new Date(item.endsOn))}
          </dd>
        </div>
        <div>
          <dt className="text-sm text-muted-foreground">{t(($) => $.expertInterestDeadline)}</dt>
          <dd className="m-0">{dates.format(new Date(item.interestDeadline))}</dd>
        </div>
        {duration && (
          <div>
            <dt className="text-sm text-muted-foreground">{t(($) => $.expertExpectedEffort)}</dt>
            <dd className="m-0">
              {t(
                ($) =>
                  $[
                    item.expectedEffort?.cadence === 'Weekly'
                      ? 'expertEffortWeekly'
                      : 'expertEffortTotal'
                  ],
                { duration },
              )}
            </dd>
          </div>
        )}
        {criteria && (
          <div>
            <dt className="text-sm text-muted-foreground">{t(($) => $.expertCriteria)}</dt>
            <dd className="m-0 wrap-break-word">{criteria}</dd>
          </div>
        )}
      </dl>
      {item.myStatus && (
        <p className="m-0 font-medium">{t(($) => $.expertInterestStatus[item.myStatus!])}</p>
      )}
      {item.myNote && <p className="m-0 wrap-break-word whitespace-pre-wrap">{item.myNote}</p>}
      {!item.isOpen && (
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $.expertOpportunityClosed)}</p>
      )}
      <ErrorMessage error={respond.error} />
      {item.isOpen && !item.myStatus && (
        <form
          className="grid gap-2"
          onSubmit={(event) => {
            event.preventDefault();
            if (!respond.isPending) respond.mutate();
          }}
        >
          <label htmlFor={noteId} className="text-sm font-medium">
            {t(($) => $.expertInterestNoteOptional)}
          </label>
          <Textarea
            id={noteId}
            rows={2}
            value={note}
            maxLength={1000}
            disabled={respond.isPending}
            onChange={(event) => setNote(event.currentTarget.value)}
          />
          <Button type="submit" className="w-fit" disabled={respond.isPending}>
            {t(($) => $.expertExpressInterest)}
          </Button>
        </form>
      )}
      {item.myStatus === 'Interested' && (
        <Button
          type="button"
          variant="outline"
          className="w-fit"
          disabled={respond.isPending}
          onClick={() => respond.mutate()}
        >
          {t(($) => $.expertWithdrawInterest)}
        </Button>
      )}
    </article>
  );
}
