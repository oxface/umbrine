import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { reviewApi, type Objective, type Review } from './api';

type Scope = 'own' | 'reviewer' | 'read';
type Request = Review['cancellationRequests'][number];
type Decision = Review['cancellationDecisions'][number];
type Action =
  | { kind: 'request'; reason: string }
  | { kind: 'withdraw'; requestId: string }
  | { kind: 'decide'; requestId: string; confirmed: boolean; explanation: string };

export function ObjectiveCancellation({
  organizationSlug,
  objective,
  review,
  scope,
  disabled = false,
  onSaved,
}: {
  organizationSlug: string;
  objective: Objective;
  review: Review;
  scope: Scope;
  disabled?: boolean;
  onSaved: (review: Review) => Promise<void>;
}) {
  const { t } = useTranslation('objectiveReviews');
  const pending = review.cancellationRequests.find(
    (request) => request.id === objective.pendingCancellationId,
  );
  const canRequest = scope === 'own' && review.canRequestCancellation;
  const decisions = new Map(
    review.cancellationDecisions.map((decision) => [decision.requestId, decision]),
  );
  const previous = review.cancellationRequests.filter((request) => decisions.has(request.id));
  const mutation = useMutation({
    mutationFn: (action: Action) => {
      const expectedVersion = review.version;
      switch (action.kind) {
        case 'request':
          return reviewApi.requestCancellation(organizationSlug, objective.slug, {
            reason: action.reason,
            expectedVersion,
            expectedObjectiveVersion: objective.version,
          });
        case 'withdraw':
          return reviewApi.withdrawCancellation(organizationSlug, objective.slug, {
            requestId: action.requestId,
            expectedVersion,
          });
        case 'decide':
          return reviewApi.decideCancellation(organizationSlug, objective.slug, {
            requestId: action.requestId,
            isConfirmed: action.confirmed,
            explanation: action.explanation,
            expectedVersion,
            expectedAssignmentVersion: review.assignmentVersion,
          });
      }
    },
    onSuccess: onSaved,
    meta: { errorDisplay: 'inline' },
  });
  useUnsavedChanges(mutation.isPending);
  if (!pending && !canRequest && !previous.length) return null;

  const unavailable = disabled || mutation.isPending || review.isRoadmapClosed;
  const last = previous.at(-1);
  const earlier = pending ? previous : previous.slice(0, -1);
  return (
    <section
      aria-label={t(($) => $.cancellation)}
      className="grid gap-4 rounded-xl border border-border p-4"
    >
      <h3 className="m-0 font-semibold">{t(($) => $.cancellation)}</h3>
      <ErrorMessage error={mutation.error} />
      {mutation.isSuccess && (
        <div>
          <SaveStatus state="saved" label={t(($) => $.cancellationRecorded)} />
        </div>
      )}
      {pending ? (
        <>
          <CancellationRecord request={pending} />
          {scope === 'own' && (
            <Button
              variant="outline"
              className="justify-self-start"
              disabled={unavailable}
              onClick={() => mutation.mutate({ kind: 'withdraw', requestId: pending.id })}
            >
              {t(($) => $.withdrawCancellation)}
            </Button>
          )}
          {scope === 'reviewer' && review.canDecide && (
            <CancellationForm
              key={pending.id}
              kind="decide"
              disabled={unavailable}
              onConfirm={(explanation) =>
                mutation.mutate({
                  kind: 'decide',
                  requestId: pending.id,
                  confirmed: true,
                  explanation,
                })
              }
              onDecline={(explanation) =>
                mutation.mutate({
                  kind: 'decide',
                  requestId: pending.id,
                  confirmed: false,
                  explanation,
                })
              }
            />
          )}
        </>
      ) : (
        <>
          {last && <CancellationRecord request={last} decision={decisions.get(last.id)} />}
          {canRequest && (
            <details>
              <summary className="cursor-pointer text-sm font-medium">
                {t(($) => $.requestCancellation)}
              </summary>
              <div className="mt-3 grid gap-3">
                <p className="m-0 text-sm text-muted-foreground">{t(($) => $.cancellationHelp)}</p>
                <CancellationForm
                  kind="request"
                  disabled={unavailable}
                  onConfirm={(reason) => mutation.mutate({ kind: 'request', reason })}
                />
              </div>
            </details>
          )}
        </>
      )}
      {earlier.length > 0 && (
        <details>
          <summary className="cursor-pointer text-sm font-medium">
            {t(($) => $.cancellationHistory)}
          </summary>
          <div className="mt-3 divide-y divide-border">
            {earlier.reverse().map((request) => (
              <div key={request.id} className="py-3">
                <CancellationRecord request={request} decision={decisions.get(request.id)} />
              </div>
            ))}
          </div>
        </details>
      )}
    </section>
  );
}

function CancellationRecord({ request, decision }: { request: Request; decision?: Decision }) {
  const { t } = useTranslation('objectiveReviews');
  const key = {
    Confirmed: 'cancellationOutcomeConfirmed',
    Declined: 'cancellationOutcomeDeclined',
    Withdrawn: 'cancellationOutcomeWithdrawn',
  } as const;
  return (
    <div className="grid gap-2 text-sm">
      <p className="m-0 text-muted-foreground">
        {t(($) => $.cancellationRequestedBy, { name: request.requestedBy.displayName })}
      </p>
      <p className="m-0 whitespace-pre-wrap wrap-break-word">{request.reason}</p>
      {decision && (
        <>
          <p className="m-0 font-medium">
            {t(($) => $[key[decision.outcome]], { name: decision.decidedBy.displayName })}
          </p>
          {decision.explanation && (
            <p className="m-0 whitespace-pre-wrap wrap-break-word">{decision.explanation}</p>
          )}
        </>
      )}
    </div>
  );
}

function CancellationForm({
  disabled,
  onConfirm,
  ...mode
}: {
  disabled: boolean;
  onConfirm: (text: string) => void;
} & ({ kind: 'request' } | { kind: 'decide'; onDecline: (text: string) => void })) {
  const { t } = useTranslation('objectiveReviews');
  const [declineError, setDeclineError] = useState(false);
  const form = useForm({
    defaultValues: { text: '' },
    onSubmit: ({ value }) => onConfirm(value.text.trim()),
  });
  const text = useSelector(form.store, (state) => state.values.text);
  useUnsavedChanges(!!text.trim());

  return (
    <form
      className="grid gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        void form.handleSubmit();
      }}
    >
      <form.Field
        name="text"
        validators={{
          onSubmit: ({ value }) =>
            mode.kind === 'request' && !value.trim() ? t(($) => $.cancellationReason) : undefined,
        }}
      >
        {(field) => (
          <FormTextField
            field={field}
            disabled={disabled}
            maxLength={16000}
            rows={3}
            label={t(($) => (mode.kind === 'request' ? $.cancellationReason : $.cancellationNote))}
          />
        )}
      </form.Field>
      {declineError && !text.trim() && (
        <p role="alert" className="m-0 text-sm text-destructive">
          {t(($) => $.cancellationDeclineNote)}
        </p>
      )}
      <div className="flex flex-wrap gap-2">
        <Button
          type="submit"
          variant={mode.kind === 'request' ? 'outline' : 'destructive'}
          disabled={disabled || (mode.kind === 'request' && !text.trim())}
        >
          {t(($) => (mode.kind === 'request' ? $.sendCancellationRequest : $.confirmCancellation))}
        </Button>
        {mode.kind === 'decide' && (
          <Button
            type="button"
            variant="outline"
            disabled={disabled}
            onClick={() => (text.trim() ? mode.onDecline(text.trim()) : setDeclineError(true))}
          >
            {t(($) => $.declineCancellation)}
          </Button>
        )}
      </div>
    </form>
  );
}
