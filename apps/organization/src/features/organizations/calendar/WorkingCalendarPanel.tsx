import { useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Card, CardContent, CardDescription, CardHeader } from '@umbrine/ui/components/card';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useOrganizationStructure } from '../structure/useOrganizationStructure';
import { CalendarHolidays } from './CalendarHolidays';
import { WorkingCalendarEditor } from './WorkingCalendarEditor';
import { weekdayLabel, weekdays } from './calendar-dates';
import { useWorkingCalendar } from './working-calendar-query';

export function WorkingCalendarPanel({
  organizationSlug,
  canAdminister,
}: {
  organizationSlug: string;
  canAdminister: boolean;
}) {
  const { t } = useTranslation('organization');
  const locale = useLocale();
  const { calendar, save, reload } = useWorkingCalendar(organizationSlug, canAdminister);
  const record = calendar.data;

  return (
    <Card>
      <CardHeader>
        <h2 className="m-0 text-base font-semibold">{t(($) => $['workingCalendar.title'])}</h2>
        <CardDescription>{t(($) => $['workingCalendar.description'])}</CardDescription>
      </CardHeader>
      <CardContent>
        {calendar.isPending && <p role="status">{t(($) => $['workingCalendar.loading'])}</p>}
        {!record && <ErrorMessage error={calendar.error} />}
        {record &&
          (canAdminister ? (
            <CalendarConfiguration
              organizationSlug={organizationSlug}
              calendar={record}
              save={save}
              reload={reload}
            />
          ) : (
            <div className="grid gap-6 lg:grid-cols-2">
              <dl className="m-0 space-y-4">
                <div className="space-y-1">
                  <dt className="font-semibold">{t(($) => $['workingCalendar.timeZone'])}</dt>
                  <dd className="m-0">{record.timeZoneId}</dd>
                </div>
                <div className="space-y-2">
                  <dt className="font-semibold">{t(($) => $['workingCalendar.workingDays'])}</dt>
                  <dd className="m-0 flex flex-wrap gap-2">
                    {weekdays
                      .filter((day) => record.workingDays.includes(day))
                      .map((day) => (
                        <Badge key={day} variant="secondary">
                          {weekdayLabel(locale, day)}
                        </Badge>
                      ))}
                  </dd>
                </div>
              </dl>
              <CalendarHolidays holidays={record.holidays} workingDays={record.workingDays} />
            </div>
          ))}
      </CardContent>
    </Card>
  );
}

function CalendarConfiguration({
  organizationSlug,
  ...editor
}: { organizationSlug: string } & Omit<
  React.ComponentProps<typeof WorkingCalendarEditor>,
  'locations'
>) {
  const { query } = useOrganizationStructure(organizationSlug);
  return (
    <>
      <ErrorMessage error={query.error} />
      <WorkingCalendarEditor
        {...editor}
        locations={query.data?.definitions.filter((item) => item.kind === 'Location') ?? []}
      />
    </>
  );
}
