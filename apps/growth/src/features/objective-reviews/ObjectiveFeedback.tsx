import { useQuery } from '@tanstack/react-query';
import { formatDateTime, useTranslation } from '@umbrine/i18n';
import { WorkflowNotice } from '@umbrine/ui/components/workflow-notice';
import { reviewApi, reviewKey, type ReviewScope } from './api';

export function ObjectiveFeedback({
  organizationSlug,
  userId,
  objectiveSlug,
  scope,
}: {
  organizationSlug: string;
  userId: string;
  objectiveSlug: string;
  scope: ReviewScope;
}) {
  const { t } = useTranslation('objectiveReviews');
  const query = useQuery({
    queryKey: reviewKey(userId, organizationSlug, objectiveSlug, scope),
    queryFn: () =>
      scope.kind === 'own'
        ? reviewApi.mine(organizationSlug, objectiveSlug)
        : scope.kind === 'shared'
          ? reviewApi.shared(organizationSlug, scope.personSlug, objectiveSlug)
          : reviewApi.assigned(organizationSlug, objectiveSlug).then((value) => value.review),
    meta: { errorDisplay: 'inline' },
  });
  if (query.error || !query.data) return null;
  const review = query.data;
  const returned = review.status === 'AgreementReturned' || review.status === 'ClaimReturned';
  const decision =
    review.status === 'AgreementReturned'
      ? review.agreementDecisions.filter((x) => !x.isAgreed).at(-1)
      : review.status === 'ClaimReturned'
        ? review.decisions
            .filter((x) => x.submissionId === review.currentSubmissionId && !x.isAccepted)
            .at(-1)
        : null;
  if (!returned || !decision) return null;
  return (
    <WorkflowNotice
      title={t(($) => $[review.status])}
      destructive
      attribution={t(($) => $.recordedBy, {
        name: decision.decidedBy.displayName,
        date: formatDateTime(decision.decidedAt),
      })}
    >
      {decision.explanation}
      <p className="mt-3 text-sm">
        {t(($) => (review.status === 'AgreementReturned' ? $.revisePlan : $.reviseCompletion))}
      </p>
    </WorkflowNotice>
  );
}
