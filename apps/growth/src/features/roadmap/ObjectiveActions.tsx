import { CheckCheckIcon, PlayIcon, RotateCcwIcon, XIcon } from 'lucide-react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useQuery } from '@tanstack/react-query';
import { reviewApi } from '../objective-reviews/api';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { Objective } from './api';
import type { ObjectiveAction } from './useObjectiveEditor';
export function ObjectiveActions({
  organizationSlug,
  userId,
  record,
  disabled,
  onAction,
}: {
  organizationSlug: string;
  userId: string;
  record: Objective;
  disabled: boolean;
  onAction: (action: ObjectiveAction) => void;
}) {
  const { t } = useTranslation('roadmap');
  const review = useQuery({
    queryKey: ['growth-own-review', userId, organizationSlug, record.slug],
    queryFn: () => reviewApi.mine(organizationSlug, record.slug),
    meta: { errorDisplay: 'inline' },
  });
  const canCancel =
    !review.isPending &&
    !review.error &&
    !review.data?.agreementDecisions.some((decision) => decision.isAgreed);
  const jointlyCancelled = review.data?.status === 'Cancelled';
  const completed = record.state === 'self-completed' || record.state === 'cancelled';
  if (record.state === 'accepted') return null;
  return (
    <section className="space-y-4">
      <p className="text-sm">{t(($) => $.selfReported)}</p>
      {record.completionDescription && (
        <p className="whitespace-pre-wrap wrap-break-word">{record.completionDescription}</p>
      )}
      {record.cancellationReason && (
        <p className="whitespace-pre-wrap wrap-break-word">{record.cancellationReason}</p>
      )}
      {completed ? (
        !jointlyCancelled && (
          <Button
            disabled={disabled || review.isPending || !!review.error}
            onClick={() => onAction({ kind: 'reopen' })}
          >
            <RotateCcwIcon aria-hidden="true" />
            {t(($) => $.reopen)}
          </Button>
        )
      ) : (
        <>
          {record.state === 'planned' && (
            <Button
              variant="outline"
              disabled={disabled}
              onClick={() => onAction({ kind: 'start' })}
            >
              <PlayIcon aria-hidden="true" />
              {t(($) => $.start)}
            </Button>
          )}
          <DecisionForm
            kind="complete"
            disabled={disabled}
            onSubmit={(description) => onAction({ kind: 'complete', description })}
          />
          {canCancel && (
            <details>
              <summary className="cursor-pointer text-sm">{t(($) => $.cancel)}</summary>
              <div className="mt-4">
                <DecisionForm
                  kind="cancel"
                  disabled={disabled}
                  onSubmit={(reason) => onAction({ kind: 'cancel', reason })}
                />
              </div>
            </details>
          )}
        </>
      )}
    </section>
  );
}
function DecisionForm({
  kind,
  disabled,
  onSubmit,
}: {
  kind: 'complete' | 'cancel';
  disabled: boolean;
  onSubmit: (text: string) => void;
}) {
  const { t } = useTranslation('roadmap');
  const form = useForm({
    defaultValues: { description: '' },
    onSubmit: ({ value }) => {
      if (value.description.trim()) onSubmit(value.description);
    },
  });
  const text = useSelector(form.store, (state) => state.values.description);
  useUnsavedChanges(!!text);
  return (
    <form
      className="grid gap-4 rounded-xl border border-border p-4"
      onSubmit={(event) => {
        event.preventDefault();
        void form.handleSubmit();
      }}
    >
      <form.Field
        name="description"
        validators={{ onSubmit: ({ value }) => (!value.trim() ? t(($) => $.required) : undefined) }}
      >
        {(field) => (
          <FormTextField
            field={field}
            disabled={disabled}
            label={t(($) => (kind === 'complete' ? $.completeDescription : $.cancellationReason))}
            rows={4}
          />
        )}
      </form.Field>
      {kind === 'complete' && <p className="text-sm">{t(($) => $.completionHelp)}</p>}
      <Button
        type="submit"
        className="justify-self-start"
        variant={kind === 'complete' ? 'default' : 'outline'}
        disabled={disabled || !text.trim()}
      >
        {kind === 'complete' ? <CheckCheckIcon aria-hidden="true" /> : <XIcon aria-hidden="true" />}
        {t(($) => (kind === 'complete' ? $.complete : $.cancel))}
      </Button>
    </form>
  );
}
