import { formatDateTime, useTranslation } from '@umbrine/i18n';
import { WorkflowNotice } from '@umbrine/ui/components/workflow-notice';
import type { Review } from './api';

export function ObjectiveReturnNotice({ review }: { review: Review }) {
  const { t } = useTranslation('objectiveReviews');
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
