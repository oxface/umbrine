import { useState } from 'react';
import { FilePlus2Icon } from 'lucide-react';
import { useTranslation, formatDateTime } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { performanceApi, type Review } from './api';
import { useReviewMutation } from './useReviewMutation';
import { ReviewCoverageAttachments } from './ReviewCoverageAttachments';
export function ReviewSources({
  organizationSlug,
  userId,
  review,
}: {
  organizationSlug: string;
  userId: string;
  review: Review;
}) {
  const { t } = useTranslation('performanceReviews');
  const { t: experienceText } = useTranslation('experience');
  const [selected, setSelected] = useState<string | null>(null);
  const source = review.sources.find((s) => s.id === selected);
  const include = useReviewMutation(organizationSlug, userId, review.id, () =>
    performanceApi.includeSources(organizationSlug, review.id, review.version),
  );
  return (
    <section className="space-y-5">
      <p className="text-sm">{t(($) => $.sourceHelp)}</p>
      <ReviewCoverageAttachments reports={review.coverageReports ?? []} />
      {review.canIncludeSources && (
        <Button variant="outline" disabled={include.isPending} onClick={() => include.mutate()}>
          <FilePlus2Icon aria-hidden="true" />
          {t(($) => $.includeSources)}
        </Button>
      )}
      <ErrorMessage error={include.error} />
      <ul className="space-y-3 pl-0">
        {review.sources.map((item) => (
          <li className="list-none rounded-lg border border-border p-4" key={item.id}>
            <Button
              variant="link"
              className="h-auto whitespace-normal p-0 text-left"
              onClick={() => setSelected(item.id)}
            >
              {item.title || review.skills.find((s) => s.skillSlug === item.skillSlug)?.name}
            </Button>
            <p className="text-sm">
              {item.author} · {formatDateTime(item.assessedAt)}
            </p>
            <Badge variant="outline">
              {item.kind === 'provisional-baseline'
                ? t(($) => $.provisional)
                : item.kind === 'standing'
                  ? t(($) => $.priorStanding)
                  : item.kind === 'experience' || item.kind === 'confirmed-experience'
                    ? experienceText(($) => $.title)
                    : item.kind === 'roadmap-progress'
                      ? t(($) => $.roadmapProgress)
                      : t(($) => $.roadmapFinding)}
            </Badge>
            {item.outcome && (
              <span className="ml-2 text-sm">
                {t(($) =>
                  item.outcome === 'Demonstrated'
                    ? $.Demonstrated
                    : item.outcome === 'Gap'
                      ? $.requirementGap
                      : $.NotAssessed,
                )}
              </span>
            )}
          </li>
        ))}
      </ul>
      {source && (
        <RecordPanel title={source.title} onClose={() => setSelected(null)}>
          <p className="whitespace-pre-wrap">{source.description}</p>
          <p className="text-sm">
            {source.author} · {formatDateTime(source.assessedAt)}
          </p>
          {source.evidence.map((progress) => (
            <section className="space-y-3 rounded-lg border border-border p-4" key={progress.key}>
              <p className="whitespace-pre-wrap">{progress.notes}</p>
              {progress.evidence.map((evidence, index) => (
                <div key={index}>
                  <p>{evidence.label}</p>
                  <p className="whitespace-pre-wrap text-sm">{evidence.suppliedText}</p>
                  {evidence.url && (
                    <a
                      href={evidence.url}
                      target="_blank"
                      rel="noreferrer"
                      className="text-sm text-primary underline"
                    >
                      {evidence.url}
                    </a>
                  )}
                </div>
              ))}
            </section>
          ))}
        </RecordPanel>
      )}
    </section>
  );
}
