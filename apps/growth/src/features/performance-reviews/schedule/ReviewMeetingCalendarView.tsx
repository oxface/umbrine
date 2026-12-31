import { useQuery } from '@tanstack/react-query';
import { ChevronLeftIcon, ChevronRightIcon } from 'lucide-react';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { reviewScheduleApi, reviewScheduleKeys, type ReviewMeetingCalendar } from './api';

export function ReviewMeetingCalendarView({
  organizationSlug,
  month,
  onMonth,
}: {
  organizationSlug: string;
  month?: string;
  onMonth: (month: string) => void;
}) {
  const { user } = useAccount();
  const { t } = useTranslation('performanceReviews');
  const query = useQuery({
    queryKey: reviewScheduleKeys.calendar(user.id, organizationSlug, month),
    queryFn: () => reviewScheduleApi.calendar(organizationSlug, month),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <QueryContent state={query} loading={t(($) => $.scheduleLoading)}>
      {(calendar) => <MeetingMonth calendar={calendar} onMonth={onMonth} />}
    </QueryContent>
  );
}

function MeetingMonth({
  calendar,
  onMonth,
}: {
  calendar: ReviewMeetingCalendar;
  onMonth: (month: string) => void;
}) {
  const { t } = useTranslation('performanceReviews');
  const locale = useLocale();
  const start = new Date(calendar.month);
  const offset = (start.getUTCDay() + 6) % 7;
  const year = start.getUTCFullYear();
  const month = start.getUTCMonth();
  const move = (delta: number) => {
    const next = new Date(start);
    next.setUTCMonth(month + delta);
    onMonth(next.toISOString().slice(0, 10));
  };
  const end = new Date(start);
  end.setUTCMonth(month + 1, 0);
  const dates = Array.from({ length: end.getUTCDate() }, (_, index) => {
    const date = new Date(start);
    date.setUTCDate(index + 1);
    return date;
  });
  const trailing = (7 - ((offset + dates.length) % 7)) % 7;
  const formatMonth = new Intl.DateTimeFormat(locale, {
    month: 'long',
    year: 'numeric',
    timeZone: 'UTC',
  });
  const formatDay = new Intl.DateTimeFormat(locale, {
    day: 'numeric',
    month: 'short',
    timeZone: 'UTC',
  });
  const weekday = new Intl.DateTimeFormat(locale, { weekday: 'short', timeZone: 'UTC' });
  const byDay = new Map<string, ReviewMeetingCalendar['meetings']>();
  for (const meeting of calendar.meetings) {
    const existing = byDay.get(meeting.plannedOn);
    if (existing) existing.push(meeting);
    else byDay.set(meeting.plannedOn, [meeting]);
  }
  const label = t(($) => $.reviewMeetingCalendar);

  return (
    <section className="grid gap-3" aria-label={label}>
      <CollectionToolbar>
        <Button
          variant="outline"
          size="icon-lg"
          disabled={year === 1 && month === 0}
          aria-label={t(($) => $.previousCalendarMonth)}
          onClick={() => move(-1)}
        >
          <ChevronLeftIcon aria-hidden="true" />
        </Button>
        <h2 className="m-0 text-base font-semibold">{formatMonth.format(start)}</h2>
        <Button
          variant="outline"
          size="icon-lg"
          disabled={year === 9999 && month === 11}
          aria-label={t(($) => $.nextCalendarMonth)}
          onClick={() => move(1)}
        >
          <ChevronRightIcon aria-hidden="true" />
        </Button>
      </CollectionToolbar>
      {!calendar.meetings.length && (
        <p className="m-0 text-sm text-muted-foreground">{t(($) => $.noPlannedMeetings)}</p>
      )}
      <div className="hidden overflow-hidden rounded-lg border border-border sm:block">
        <div className="grid grid-cols-7 bg-muted text-center text-xs text-muted-foreground">
          {Array.from({ length: 7 }, (_, index) => {
            const day = new Date(Date.UTC(2026, 0, 5 + index));
            const name = weekday.format(day);
            return (
              <div key={name} className="p-2">
                {name}
              </div>
            );
          })}
        </div>
        <div className="grid grid-cols-7 gap-px bg-border">
          {Array.from({ length: offset }, (_, index) => (
            <div key={`empty-${index}`} className="bg-muted" />
          ))}
          {dates.map((date) => {
            const key = date.toISOString().slice(0, 10);
            const meetings = byDay.get(key) ?? [];
            return (
              <div key={key} className="min-h-20 min-w-0 space-y-1 bg-card p-2">
                <time dateTime={key} className="text-xs text-muted-foreground">
                  {date.getUTCDate()}
                </time>
                {meetings.map((item) => (
                  <div
                    key={item.person.personId}
                    className="rounded-md bg-accent px-2 py-1 text-xs wrap-break-word"
                  >
                    {item.person.name}
                  </div>
                ))}
              </div>
            );
          })}
          {Array.from({ length: trailing }, (_, index) => (
            <div key={`trailing-${index}`} className="bg-muted" />
          ))}
        </div>
      </div>
      <ul className="m-0 grid list-none gap-2 p-0 sm:hidden">
        {[...byDay].map(([day, meetings]) => (
          <li key={day} className="rounded-lg border border-border p-3">
            <time dateTime={day} className="text-sm font-semibold">
              {formatDay.format(new Date(day))}
            </time>
            {meetings.map((item) => (
              <p key={item.person.personId} className="m-0 mt-1 text-sm">
                {item.person.name}
              </p>
            ))}
          </li>
        ))}
      </ul>
    </section>
  );
}
