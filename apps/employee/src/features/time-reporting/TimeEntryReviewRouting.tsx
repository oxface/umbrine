import { useTranslation } from '@umbrine/i18n';
import { entryStatuses, type TimeEntry } from '@umbrine/time-reporting-work';

export function TimeEntryReviewRouting({
  route,
  status,
  awaitsReviewerDesignation = false,
}: {
  route: TimeEntry['reviewRoute'];
  status?: TimeEntry['status'];
  awaitsReviewerDesignation?: boolean;
}) {
  const { t } = useTranslation('timeReporting');
  if (!route) return null;

  const { primaryReviewerName, substituteReviewerName } = route;
  const nextStep =
    status === entryStatuses.submitted
      ? awaitsReviewerDesignation
        ? 'reviewRouteAwaitingDesignation'
        : 'reviewRoutePending'
      : status === entryStatuses.returned
        ? 'reviewRouteResubmit'
        : 'reviewRouteSubmit';

  return (
    <section className="space-y-2 rounded-lg border border-border p-3">
      <h3 className="m-0 text-sm font-semibold">{t(($) => $.reviewRouting)}</h3>
      {primaryReviewerName || substituteReviewerName ? (
        <>
          <dl className="m-0 grid grid-cols-[max-content_minmax(0,1fr)] gap-x-4 gap-y-1 text-sm">
            {primaryReviewerName && (
              <>
                <dt className="text-muted-foreground">{t(($) => $.primaryReviewer)}</dt>
                <dd className="m-0 wrap-break-word">{primaryReviewerName}</dd>
              </>
            )}
            {substituteReviewerName && (
              <>
                <dt className="text-muted-foreground">{t(($) => $.substituteReviewer)}</dt>
                <dd className="m-0 wrap-break-word">{substituteReviewerName}</dd>
              </>
            )}
          </dl>
          <p className="m-0 text-sm text-muted-foreground">{t(($) => $[nextStep])}</p>
        </>
      ) : (
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $.reviewRouteUnavailable)}</p>
      )}
    </section>
  );
}
