import { useForm, useSelector } from '@tanstack/react-form';
import { useId, useState } from 'react';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import type { HandbookPageDraft } from './api';
import { publicationState } from './presentation';
import { useHandbookReviewPublishers, type useHandbookDraft } from './useHandbookAuthoring';

type Review = NonNullable<HandbookPageDraft['review']>;
type ReviewAction = {
  kind: 'request' | 'return';
  version: HandbookPageDraft['version'];
  reviewId: string | null;
  reviewState: Review['state'] | null;
};

const reviewLabels = {
  AwaitingReview: 'reviewAwaiting',
  Returned: 'reviewReturned',
  Superseded: 'reviewSuperseded',
  Published: 'reviewPublished',
} as const;

export function HandbookReviewControls({
  organizationSlug,
  page,
  canManageDrafts,
  canPublish,
  disabled,
  requestReview,
  returnReview,
}: {
  organizationSlug: string;
  page: HandbookPageDraft;
  canManageDrafts: boolean;
  canPublish: boolean;
  disabled: boolean;
} & Pick<ReturnType<typeof useHandbookDraft>, 'requestReview' | 'returnReview'>) {
  const { t } = useTranslation('handbook');
  const { t: common } = useTranslation('common');
  const { user } = useAccount();
  const headingId = useId();
  const [action, setAction] = useState<ReviewAction>();
  const review = page.review;
  const reviewLabel = review?.state ? reviewLabels[review.state] : undefined;
  const publishedBy =
    review?.state === 'Published' && review.resolvedByName && review.resolvedByUserId
      ? review.resolvedByName === review.reviewerName &&
        review.resolvedByUserId !== review.reviewerUserId
        ? t(($) => $.reviewPublisherWithAccount, {
            name: review.resolvedByName,
            account: review.resolvedByUserId,
          })
        : review.resolvedByName
      : null;
  const canRequest = canManageDrafts && publicationState(page) !== 'published';
  const canReturn =
    canPublish && review?.state === 'AwaitingReview' && review.reviewerUserId === user.id;
  const candidates = useHandbookReviewPublishers(
    organizationSlug,
    action?.kind === 'request' && canRequest,
  );
  const publisherCounts = new Map<string, number>();
  for (const member of candidates.data ?? []) {
    publisherCounts.set(member.displayName, (publisherCounts.get(member.displayName) ?? 0) + 1);
  }
  const stale =
    action &&
    (String(page.version) !== String(action.version) ||
      (review?.id ?? null) !== action.reviewId ||
      (review?.state ?? null) !== action.reviewState);
  const form = useForm({
    defaultValues: { publisher: '', reason: '' },
    onSubmit: async ({ value }) => {
      if (!action || disabled || stale) return;
      try {
        if (action.kind === 'request' && canRequest && value.publisher) {
          await requestReview.mutateAsync({
            reviewerUserId: value.publisher,
            expectedVersion: action.version,
            expectedReviewId: action.reviewId,
            expectedReviewState: action.reviewState,
          });
        } else if (action.kind === 'return' && canReturn && action.reviewId) {
          await returnReview.mutateAsync({
            reviewId: action.reviewId,
            expectedVersion: action.version,
            reason: value.reason,
          });
        } else {
          return;
        }
        setAction(undefined);
        form.reset();
      } catch {
        // Retain the editor's selection or reason until they choose what to do.
      }
    },
  });
  const { publisher, reason } = useSelector(form.store, (state) => state.values);
  useUnsavedChanges(action?.kind === 'return' && Boolean(reason.trim()));

  function open(kind: ReviewAction['kind']) {
    requestReview.reset();
    returnReview.reset();
    form.reset();
    setAction({
      kind,
      version: page.version,
      reviewId: review?.id ?? null,
      reviewState: review?.state ?? null,
    });
  }

  if (!review && !canRequest) return null;

  return (
    <section aria-labelledby={headingId} className="mt-5 grid gap-3 border-t border-border pt-4">
      <div className="flex flex-wrap items-center gap-3">
        <h2 id={headingId} className="m-0 text-base font-semibold">
          {t(($) => $.draftReview)}
        </h2>
        {reviewLabel && <Badge variant="secondary">{t(($) => $[reviewLabel])}</Badge>}
      </div>
      {review && (
        <div className="grid gap-1 text-sm text-muted-foreground">
          <p className="m-0">
            {t(($) => $.reviewAssignment, {
              author: review.requestedByName,
              revision: String(review.draftVersion),
              publisher: review.reviewerName,
            })}
          </p>
          {publishedBy && review.publishedVersion != null && (
            <p className="m-0" role="status">
              {t(($) => $.reviewPublication, {
                publisher: publishedBy,
                revision: String(review.draftVersion),
                publishedVersion: String(review.publishedVersion),
              })}
            </p>
          )}
          {review.reason && (
            <div>
              <p className="m-0 font-medium">{t(($) => $.reviewReturnReason)}</p>
              <p className="m-0 whitespace-pre-wrap wrap-break-word">{review.reason}</p>
            </div>
          )}
        </div>
      )}
      {!action && (
        <div className="flex flex-wrap gap-2">
          {canRequest && (
            <Button
              type="button"
              variant="outline"
              disabled={disabled}
              onClick={() => open('request')}
            >
              {t(($) => $[review?.state === 'AwaitingReview' ? 'changeReviewer' : 'requestReview'])}
            </Button>
          )}
          {canReturn && (
            <Button
              type="button"
              variant="outline"
              disabled={disabled}
              onClick={() => open('return')}
            >
              {t(($) => $.returnForChanges)}
            </Button>
          )}
        </div>
      )}
      {action && (
        <form
          className="grid max-w-lg gap-3"
          onSubmit={(event) => {
            event.preventDefault();
            void form.handleSubmit();
          }}
        >
          {action.kind === 'request' && canRequest && (
            <QueryContent state={candidates} loading={t(($) => $.loadingReviewPublishers)}>
              {(available) =>
                available.length ? (
                  <form.Field name="publisher">
                    {(field) => (
                      <FieldSelect
                        label={t(($) => $.reviewPublisher)}
                        options={available.map((member) => ({
                          value: member.userId,
                          label:
                            (publisherCounts.get(member.displayName) ?? 0) > 1
                              ? t(($) => $.reviewPublisherWithAccount, {
                                  name: [member.displayName, ...member.roleNames].join(' · '),
                                  account: member.userId,
                                })
                              : member.displayName,
                        }))}
                        value={field.state.value}
                        onChange={field.handleChange}
                        disabled={disabled || Boolean(stale)}
                      />
                    )}
                  </form.Field>
                ) : (
                  <p className="m-0 text-sm text-muted-foreground">
                    {t(($) => $.noReviewPublishers)}
                  </p>
                )
              }
            </QueryContent>
          )}
          {action.kind === 'return' && canReturn && (
            <form.Field
              name="reason"
              validators={{
                onSubmit: ({ value }) =>
                  value.trim() ? undefined : t(($) => $.reviewReturnReasonRequired),
              }}
            >
              {(field) => (
                <FormTextField
                  field={field}
                  label={t(($) => $.reviewReturnReason)}
                  maxLength={2000}
                  rows={3}
                  disabled={disabled || Boolean(stale)}
                />
              )}
            </form.Field>
          )}
          {stale && (
            <p role="alert" className="m-0 text-sm text-destructive">
              {t(($) => $.reviewActionStale)}
            </p>
          )}
          <ErrorMessage error={requestReview.error ?? returnReview.error} />
          <div className="flex flex-wrap gap-2">
            <Button
              type="submit"
              disabled={
                disabled ||
                Boolean(stale) ||
                (action.kind === 'request'
                  ? !canRequest || !candidates.data?.some((member) => member.userId === publisher)
                  : !canReturn || !reason.trim())
              }
            >
              {t(($) => $[action.kind === 'request' ? 'sendReviewRequest' : 'returnForChanges'])}
            </Button>
            <Button
              type="button"
              variant="outline"
              disabled={requestReview.isPending || returnReview.isPending}
              onClick={() => {
                setAction(undefined);
                form.reset();
                requestReview.reset();
                returnReview.reset();
              }}
            >
              {common(($) => $['actions.cancel'])}
            </Button>
          </div>
        </form>
      )}
    </section>
  );
}
