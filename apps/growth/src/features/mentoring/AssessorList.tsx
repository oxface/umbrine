import { useQuery } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { UserMinusIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { assessorsApi, type AssessorSet } from './assessors-api';

export function AssessorList({
  assessors,
  busy = false,
  onRemove,
}: {
  assessors: AssessorSet['assessors'];
  busy?: boolean;
  onRemove?: (assessor: AssessorSet['assessors'][number]) => void;
}) {
  const { t } = useTranslation('objectiveReviews');
  return (
    <div className="space-y-3">
      <p className="text-sm text-muted-foreground">{t(($) => $.anyAssessorHelp)}</p>
      {assessors.length ? (
        <ul className="divide-y divide-border rounded-lg border border-border">
          {assessors.map((assessor) => (
            <li
              key={assessor.actor.userId}
              className="flex flex-wrap items-center justify-between gap-2 p-3"
            >
              <span>{assessor.actor.displayName}</span>
              <div className="flex items-center gap-2">
                {!assessor.isReady && (
                  <Badge variant="destructive">{t(($) => $.unavailable)}</Badge>
                )}
                {onRemove && (
                  <Button
                    variant="outline"
                    size="sm"
                    disabled={busy}
                    aria-label={t(($) => $.removeAssessor, { name: assessor.actor.displayName })}
                    onClick={() => onRemove(assessor)}
                  >
                    <UserMinusIcon aria-hidden="true" />
                    {t(($) => $.remove)}
                  </Button>
                )}
              </div>
            </li>
          ))}
        </ul>
      ) : (
        <p>{t(($) => $.unassigned)}</p>
      )}
    </div>
  );
}

export function RoadmapAssessorList({
  organizationSlug,
  userId,
  roadmapId,
  personSlug,
}: {
  organizationSlug: string;
  userId: string;
  roadmapId: string;
  personSlug?: string;
}) {
  const { t } = useTranslation('objectiveReviews');
  const query = useQuery({
    queryKey: personSlug
      ? ['growth-shared', userId, organizationSlug, personSlug, 'assessors', roadmapId]
      : ['growth-own-assessors', userId, organizationSlug, roadmapId],
    queryFn: () =>
      personSlug
        ? assessorsApi.shared(organizationSlug, personSlug, roadmapId)
        : assessorsApi.own(organizationSlug, roadmapId),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <section className="space-y-4">
      <h2>{t(($) => $.assessors)}</h2>
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(set) => <AssessorList assessors={set.assessors} />}
      </QueryContent>
    </section>
  );
}
