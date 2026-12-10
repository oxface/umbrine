import { useState } from 'react';
import { Link, useNavigate } from '@tanstack/react-router';
import { useForm, useSelector } from '@tanstack/react-form';
import { useMutation, useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FormTextField } from '@umbrine/ui/components/form-text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { CadenceAssignmentField } from './CadenceAssignmentField';
import {
  reviewScheduleApi,
  reviewScheduleKeys,
  type SaveFirstTarget,
  type ScheduleEntry,
} from './api';

export function ScheduledReviewPanel({
  organizationSlug,
  personSlug,
  schedulingEnabled,
  onClose,
  onChanged,
}: {
  organizationSlug: string;
  personSlug: string;
  schedulingEnabled: boolean;
  onClose: () => void;
  onChanged: (item?: ScheduleEntry) => Promise<void>;
}) {
  const { user } = useAccount();
  const { t } = useTranslation('performanceReviews');
  const query = useQuery({
    queryKey: reviewScheduleKeys.person(user.id, organizationSlug, personSlug),
    queryFn: () => reviewScheduleApi.person(organizationSlug, personSlug),
    meta: { errorDisplay: 'inline' },
  });
  const [busy, setBusy] = useState(false);

  return (
    <RecordPanel
      title={query.data?.person.name ?? t(($) => $.reviewSchedule)}
      description={t(($) => $.personSchedule)}
      onClose={onClose}
      busy={busy}
    >
      <QueryContent state={query} loading={t(($) => $.scheduleLoading)}>
        {(entry) => (
          <ScheduledReview
            organizationSlug={organizationSlug}
            entry={entry}
            schedulingEnabled={schedulingEnabled}
            onBusy={setBusy}
            onChanged={onChanged}
          />
        )}
      </QueryContent>
    </RecordPanel>
  );
}

function ScheduledReview({
  organizationSlug,
  entry,
  schedulingEnabled,
  onBusy,
  onChanged,
}: {
  organizationSlug: string;
  entry: ScheduleEntry;
  schedulingEnabled: boolean;
  onBusy: (busy: boolean) => void;
  onChanged: (item?: ScheduleEntry) => Promise<void>;
}) {
  const { t } = useTranslation('performanceReviews');
  const locale = useLocale();
  const navigate = useNavigate();
  const personSlug = entry.person.personSlug;
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const formatDate = (date: string | null) => (date ? dates.format(new Date(date)) : '—');
  const [saved, setSaved] = useState(false);
  const prepare = useMutation({
    mutationFn: () => reviewScheduleApi.prepare(organizationSlug, personSlug),
    onMutate: () => onBusy(true),
    onSuccess: async (reviewId) => {
      await onChanged();
      await navigate({
        to: '/organizations/$organizationSlug/performance-reviews/$reviewId',
        params: { organizationSlug, reviewId },
      });
    },
    onSettled: () => onBusy(false),
    meta: { errorDisplay: 'inline' },
  });
  const saveTarget = useMutation({
    mutationFn: (target: SaveFirstTarget) =>
      reviewScheduleApi.saveTarget(organizationSlug, personSlug, target),
    onMutate: () => {
      onBusy(true);
      setSaved(false);
    },
    onSettled: () => onBusy(false),
    meta: { errorDisplay: 'inline' },
  });
  const [expectedVersion, setExpectedVersion] = useState(entry.firstTargetVersion);
  const form = useForm({
    defaultValues: { targetOn: entry.firstTargetOn ?? '' },
    onSubmit: async ({ value }) => {
      let result;
      try {
        result = await saveTarget.mutateAsync({
          targetOn: value.targetOn || null,
          expectedVersion,
        });
      } catch {
        return;
      }
      form.reset({ targetOn: result.firstTargetOn ?? '' });
      setExpectedVersion(result.firstTargetVersion);
      await onChanged(result);
      setSaved(true);
    },
  });
  const dirty = useSelector(form.store, (state) => state.isDirty);
  const busy = prepare.isPending || saveTarget.isPending;
  useUnsavedChanges(dirty);
  const lastReview = entry.lastClosedOn
    ? formatDate(entry.lastClosedOn)
    : t(($) => $.noApprovedReview);
  const scheduleDates = entry.cadenceEnabled
    ? [
        [t(($) => $.prepareOn), formatDate(entry.prepareOn)],
        [t(($) => $.reviewTargetOn), formatDate(entry.targetOn)],
      ]
    : [];
  const meeting = entry.plannedMeetingOn
    ? [[t(($) => $.plannedMeeting), formatDate(entry.plannedMeetingOn)]]
    : [];
  const details = [[t(($) => $.lastClosedOn), lastReview], ...scheduleDates, ...meeting];

  return (
    <div className="grid gap-5">
      {(schedulingEnabled || entry.reviewId) && (
        <Badge variant={entry.status === 'Overdue' ? 'destructive' : 'secondary'}>
          {t(($) => $[entry.status])}
        </Badge>
      )}
      <dl className="m-0 grid gap-3 sm:grid-cols-3">
        {details.map(([label, value]) => (
          <div key={label}>
            <dt className="text-sm text-muted-foreground">{label}</dt>
            <dd className="m-0 mt-1 font-medium">{value}</dd>
          </div>
        ))}
      </dl>
      {entry.careerLevel && (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $.cadenceCareerLevel, { level: entry.careerLevel })}
        </p>
      )}
      {schedulingEnabled && (entry.needsCadenceAssignment || entry.selectedCadenceAssignmentId) && (
        <CadenceAssignmentField
          organizationSlug={organizationSlug}
          entry={entry}
          onBusy={onBusy}
          onChanged={onChanged}
        />
      )}
      {entry.cadenceEnabled && entry.lastClosedOn === null && (
        <form
          className="grid gap-3 border-t border-border pt-4"
          onSubmit={(event) => {
            event.preventDefault();
            void form.handleSubmit();
          }}
        >
          <form.Field name="targetOn">
            {(field) => (
              <FormTextField
                field={field}
                type="date"
                label={t(($) => $.firstReviewTarget)}
                description={t(($) => $.firstReviewTargetHelp)}
                disabled={busy}
              />
            )}
          </form.Field>
          <ErrorMessage error={saveTarget.error} />
          <div className="flex flex-wrap items-center gap-3">
            <Button type="submit" variant="outline" disabled={busy || !dirty}>
              {t(($) => $.saveFirstReviewTarget)}
            </Button>
            {saved && !dirty && (
              <SaveStatus state="saved" label={t(($) => $.firstReviewTargetSaved)} />
            )}
          </div>
        </form>
      )}
      <ErrorMessage error={prepare.error} />
      {entry.reviewId ? (
        <Link
          className={buttonVariants({ className: 'justify-self-start' })}
          to="/organizations/$organizationSlug/performance-reviews/$reviewId"
          params={{ organizationSlug, reviewId: entry.reviewId }}
        >
          {t(($) => $[entry.status === 'InReview' ? 'openScheduledReview' : 'openRequestedReview'])}
        </Link>
      ) : entry.targetOn || entry.plannedMeetingOn ? (
        <Button
          className="justify-self-start"
          disabled={busy || dirty}
          onClick={() => prepare.mutate()}
        >
          {t(($) => $.prepareRequestedReview)}
        </Button>
      ) : null}
    </div>
  );
}
