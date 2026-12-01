import { useState } from 'react';
import { ChevronLeftIcon, ChevronRightIcon } from 'lucide-react';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useWorkingCalendar } from '../../working-calendar/useWorkingCalendar';
import type { AbsenceWorkspace } from '../api';
import { AvailabilityMonth } from './AvailabilityMonth';
import {
  colleagueAvailability,
  colleagueKinds,
  monthContaining,
  moveMonth,
  ownAvailability,
  ownKinds,
} from './availability-periods';
import { useAvailabilityColleagues, useColleagueAvailability } from './useColleagueAvailability';

export function AvailabilityCalendarView({
  organizationSlug,
  workspace,
}: {
  organizationSlug: string;
  workspace: AbsenceWorkspace;
}) {
  const { t } = useTranslation('leave');
  const locale = useLocale();
  const todayMonth = monthContaining(workspace.today);
  const [selectedMonth, setSelectedMonth] = useState<string>();
  const [selectedPerson, setSelectedPerson] = useState('');
  const month = selectedMonth ?? todayMonth;
  const colleagues = useAvailabilityColleagues(organizationSlug);
  const colleague = colleagues.data?.find(({ personId }) => personId === selectedPerson);
  const calendar = useWorkingCalendar(organizationSlug, colleague?.personId);
  const colleaguePeriods = useColleagueAvailability(organizationSlug, colleague?.personId, month);
  const monthLabel = new Intl.DateTimeFormat(locale, {
    timeZone: 'UTC',
    year: 'numeric',
    month: 'long',
  }).format(new Date(`${month}T00:00:00Z`));

  return (
    <section aria-label={t(($) => $.calendar)} className="grid min-w-0 gap-5">
      <div className="flex flex-wrap items-end justify-between gap-x-6 gap-y-4">
        <div className="flex flex-wrap items-center gap-2">
          <div className="inline-flex items-center gap-1 rounded-lg border border-border bg-card p-1">
            <Button
              type="button"
              size="icon-sm"
              variant="ghost"
              aria-label={t(($) => $.calendarPreviousMonth)}
              onClick={() => setSelectedMonth(moveMonth(month, -1))}
            >
              <ChevronLeftIcon aria-hidden="true" />
            </Button>
            <h2
              className="m-0 min-w-32 px-1 text-center text-base font-semibold"
              aria-live="polite"
            >
              {monthLabel}
            </h2>
            <Button
              type="button"
              size="icon-sm"
              variant="ghost"
              aria-label={t(($) => $.calendarNextMonth)}
              onClick={() => setSelectedMonth(moveMonth(month, 1))}
            >
              <ChevronRightIcon aria-hidden="true" />
            </Button>
          </div>
          <Button
            type="button"
            size="sm"
            variant="outline"
            disabled={month === todayMonth}
            onClick={() => setSelectedMonth(undefined)}
          >
            {t(($) => $.calendarToday)}
          </Button>
        </div>
        <QueryContent state={colleagues} loading={t(($) => $.loadingCalendarPeople)}>
          {(people) =>
            people.length > 0 && (
              <FieldSelect
                label={t(($) => $.calendarFor)}
                className="w-full sm:w-64"
                value={colleague?.personId ?? ''}
                onChange={setSelectedPerson}
                emptyText={t(($) => $.calendarPersonEmpty)}
                options={[
                  { value: '', label: t(($) => $.myAvailability) },
                  ...people.map(({ personId, displayName }) => ({
                    value: personId,
                    label: displayName,
                  })),
                ]}
              />
            )
          }
        </QueryContent>
      </div>
      <QueryContent state={calendar} loading={t(($) => $.loadingCalendar)}>
        {(workingCalendar) => {
          const monthProps = { workingCalendar, month, monthLabel, today: workspace.today };
          return colleague ? (
            <QueryContent state={colleaguePeriods} loading={t(($) => $.loadingCalendar)}>
              {(periods) => (
                <AvailabilityMonth
                  {...monthProps}
                  periods={colleagueAvailability(periods)}
                  kinds={colleagueKinds}
                />
              )}
            </QueryContent>
          ) : (
            <AvailabilityMonth
              {...monthProps}
              periods={ownAvailability(workspace.own, workspace.today)}
              kinds={ownKinds}
              missingProfile={!workspace.personSlug}
            />
          );
        }}
      </QueryContent>
    </section>
  );
}
