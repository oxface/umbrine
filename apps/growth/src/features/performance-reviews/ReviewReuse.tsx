import { formatDateTime, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { CopyIcon, CheckIcon } from 'lucide-react';
import type { Review, Scope, Finding } from './api';

export function priorResult(review: Review, scope: Scope) {
  return review.sources
    .filter(
      (source) =>
        source.skillSlug === scope.skillSlug &&
        source.revision === scope.revision &&
        source.levelKey &&
        (source.kind === 'standing' || source.kind === 'provisional-baseline'),
    )
    .sort((a, b) => {
      if (a.kind !== b.kind) return a.kind === 'standing' ? -1 : 1;
      return b.assessedAt.localeCompare(a.assessedAt);
    })[0];
}
export function reusedFinding(
  scope: Scope,
  source: NonNullable<ReturnType<typeof priorResult>>,
  reaffirmed: boolean,
  narrative: string,
): Finding {
  return {
    skillSlug: scope.skillSlug,
    outcome: reaffirmed ? 'Demonstrated' : 'NotAssessed',
    levelKey: reaffirmed ? source.levelKey : null,
    narrative,
    assessedPointKeys: [],
    deferralReason: '',
    levelDecision: 'Retain',
    basis: reaffirmed ? 'Reaffirmed' : 'CarriedForward',
    priorSourceId: source.id,
    experienceConfirmation: null,
  };
}
/** Identifies the retained earlier result a carried-forward or reaffirmed finding refers to. */
export function PriorSourceLine({
  sources,
  priorSourceId,
}: {
  sources: Review['sources'];
  priorSourceId?: string | null;
}) {
  const { t } = useTranslation('performanceReviews');
  const source = priorSourceId && sources.find((item) => item.id === priorSourceId);
  if (!source) return null;
  return (
    <p className="text-sm">
      {t(($) => $.previousResult)}: {source.author} · {formatDateTime(source.assessedAt)} ·{' '}
      {t(($) => (source.kind === 'standing' ? $.priorStanding : $.provisional))}
    </p>
  );
}
export function PriorResult({
  review,
  scope,
  finding,
  disabled,
  onChange,
}: {
  review: Review;
  scope: Scope;
  finding: Finding;
  disabled: boolean;
  onChange: (value: Finding) => void;
}) {
  const { t } = useTranslation('performanceReviews');
  const previous = finding.priorSourceId
    ? review.sources.find((source) => source.id === finding.priorSourceId)
    : priorResult(review, scope);
  if (!previous) return null;
  const label = scope.rubric.levels.find((level) => level.key === previous.levelKey)?.label;
  return (
    <section className="space-y-3 rounded-lg border border-border p-4">
      <div className="flex flex-wrap items-center gap-2">
        <h3>{t(($) => $.previousResult)}</h3>
        <Badge variant="outline">{label}</Badge>
        <Badge variant="outline">
          {t(($) => (previous.kind === 'standing' ? $.priorStanding : $.provisional))}
        </Badge>
      </div>
      <p className="text-xs text-muted-foreground">
        {previous.author} · {formatDateTime(previous.assessedAt)}
      </p>
      {previous.description && (
        <p className="whitespace-pre-wrap text-sm">{previous.description}</p>
      )}
      {finding.basis === 'CarriedForward' && <p className="text-sm">{t(($) => $.carryHelp)}</p>}
      {!disabled && (
        <div className="flex flex-wrap gap-2">
          <Button
            variant="outline"
            onClick={() =>
              onChange(
                reusedFinding(
                  scope,
                  previous,
                  false,
                  t(($) => $.carriedNarrative, {
                    source: previous.title,
                    date: formatDateTime(previous.assessedAt),
                  }),
                ),
              )
            }
          >
            <CopyIcon aria-hidden="true" />
            {t(($) => $.carryForward)}
          </Button>
          <Button
            variant="outline"
            onClick={() =>
              onChange(
                reusedFinding(
                  scope,
                  previous,
                  true,
                  t(($) => $.reaffirmedNarrative, {
                    level: label ?? t(($) => $.noLevel),
                    date: formatDateTime(previous.assessedAt),
                  }),
                ),
              )
            }
          >
            <CheckIcon aria-hidden="true" />
            {t(($) => $.reaffirm)}
          </Button>
        </div>
      )}
    </section>
  );
}
