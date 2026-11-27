import { useState } from 'react';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { ReviewMeetingPreviewForm } from './ReviewMeetingPreviewForm';
import {
  reviewScheduleApi,
  type ReviewMeetingCalendar,
  type ReviewMeetingPreview,
  type ReviewMeetingWindow,
} from './api';

export function ReviewMeetingPlanner({
  organizationSlug,
  personSlugs,
  onClose,
  onPlanned,
}: {
  organizationSlug: string;
  personSlugs: string[];
  onClose: () => void;
  onPlanned: (calendar: ReviewMeetingCalendar) => void | Promise<void>;
}) {
  const { user } = useAccount();
  const { t } = useTranslation('performanceReviews');
  const [busy, setBusy] = useState(false);
  const calendar = useQuery({
    queryKey: ['performance-review-schedule', user.id, organizationSlug, 'calendar', undefined],
    queryFn: () => reviewScheduleApi.calendar(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <RecordPanel
      title={t(($) => $.planReviews)}
      description={t(($) => $.reviewPlanningHelp)}
      onClose={onClose}
      busy={busy}
    >
      <QueryContent state={calendar} loading={t(($) => $.scheduleLoading)}>
        {(data) => (
          <PlanningForm
            organizationSlug={organizationSlug}
            personSlugs={personSlugs}
            today={data.today}
            setBusy={setBusy}
            onPlanned={onPlanned}
          />
        )}
      </QueryContent>
    </RecordPanel>
  );
}

function PlanningForm({
  organizationSlug,
  personSlugs,
  today,
  setBusy,
  onPlanned,
}: {
  organizationSlug: string;
  personSlugs: string[];
  today: string;
  setBusy: (busy: boolean) => void;
  onPlanned: (calendar: ReviewMeetingCalendar) => void | Promise<void>;
}) {
  const { t } = useTranslation('performanceReviews');
  const [preview, setPreview] = useState<{
    result: ReviewMeetingPreview;
    window: ReviewMeetingWindow;
  }>();
  const previewMutation = useMutation({
    mutationFn: (window: ReviewMeetingWindow) =>
      reviewScheduleApi.previewMeetings(organizationSlug, { personSlugs, window }),
    onMutate: () => setBusy(true),
    onSuccess: (result, window) => setPreview({ result, window }),
    onSettled: () => setBusy(false),
    meta: { errorDisplay: 'inline' },
  });
  const form = useForm({
    defaultValues: { startsOn: today, endsOn: '', capacity: '2' },
    onSubmit: ({ value }) =>
      previewMutation
        .mutateAsync({
          startsOn: value.startsOn,
          endsOn: value.endsOn,
          dailyCapacity: Number(value.capacity),
        })
        .catch(() => undefined),
  });
  const { values, isDirty } = useSelector(form.store, (state) => ({
    values: state.values,
    isDirty: state.isDirty,
  }));
  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);
  const ready =
    !!values.startsOn &&
    !!values.endsOn &&
    values.startsOn >= today &&
    values.endsOn >= values.startsOn &&
    Number.isInteger(Number(values.capacity)) &&
    Number(values.capacity) >= 1 &&
    Number(values.capacity) <= 50;
  const windowStillMatches =
    preview?.window.startsOn === values.startsOn &&
    preview.window.endsOn === values.endsOn &&
    Number(preview.window.dailyCapacity) === Number(values.capacity);
  const busy = previewMutation.isPending || saving;
  useUnsavedChanges(!saved && (isDirty || !!preview));

  return (
    <div className="grid gap-6">
      <form
        className="grid gap-3"
        onSubmit={(event) => {
          event.preventDefault();
          void form.handleSubmit();
        }}
      >
        <div className="grid gap-3 sm:grid-cols-3">
          <form.Field name="startsOn">
            {(field) => (
              <FormTextField
                field={field}
                type="date"
                min={today}
                label={t(($) => $.planningStartsOn)}
                disabled={busy}
              />
            )}
          </form.Field>
          <form.Field name="endsOn">
            {(field) => (
              <FormTextField
                field={field}
                type="date"
                min={values.startsOn}
                label={t(($) => $.planningEndsOn)}
                disabled={busy}
              />
            )}
          </form.Field>
          <form.Field name="capacity">
            {(field) => (
              <FormTextField
                field={field}
                type="number"
                min="1"
                max="50"
                step="1"
                label={t(($) => $.planningDailyCapacity)}
                disabled={busy}
              />
            )}
          </form.Field>
        </div>
        <ErrorMessage error={previewMutation.error} />
        <Button
          type="submit"
          variant="outline"
          className="justify-self-start"
          disabled={!ready || busy}
        >
          {t(($) => $.previewMeetingDates)}
        </Button>
      </form>
      {preview && windowStillMatches && (
        <ReviewMeetingPreviewForm
          key={previewMutation.submittedAt}
          organizationSlug={organizationSlug}
          preview={preview.result}
          window={preview.window}
          onSaving={(pending) => {
            setSaving(pending);
            setBusy(pending);
          }}
          onSaved={async (calendar) => {
            setSaved(true);
            await onPlanned(calendar);
          }}
        />
      )}
    </div>
  );
}
