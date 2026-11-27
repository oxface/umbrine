import { useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { BaselineMappingForm } from './BaselineMappingForm';
import { baselineApi, type BaselineReview } from './baseline-api';

export function BaselineReviewPanel({
  organizationSlug,
  requestId,
  queueKey,
  onClose,
}: {
  organizationSlug: string;
  requestId: string;
  queueKey: string[];
  onClose: () => void;
}) {
  const { t } = useTranslation('assessmentHistory');
  const { user } = useAccount();
  const cache = useQueryClient();
  const [busy, setBusy] = useState(false);
  const [confirmed, setConfirmed] = useState(false);
  const key = ['historical-baseline-review', user.id, organizationSlug, requestId];
  const query = useQuery({
    queryKey: key,
    queryFn: () => baselineApi.review(organizationSlug, requestId),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <RecordPanel
      title={query.data?.personName ?? t(($) => $.baselineQueueTitle)}
      description={t(($) => $.baselineReviewTitle)}
      onClose={onClose}
      busy={busy}
    >
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(review) => (
          <div className="grid gap-5">
            <div className="flex flex-wrap items-center gap-2">
              <Badge variant="secondary">{t(($) => $[review.status])}</Badge>
              {confirmed && <SaveStatus state="saved" label={t(($) => $.baselineConfirmed)} />}
            </div>
            <SharedEvidence review={review} />
            {review.mapping ? (
              <div className="grid gap-2 border-t border-border pt-4">
                <h2 className="m-0 text-sm font-semibold">{t(($) => $.recognizedBaseline)}</h2>
                <p className="m-0">
                  {review.mapping.skillName} · {review.mapping.levelLabel}
                </p>
                <p className="m-0 text-sm text-muted-foreground">
                  {t(($) => $.baselineConfirmedBy, { name: review.mapping.confirmedBy })}
                </p>
              </div>
            ) : (
              <BaselineMappingForm
                organizationSlug={organizationSlug}
                review={review}
                onBusy={setBusy}
                onConfirmed={async (result) => {
                  cache.setQueryData(key, result);
                  await cache.invalidateQueries({ queryKey: queueKey });
                  setConfirmed(true);
                }}
              />
            )}
          </div>
        )}
      </QueryContent>
    </RecordPanel>
  );
}

function SharedEvidence({ review }: { review: BaselineReview }) {
  const { t } = useTranslation('assessmentHistory');
  const locale = useLocale();
  const { evidence } = review;
  const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(
    new Date(evidence.assessedOn),
  );
  const metadata = [
    [t(($) => $.baselineSource), evidence.sourceName],
    [t(($) => $.baselineAssessmentDate), date],
    [t(($) => $.skillName), evidence.skillName],
    [t(($) => $.baselineSourceRating), evidence.assessedLevel],
    [t(($) => $.sourceReference), evidence.sourceReference],
    [t(($) => $.location), evidence.sourceLocation],
    [t(($) => $.rubric), evidence.rubricReference],
  ].filter(([, value]) => value.trim());
  const notes = [
    [t(($) => $.narrative), evidence.narrative],
    [t(($) => $.previous), evidence.previousFindings],
    [t(($) => $.newEvidence), evidence.newEvidence],
    [t(($) => $.gaps), evidence.remainingGaps],
  ].filter(([, value]) => value.trim());

  return (
    <section aria-label={t(($) => $.baselineEvidence)} className="grid gap-4">
      <dl className="m-0 grid gap-3 sm:grid-cols-2">
        {metadata.map(([label, value]) => (
          <div className="min-w-0" key={label}>
            <dt className="text-sm text-muted-foreground">{label}</dt>
            <dd className="m-0 mt-0.5 wrap-break-word text-sm font-medium">{value}</dd>
          </div>
        ))}
      </dl>
      {notes.map(([label, value]) => (
        <div key={label}>
          <h2 className="m-0 text-sm font-semibold">{label}</h2>
          <p className="m-0 mt-1 whitespace-pre-wrap wrap-break-word text-sm">{value}</p>
        </div>
      ))}
    </section>
  );
}
