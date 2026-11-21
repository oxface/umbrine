import { useMutation, useQueryClient } from '@tanstack/react-query';
import { HandshakeIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { Objective } from './api';
import { ClaimEditor } from './ClaimEditor';
import type { ReviewAssistant } from './ReviewAssistant';
import { reviewApi, reviewKey, type Review } from './api';

export function OwnAssessment({
  organizationSlug,
  userId,
  objective,
  review,
  disabled,
  fetching,
  readOnly = false,
  onSaved,
  onRefused,
  Assistant,
}: {
  organizationSlug: string;
  userId: string;
  objective: Objective;
  review: Review;
  disabled: boolean;
  fetching: boolean;
  readOnly?: boolean;
  onSaved: (review: Review) => Promise<void>;
  onRefused?: () => void;
  Assistant?: ReviewAssistant;
}) {
  const { t } = useTranslation('objectiveReviews');
  const client = useQueryClient();
  const command = useMutation({
    mutationFn: (
      request:
        { kind: 'agreement' } | { kind: 'submit'; draftVersion: Review['claimDraft']['version'] },
    ) =>
      request.kind === 'agreement'
        ? reviewApi.request(organizationSlug, objective.slug, {
            expectedVersion: review.version,
            expectedObjectiveVersion: objective.version,
          })
        : reviewApi.submit(organizationSlug, objective.slug, {
            expectedVersion: review.version,
            expectedDraftVersion: request.draftVersion,
            expectedObjectiveVersion: objective.version,
          }),
    onSuccess: (saved) => onSaved(saved),
    onError: (error) => {
      const status = 'status' in error ? error.status : undefined;
      if (status === 401 || status === 403 || status === 404) onRefused?.();
    },
    meta: { errorDisplay: 'inline' },
  });
  useUnsavedChanges(command.isPending);
  const canRequest =
    review.status === 'Draft' ||
    review.status === 'AgreementReturned' ||
    (review.status === 'ClaimReturned' && !review.currentAgreementId);
  const canSubmit =
    !!review.currentAgreementId &&
    (review.status === 'Agreed' ||
      review.status === 'ClaimPending' ||
      review.status === 'ClaimReturned');
  const hasClaimWork =
    review.agreementDecisions.some((decision) => decision.isAgreed) ||
    Number(review.claimDraft.version) > 0;
  const terminal =
    readOnly ||
    review.isRoadmapClosed ||
    review.status === 'Accepted' ||
    objective.state === 'cancelled';
  return (
    <>
      <ErrorMessage error={command.error} />
      {canRequest && !terminal && (
        <div className="space-y-4">
          <p className="text-sm">{t(($) => $.noAgreement)}</p>
          <Button
            disabled={
              disabled ||
              command.isPending ||
              fetching ||
              !review.assessors.some((item) => item.isReady) ||
              objective.state === 'cancelled'
            }
            onClick={() => command.mutate({ kind: 'agreement' })}
          >
            <HandshakeIcon aria-hidden="true" />
            {t(($) => $.requestAgreement)}
          </Button>
        </div>
      )}
      {hasClaimWork && (
        <ClaimEditor
          organizationSlug={organizationSlug}
          userId={userId}
          objective={objective}
          review={review}
          busy={command.isPending}
          disabled={disabled || terminal}
          terminal={terminal}
          Assistant={Assistant}
          submitBlocked={fetching || !canSubmit || !review.assessors.some((item) => item.isReady)}
          onSaved={async () => {
            await client.invalidateQueries({
              queryKey: reviewKey(userId, organizationSlug, objective.slug, { kind: 'own' }),
            });
          }}
          onSubmit={(draftVersion) => command.mutate({ kind: 'submit', draftVersion })}
        />
      )}
    </>
  );
}
