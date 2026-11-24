import {
  TimeEntryDetails,
  entryStatuses,
  useReviewTimeEntry,
  type TimeEntry,
} from '@umbrine/time-reporting-work';
import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';

export function ReviewTimeEntry({
  organizationSlug,
  entry,
  onClose,
  onReviewed,
}: {
  organizationSlug: string;
  entry: TimeEntry;
  onClose: () => void;
  onReviewed: (action: 'approve' | 'return' | 'record-review') => void;
}) {
  const { t } = useTranslation('timeReporting');
  const [returning, setReturning] = useState(false);
  const review = useReviewTimeEntry(organizationSlug, entry);
  const form = useForm({
    defaultValues: { reason: '' },
    onSubmit: async ({ value }) => {
      try {
        await review.mutateAsync({ reason: value.reason.trim() });
        form.reset();
        onReviewed('return');
      } catch {
        // Keep the reason editable and present the decision failure.
      }
    },
  });
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || review.isPending);

  return (
    <RecordPanel title={t(($) => $.details)} busy={review.isPending} onClose={onClose}>
      <div className="space-y-3">
        <TimeEntryDetails entry={entry} showPerson />
        {entry.reallocation && entry.status === entryStatuses.submitted && (
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $.reallocationReviewerNote)}
          </p>
        )}
        <ErrorMessage error={review.error} />
        {entry.isInClosedMonth ? (
          <p className="m-0 text-sm text-muted-foreground">{t(($) => $.monthClosed)}</p>
        ) : returning ? (
          <form
            className="space-y-3 border-t border-border pt-3"
            onSubmit={(event) => {
              event.preventDefault();
              if (!review.isPending) void form.handleSubmit();
            }}
          >
            <form.Field
              name="reason"
              validators={{
                onSubmit: ({ value }) =>
                  value.trim() ? undefined : t(($) => $.returnReasonRequired),
              }}
            >
              {(field) => (
                <FormTextField
                  field={field}
                  label={t(($) => $.returnReason)}
                  rows={3}
                  maxLength={2000}
                  disabled={review.isPending}
                />
              )}
            </form.Field>
            <div className="flex flex-wrap gap-2">
              <Button type="submit" disabled={review.isPending}>
                {t(($) => $.return)}
              </Button>
              <Button
                type="button"
                variant="outline"
                disabled={review.isPending}
                onClick={() => {
                  review.reset();
                  form.reset();
                  setReturning(false);
                }}
              >
                {t(($) => $.cancel)}
              </Button>
            </div>
          </form>
        ) : (
          <div className="flex flex-wrap gap-2 border-t border-border pt-3">
            {entry.status === entryStatuses.submitted && !entry.reallocation?.projectApproved && (
              <Button
                disabled={review.isPending}
                onClick={() =>
                  review.mutate(
                    {},
                    {
                      onSuccess: (result) =>
                        onReviewed(
                          result.reallocation?.projectApproved ? 'record-review' : 'approve',
                        ),
                    },
                  )
                }
              >
                {t(($) => $.approve)}
              </Button>
            )}
            {(!entry.adjustment || entry.status === entryStatuses.submitted) && (
              <Button
                variant="outline"
                disabled={review.isPending}
                onClick={() => {
                  review.reset();
                  setReturning(true);
                }}
              >
                {t(($) => $.return)}
              </Button>
            )}
          </div>
        )}
      </div>
    </RecordPanel>
  );
}
