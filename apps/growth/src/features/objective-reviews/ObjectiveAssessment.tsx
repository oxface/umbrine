import { useQuery, useQueryClient } from '@tanstack/react-query';
import { RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { QueryContent } from '@umbrine/ui/components/query-content';
import type { Objective } from '../roadmap/api';
import { reviewApi, reviewKey, type ReviewScope } from './api';
import {
  ObjectiveCancellation,
  OwnAssessment,
  ReviewDecision,
} from '@umbrine/growth-objective-work';
import { ObjectiveAssistant } from '../objective-assistance/ObjectiveAssistant';
import { SkillReference } from '../roadmap/SkillMapping';
import { ReviewHistory, AgreementSnapshot } from './ReviewHistory';
import { AttachedCoverage } from '../objective-assistance/AttachedCoverage';

export function ObjectiveAssessment({
  organizationSlug,
  userId,
  objective,
  scope,
  disabled = false,
  readOnly = false,
}: {
  organizationSlug: string;
  userId: string;
  objective: Objective;
  scope: ReviewScope;
  disabled?: boolean;
  readOnly?: boolean;
}) {
  const { t } = useTranslation('objectiveReviews');
  const { t: roadmapText } = useTranslation('roadmap');
  const client = useQueryClient();
  const key = reviewKey(userId, organizationSlug, objective.slug, scope);
  const query = useQuery({
    queryKey: key,
    queryFn: () =>
      scope.kind === 'own'
        ? reviewApi.mine(organizationSlug, objective.slug)
        : scope.kind === 'shared'
          ? reviewApi.shared(organizationSlug, scope.personSlug, objective.slug)
          : reviewApi.assigned(organizationSlug, objective.slug).then((result) => result.review),
    meta: { errorDisplay: 'inline' },
  });
  const refresh = async () => {
    if (scope.kind === 'shared') {
      await Promise.all([
        client.invalidateQueries({
          queryKey: ['growth-shared', userId, organizationSlug, scope.personSlug],
        }),
        client.invalidateQueries({ queryKey: ['growth-review-work', userId, organizationSlug] }),
        client.invalidateQueries({
          queryKey: ['growth-review', userId, organizationSlug, objective.slug],
        }),
      ]);
      return;
    }
    await Promise.all([
      client.invalidateQueries({ queryKey: key }),
      client.invalidateQueries({ queryKey: ['growth-review-work', userId, organizationSlug] }),
      client.invalidateQueries({
        queryKey: ['growth-objective', userId, organizationSlug, objective.slug],
      }),
      client.invalidateQueries({ queryKey: ['growth-objectives', userId, organizationSlug] }),
      ...(scope.kind === 'assigned'
        ? [
            client.invalidateQueries({
              queryKey: ['growth-review', userId, organizationSlug, objective.slug, 'workspace'],
            }),
          ]
        : []),
    ]);
  };
  return (
    <QueryContent state={query} loading={t(($) => $.loading)}>
      {(review) => {
        const agreement = review.agreementRequests.find(
          (item) => item.id === review.currentAgreementId,
        );
        const pending = review.status === 'AgreementPending' || review.status === 'ClaimPending';
        const showReviewStatus =
          review.status !== 'CancellationPending' && review.status !== 'Cancelled';
        return (
          <div className="space-y-5">
            {review.isRoadmapClosed && (
              <p className="text-sm text-muted-foreground">{roadmapText(($) => $.closedHelp)}</p>
            )}
            <div className="flex flex-wrap items-center justify-between gap-3">
              {showReviewStatus && (
                <Badge
                  variant={
                    review.status === 'ClaimReturned' || review.status === 'AgreementReturned'
                      ? 'destructive'
                      : 'secondary'
                  }
                >
                  {t(($) => $[review.status])}
                </Badge>
              )}
              <Button
                variant="outline"
                size="sm"
                className="ml-auto"
                disabled={query.isFetching}
                onClick={() => void refresh()}
              >
                <RefreshCwIcon aria-hidden="true" />
                {t(($) => $.refresh)}
              </Button>
            </div>
            <div className="space-y-2 text-sm">
              <h3>{t(($) => $.assessors)}</h3>
              <p>
                {review.assessors.map((item) => item.actor.displayName).join(', ') ||
                  t(($) => $.unassigned)}
              </p>
              {review.assessors.length > 0 && !review.assessors.some((item) => item.isReady) && (
                <p className="text-destructive">{t(($) => $.notReady)}</p>
              )}
            </div>
            <ObjectiveCancellation
              organizationSlug={organizationSlug}
              objective={objective}
              review={review}
              scope={scope.kind === 'own' ? 'own' : review.canDecide ? 'reviewer' : 'read'}
              disabled={disabled || query.isFetching}
              onSaved={refresh}
            />
            {agreement && !(review.canDecide && pending) && (
              <details className="rounded-lg border border-border p-4">
                <summary className="cursor-pointer font-medium">{t(($) => $.agreement)}</summary>
                <div className="mt-4">
                  <AgreementSnapshot
                    organizationSlug={organizationSlug}
                    objectiveSlug={objective.slug}
                    scope={scope}
                    agreement={agreement}
                  />
                </div>
              </details>
            )}
            {scope.kind === 'own' && review.status !== 'CancellationPending' && (
              <OwnAssessment
                organizationSlug={organizationSlug}
                userId={userId}
                objective={objective}
                review={review}
                disabled={disabled || readOnly || review.isRoadmapClosed}
                readOnly={readOnly}
                fetching={query.isFetching}
                Assistant={ObjectiveAssistant}
                onSaved={refresh}
              />
            )}
            {scope.kind !== 'own' && review.canDecide && pending && !review.isRoadmapClosed && (
              <ReviewDecision
                organizationSlug={organizationSlug}
                objectiveSlug={objective.slug}
                objective={objective}
                userId={userId}
                review={review}
                Assistant={ObjectiveAssistant}
                renderRequirement={(requirement) => (
                  <SkillReference
                    organizationSlug={organizationSlug}
                    assignedObjectiveSlug={objective.slug}
                    requirement={requirement}
                  />
                )}
                onSaved={refresh}
                reload={async () => {
                  const fresh = await query.refetch();
                  if (!fresh.data || fresh.error) throw fresh.error;
                  return fresh.data;
                }}
              />
            )}
            {scope.kind === 'shared' && !review.canDecide && (
              <p className="text-sm">{t(($) => $.readonly)}</p>
            )}
            <AttachedCoverage
              sourceVersion={`${objective.version}:${review.version}:${review.claimDraft.version}`}
              organizationSlug={organizationSlug}
              userId={userId}
              objectiveSlug={objective.slug}
              scope={scope.kind === 'own' ? { kind: 'own', purpose: 'Completion' } : scope}
            />
            <ReviewHistory
              organizationSlug={organizationSlug}
              objectiveSlug={objective.slug}
              scope={scope}
              review={review}
            />
          </div>
        );
      }}
    </QueryContent>
  );
}
