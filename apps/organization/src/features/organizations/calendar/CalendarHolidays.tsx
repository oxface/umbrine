import { useId, useState } from 'react';
import { PlusIcon, Trash2Icon } from 'lucide-react';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { holidayLabel } from './calendar-dates';

export function CalendarHolidays({
  dates,
  onChange,
  disabled,
}: {
  dates: string[];
  onChange?: (dates: string[]) => void;
  disabled?: boolean;
}) {
  const { t } = useTranslation('organization');
  const locale = useLocale();
  const dateInputId = useId();
  const [date, setDate] = useState('');
  const duplicate = dates.includes(date);

  return (
    <section className="flex min-w-0 flex-col gap-3">
      <h3 className="m-0 text-sm font-semibold">{t(($) => $['workingCalendar.holidays'])}</h3>
      {dates.length > 0 ? (
        <ul className="m-0 list-none divide-y divide-border rounded-lg border border-border p-0">
          {dates.map((holiday) => {
            const label = holidayLabel(locale, holiday);
            return (
              <li
                key={holiday}
                className="flex min-h-11 items-center justify-between gap-2 px-3 py-1"
              >
                <time dateTime={holiday}>{label}</time>
                {onChange && (
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon-sm"
                    disabled={disabled}
                    aria-label={t(($) => $['workingCalendar.removeHoliday'], { date: label })}
                    onClick={() => onChange(dates.filter((value) => value !== holiday))}
                  >
                    <Trash2Icon aria-hidden="true" />
                  </Button>
                )}
              </li>
            );
          })}
        </ul>
      ) : (
        <p className="m-0 rounded-lg border border-dashed border-border px-3 py-4 text-sm text-muted-foreground">
          {t(($) => $['workingCalendar.noHolidays'])}
        </p>
      )}
      {onChange && (
        <div className="space-y-2">
          <label htmlFor={dateInputId}>{t(($) => $['workingCalendar.holidayDate'])}</label>
          <div className="flex flex-wrap items-center gap-2">
            <Input
              id={dateInputId}
              type="date"
              max="9999-12-31"
              min="0001-01-01"
              value={date}
              disabled={disabled}
              className="w-auto max-w-full"
              onChange={(event) => setDate(event.currentTarget.value)}
            />
            <Button
              variant="outline"
              type="button"
              disabled={disabled || !date || duplicate || !/^\d{4}-\d{2}-\d{2}$/.test(date)}
              onClick={() => {
                onChange([...dates, date].sort());
                setDate('');
              }}
            >
              <PlusIcon aria-hidden="true" />
              {t(($) => $['workingCalendar.addHoliday'])}
            </Button>
          </div>
          {duplicate && (
            <p className="m-0 text-xs text-destructive" role="status">
              {t(($) => $['workingCalendar.duplicateHoliday'])}
            </p>
          )}
        </div>
      )}
    </section>
  );
}
