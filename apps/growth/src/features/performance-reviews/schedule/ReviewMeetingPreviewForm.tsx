import { useState } from 'react';
import { useMutation } from '@tanstack/react-query';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { TextField } from '@umbrine/ui/components/text-field';
import {
  reviewScheduleApi,
  type ReviewMeetingCalendar,
  type ReviewMeetingPreview,
  type ReviewMeetingWindow,
} from './api';

export function ReviewMeetingPreviewForm({
  organizationSlug,
  preview,
  window,
  onSaving,
  onSaved,
}: {
  organizationSlug: string;
  preview: ReviewMeetingPreview;
  window: ReviewMeetingWindow;
  onSaving: (busy: boolean) => void;
  onSaved: (calendar: ReviewMeetingCalendar) => Promise<void>;
}) {
  const { t } = useTranslation('performanceReviews');
  const locale = useLocale();
  const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const [dates, setDates] = useState(() =>
    Object.fromEntries(
      preview.meetings.map((item) => [item.person.personSlug, item.suggestedOn ?? '']),
    ),
  );
  const days = new Set(preview.availableDays.map((day) => day.date));
  const invalid = Object.values(dates).some((day) => day && !days.has(day));
  const unplaced = Object.values(dates).some((day) => !day);
  const save = useMutation({
    mutationFn: () =>
      reviewScheduleApi.saveMeetings(organizationSlug, {
        window,
        meetings: preview.meetings.flatMap((item) => {
          const plannedOn = dates[item.person.personSlug];
          return plannedOn
            ? [
                {
                  personSlug: item.person.personSlug,
                  expectedVersion: item.version,
                  plannedOn,
                },
              ]
            : [];
        }),
      }),
    onMutate: () => onSaving(true),
    onSuccess: onSaved,
    onSettled: () => onSaving(false),
    meta: { errorDisplay: 'inline' },
  });

  return (
    <section
      aria-label={t(($) => $.meetingPreview)}
      className="grid gap-4 border-t border-border pt-4"
    >
      <h2 className="m-0 text-base font-semibold">{t(($) => $.meetingPreview)}</h2>
      {unplaced && (
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $.unplacedMeetings)}</p>
      )}
      <div className="divide-y divide-border rounded-lg border border-border">
        {preview.meetings.map((item) => {
          const slug = item.person.personSlug;
          const plannedOn = dates[slug] ?? '';
          return (
            <div key={slug} className="grid items-center gap-2 p-3 sm:grid-cols-2">
              <div className="min-w-0 wrap-break-word">
                <p className="m-0 text-sm font-semibold">{item.person.name}</p>
                {item.targetOn && (
                  <p className="m-0 text-xs text-muted-foreground">
                    {t(($) => $.planningTargetDate, { date: date.format(new Date(item.targetOn)) })}
                  </p>
                )}
                {item.existingOn && (
                  <p className="m-0 text-xs text-muted-foreground">
                    {t(($) => $.planningExistingDate, {
                      date: date.format(new Date(item.existingOn)),
                    })}
                  </p>
                )}
              </div>
              <TextField
                label={t(($) => $.planningDateFor, { name: item.person.name })}
                labelHidden
                type="date"
                min={window.startsOn}
                max={window.endsOn}
                value={plannedOn}
                error={
                  plannedOn && !days.has(plannedOn) ? t(($) => $.planningWorkingDay) : undefined
                }
                onChange={(value) => setDates((current) => ({ ...current, [slug]: value }))}
                disabled={save.isPending}
              />
            </div>
          );
        })}
      </div>
      <ErrorMessage error={save.error} />
      <Button
        disabled={invalid || !Object.values(dates).some(Boolean) || save.isPending}
        className="justify-self-start"
        onClick={() => save.mutate()}
      >
        {t(($) => $.saveMeetingDates)}
      </Button>
    </section>
  );
}
