import { ContextHelp } from '@umbrine/app-shell/help';
import { useQuery } from '@tanstack/react-query';
import { Link } from '@tanstack/react-router';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Card, CardContent, CardHeader } from '@umbrine/ui/components/card';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { employeeInboxKey, loadInbox } from '../inbox/api';
import { useInboxTaskLabels } from '../inbox/inbox-presentation';
import { inboxTaskKey } from '../inbox/inbox-item';
import { NotificationList } from '../notifications/NotificationList';
import { organizationDate } from '../working-calendar/calendar-dates';
import { useWorkingCalendar } from '../working-calendar/useWorkingCalendar';

const previewSize = 3;

export function HomeView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('employee');
  const { user } = useAccount();
  const locale = useLocale();
  const taskLabels = useInboxTaskLabels();
  const calendar = useWorkingCalendar(organizationSlug);
  const inbox = useQuery({
    queryKey: [...employeeInboxKey(user.id, organizationSlug), 0, previewSize],
    queryFn: () => loadInbox(organizationSlug, 0, previewSize),
    meta: { errorDisplay: 'inline' },
  });
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const displayDate = (day: string) => dates.format(new Date(`${day}T00:00:00Z`));
  const linkStyle = 'text-sm font-medium text-primary underline';

  return (
    <div className="grid max-w-6xl gap-6">
      <div className="flex flex-wrap items-center gap-2">
        <h1 className="m-0">{t(($) => $.home)}</h1>
        <ContextHelp article="employee/personal-work" section="home" label={t(($) => $.home)} />
      </div>
      <div className="grid items-start gap-4 md:grid-cols-2">
        <Card role="region" aria-label={t(($) => $['home.pendingWork'])}>
          <CardHeader className="flex flex-wrap items-center justify-between gap-2">
            <h2 className="m-0 text-base font-semibold">{t(($) => $['home.pendingWork'])}</h2>
            <Link
              className={linkStyle}
              to="/organizations/$organizationSlug/inbox"
              params={{ organizationSlug }}
            >
              {t(($) => $['home.openInbox'])}
            </Link>
          </CardHeader>
          <CardContent>
            <QueryContent state={inbox} loading={t(($) => $['home.loadingWork'])}>
              {({ items, totalCount }) =>
                items.length === 0 ? (
                  <p className="m-0 text-muted-foreground">{t(($) => $['home.emptyWork'])}</p>
                ) : (
                  <>
                    <p className="mt-0 text-muted-foreground">
                      {t(($) => $['home.pendingCount'], { count: Number(totalCount) })}
                    </p>
                    <ul className="m-0 grid list-none gap-3 p-0">
                      {items.map((item) => {
                        const label = taskLabels(item);
                        return (
                          <li
                            className="min-w-0 border-t border-border pt-2"
                            key={inboxTaskKey(item)}
                          >
                            <p className="m-0 wrap-break-word font-medium">{label.title}</p>
                            <p className="m-0 text-muted-foreground">{label.action}</p>
                            {item.kind === 'checklist' && (
                              <time
                                className="text-muted-foreground"
                                dateTime={item.checklist.dueOn}
                              >
                                {t(($) => $.onboardingDue, {
                                  date: displayDate(item.checklist.dueOn),
                                })}
                              </time>
                            )}
                            {label.dates && (
                              <p className="m-0 text-muted-foreground">{label.dates}</p>
                            )}
                          </li>
                        );
                      })}
                    </ul>
                  </>
                )
              }
            </QueryContent>
          </CardContent>
        </Card>
        <Card role="region" aria-label={t(($) => $['home.upcomingHolidays'])}>
          <CardHeader className="flex flex-wrap items-center justify-between gap-2">
            <h2 className="m-0 text-base font-semibold">{t(($) => $['home.upcomingHolidays'])}</h2>
            <Link
              className={linkStyle}
              to="/organizations/$organizationSlug/handbook/calendar"
              params={{ organizationSlug }}
            >
              {t(($) => $['handbook.calendar.title'])}
            </Link>
          </CardHeader>
          <CardContent>
            <QueryContent state={calendar} loading={t(($) => $['handbook.calendar.loading'])}>
              {({ timeZoneId, holidays }) => {
                const today = organizationDate(timeZoneId);
                const upcoming = holidays
                  .map((holiday) => ({
                    ...holiday,
                    displayedOn: holiday.observedOn ?? holiday.date,
                  }))
                  .filter((holiday) => holiday.displayedOn >= today)
                  .sort((first, second) => first.displayedOn.localeCompare(second.displayedOn))
                  .slice(0, previewSize);
                return upcoming.length === 0 ? (
                  <p className="m-0 text-muted-foreground">{t(($) => $['home.emptyCalendar'])}</p>
                ) : (
                  <ul className="m-0 grid list-none gap-3 p-0">
                    {upcoming.map((holiday) => (
                      <li
                        className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1"
                        key={holiday.date}
                      >
                        <span className="font-medium">
                          {holiday.name ?? t(($) => $['handbook.calendar.holiday'])}
                          {holiday.observedOn && (
                            <span className="block text-xs font-normal text-muted-foreground">
                              {t(($) => $['handbook.calendar.observedHoliday'])}
                            </span>
                          )}
                        </span>
                        <time className="text-muted-foreground" dateTime={holiday.displayedOn}>
                          {displayDate(holiday.displayedOn)}
                        </time>
                      </li>
                    ))}
                  </ul>
                );
              }}
            </QueryContent>
          </CardContent>
        </Card>
      </div>
      <section aria-label={t(($) => $['home.recentUpdates'])} className="grid gap-3">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h2 className="m-0 text-base font-semibold">{t(($) => $['home.recentUpdates'])}</h2>
          <Link
            className={linkStyle}
            to="/organizations/$organizationSlug/notifications"
            params={{ organizationSlug }}
          >
            {t(($) => $['home.openNotifications'])}
          </Link>
        </div>
        <NotificationList organizationSlug={organizationSlug} previewSize={previewSize} />
      </section>
    </div>
  );
}
