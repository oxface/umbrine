import { useMutation, useQueryClient } from '@tanstack/react-query';
import { HandshakeIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { Objective } from '../roadmap/api';
import { ClaimEditor } from './ClaimEditor';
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
}: {
  organizationSlug: string;
  userId: string;
  objective: Objective;
  review: Review;
  disabled: boolean;
  fetching: boolean;
  readOnly?: boolean;
  onSaved: () => Promise<void>;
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
    onSuccess: onSaved,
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
