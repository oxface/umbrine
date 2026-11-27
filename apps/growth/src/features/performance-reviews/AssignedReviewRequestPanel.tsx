import { useState } from 'react';
import { Link, useNavigate } from '@tanstack/react-router';
import { useMutation } from '@tanstack/react-query';
import { useForm, useSelector } from '@tanstack/react-form';
import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { assignedReviewRequestsApi, type ReviewRequest } from './requests-api';

export function AssignedReviewRequestPanel({
  organizationSlug,
  request,
  onClose,
  onPrepared,
  onDeclined,
}: {
  organizationSlug: string;
  request: ReviewRequest;
  onClose: () => void;
  onPrepared: () => Promise<void>;
  onDeclined: () => Promise<void>;
}) {
  const { t } = useTranslation('performanceReviews');
  const locale = useLocale();
  const navigate = useNavigate();
  const [declining, setDeclining] = useState(false);
  const prepare = useMutation({
    mutationFn: () => assignedReviewRequestsApi.prepare(organizationSlug, request.id),
    onSuccess: async (reviewId) => {
      await onPrepared();
      await navigate({
        to: '/organizations/$organizationSlug/performance-reviews/$reviewId',
        params: { organizationSlug, reviewId },
      });
    },
    meta: { errorDisplay: 'inline' },
  });
  const decline = useMutation({
    mutationFn: (reason: string) =>
      assignedReviewRequestsApi.decline(organizationSlug, request.id, reason.trim()),
    onSuccess: onDeclined,
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: { reason: '' },
    onSubmit: ({ value }) => decline.mutateAsync(value.reason).catch(() => undefined),
  });
  const reason = useSelector(form.store, (state) => state.values.reason);
  useUnsavedChanges(declining && !!reason && !decline.isSuccess);
  const busy = prepare.isPending || decline.isPending;

  return (
    <RecordPanel
      title={request.employeeName}
      description={formatDateTime(request.requestedAt, undefined, locale)}
      busy={busy}
      onClose={onClose}
    >
      <Badge variant="secondary">{t(($) => $[request.status])}</Badge>
      <div>
        <h2 className="m-0 text-sm font-semibold">{t(($) => $.requestNote)}</h2>
        <p className="mt-1 mb-0 whitespace-pre-wrap wrap-break-word">
          {request.note || t(($) => $.noRequestNote)}
        </p>
      </div>
      {request.decisionReason && (
        <div>
          <h2 className="m-0 text-sm font-semibold">{t(($) => $.declineReason)}</h2>
          <p className="mt-1 mb-0 whitespace-pre-wrap wrap-break-word">{request.decisionReason}</p>
        </div>
      )}
      <ErrorMessage error={prepare.error} />
      {request.reviewId && (
        <Button
          nativeButton={false}
          render={
            <Link
              to="/organizations/$organizationSlug/performance-reviews/$reviewId"
              params={{ organizationSlug, reviewId: request.reviewId }}
            />
          }
        >
          {t(($) => $.openRequestedReview)}
        </Button>
      )}
      {request.status === 'AwaitingHr' &&
        (declining ? (
          <form
            className="grid gap-4"
            onSubmit={(event) => {
              event.preventDefault();
              void form.handleSubmit();
            }}
          >
            <form.Field name="reason">
              {(field) => (
                <FormTextField
                  field={field}
                  rows={5}
                  label={t(($) => $.declineReason)}
                  description={t(($) => $.declineRequestHelp)}
                  maxLength={2000}
                  disabled={busy}
                />
              )}
            </form.Field>
            <ErrorMessage error={decline.error} />
            <div className="flex flex-wrap gap-2">
              <Button type="submit" disabled={!reason.trim() || busy}>
                {t(($) => $.declineRequest)}
              </Button>
              <Button
                type="button"
                variant="outline"
                disabled={busy}
                onClick={() => {
                  form.reset();
                  decline.reset();
                  setDeclining(false);
                }}
              >
                {t(($) => $.backToRequest)}
              </Button>
            </div>
          </form>
        ) : (
          <div className="flex flex-wrap gap-2">
            <Button disabled={busy} onClick={() => prepare.mutate()}>
              {t(($) => $.prepareRequestedReview)}
            </Button>
            <Button variant="outline" disabled={busy} onClick={() => setDeclining(true)}>
              {t(($) => $.declineRequest)}
            </Button>
          </div>
        ))}
    </RecordPanel>
  );
}
