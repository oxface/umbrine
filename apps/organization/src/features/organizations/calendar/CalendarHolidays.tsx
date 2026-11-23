import { useId, useState } from 'react';
import { PencilIcon, PlusIcon, Trash2Icon } from 'lucide-react';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import type { WorkingCalendar } from '../api';
import { CopyHolidays } from './CopyHolidays';
import {
  holidayLabel,
  isCalendarDate,
  isWorkingWeekday,
  nextAvailableWorkingDay,
} from './calendar-dates';

type Holiday = WorkingCalendar['holidays'][number];

export function CalendarHolidays({
  holidays,
  workingDays,
  onChange,
  disabled,
}: {
  holidays: Holiday[];
  workingDays: number[];
  onChange?: (holidays: Holiday[]) => void;
  disabled?: boolean;
}) {
  const { t } = useTranslation('organization');
  const locale = useLocale();
  const id = useId();
  const [date, setDate] = useState('');
  const [name, setName] = useState('');
  const [editing, setEditing] = useState<string>();
  const occupied = new Set(
    holidays.flatMap((holiday) =>
      holiday.observedOn ? [holiday.date, holiday.observedOn] : [holiday.date],
    ),
  );
  const duplicate = occupied.has(date);

  function update(holiday: Holiday, changes: Partial<Holiday>) {
    onChange?.(
      holidays.map((item) => (item.date === holiday.date ? { ...item, ...changes } : item)),
    );
  }

  function add(entries: Holiday[]) {
    onChange?.(
      [...holidays, ...entries].sort((first, second) => first.date.localeCompare(second.date)),
    );
  }

  return (
    <section className="flex min-w-0 flex-col gap-3">
      <h3 className="m-0 text-sm font-semibold">{t(($) => $['workingCalendar.holidays'])}</h3>
      {holidays.length > 0 ? (
        <ul className="m-0 list-none divide-y divide-border rounded-lg border border-border p-0">
          {holidays.map((holiday) => {
            const label = holidayLabel(locale, holiday.date);
            const dayOff = !isWorkingWeekday(holiday.date, workingDays);
            const isEditing = editing === holiday.date && onChange;
            const observed = holiday.observedOn;
            return (
              <li key={holiday.date} className="space-y-2 px-3 py-2">
                <div className="flex min-h-8 items-start justify-between gap-2">
                  <div className="min-w-0 space-y-1">
                    <div className="flex flex-wrap items-center gap-x-2 gap-y-1">
                      <time dateTime={holiday.date}>{label}</time>
                      {dayOff && (
                        <Badge variant="secondary">
                          {t(($) => $['workingCalendar.holidayOnDayOff'])}
                        </Badge>
                      )}
                    </div>
                    {holiday.name && <p className="m-0 text-sm wrap-break-word">{holiday.name}</p>}
                    {observed && (
                      <p className="m-0 text-sm text-muted-foreground">
                        {t(($) => $['workingCalendar.observedOn'], {
                          date: holidayLabel(locale, observed),
                        })}
                      </p>
                    )}
                  </div>
                  {onChange && (
                    <div className="flex shrink-0 items-center">
                      <Button
                        type="button"
                        variant="ghost"
                        size="icon-sm"
                        disabled={disabled}
                        aria-label={t(($) => $['workingCalendar.editHoliday'], { date: label })}
                        aria-expanded={Boolean(isEditing)}
                        onClick={() => setEditing(isEditing ? undefined : holiday.date)}
                      >
                        <PencilIcon aria-hidden="true" />
                      </Button>
                      <Button
                        type="button"
                        variant="ghost"
                        size="icon-sm"
                        disabled={disabled}
                        aria-label={t(($) => $['workingCalendar.removeHoliday'], { date: label })}
                        onClick={() => {
                          onChange(holidays.filter((value) => value.date !== holiday.date));
                          if (isEditing) setEditing(undefined);
                        }}
                      >
                        <Trash2Icon aria-hidden="true" />
                      </Button>
                    </div>
                  )}
                </div>
                {isEditing && (
                  <div className="space-y-2 rounded-lg border border-border p-3">
                    <label htmlFor={`${id}-edit-name`}>
                      {t(($) => $['workingCalendar.holidayName'])}
                    </label>
                    <Input
                      id={`${id}-edit-name`}
                      maxLength={200}
                      disabled={disabled}
                      value={holiday.name ?? ''}
                      onChange={(event) =>
                        update(holiday, { name: event.currentTarget.value || null })
                      }
                    />
                    {(dayOff || observed) && (
                      <>
                        <label htmlFor={`${id}-observed`}>
                          {t(($) => $['workingCalendar.observedDate'])}
                        </label>
                        <div className="flex flex-wrap items-center gap-2">
                          <Input
                            id={`${id}-observed`}
                            type="date"
                            className="w-auto max-w-full"
                            max="9999-12-31"
                            value={observed ?? ''}
                            disabled={disabled || !dayOff}
                            aria-invalid={Boolean(
                              observed && (!dayOff || !isWorkingWeekday(observed, workingDays)),
                            )}
                            onChange={(event) =>
                              update(holiday, { observedOn: event.currentTarget.value || null })
                            }
                          />
                          {observed ? (
                            <Button
                              type="button"
                              variant="outline"
                              disabled={disabled}
                              onClick={() => update(holiday, { observedOn: null })}
                            >
                              {t(($) => $['workingCalendar.clearObservedDate'])}
                            </Button>
                          ) : (
                            <Button
                              type="button"
                              variant="outline"
                              disabled={disabled || workingDays.length === 0}
                              onClick={() =>
                                update(holiday, {
                                  observedOn:
                                    nextAvailableWorkingDay(holiday.date, workingDays, occupied) ??
                                    null,
                                })
                              }
                            >
                              {t(($) => $['workingCalendar.nextWorkingDay'])}
                            </Button>
                          )}
                        </div>
                      </>
                    )}
                  </div>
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
        <>
          <div className="space-y-2">
            <div className="flex flex-wrap items-end gap-2">
              <div className="space-y-1">
                <label htmlFor={`${id}-date`}>{t(($) => $['workingCalendar.holidayDate'])}</label>
                <Input
                  id={`${id}-date`}
                  type="date"
                  max="9999-12-31"
                  min="0001-01-01"
                  value={date}
                  disabled={disabled}
                  className="w-auto max-w-full"
                  onChange={(event) => setDate(event.currentTarget.value)}
                />
              </div>
              <div className="min-w-44 flex-1 space-y-1">
                <label htmlFor={`${id}-name`}>{t(($) => $['workingCalendar.holidayName'])}</label>
                <Input
                  id={`${id}-name`}
                  maxLength={200}
                  value={name}
                  disabled={disabled}
                  onChange={(event) => setName(event.currentTarget.value)}
                />
              </div>
              <Button
                variant="outline"
                type="button"
                disabled={disabled || duplicate || !isCalendarDate(date)}
                onClick={() => {
                  add([{ date, name: name.trim() || null, observedOn: null }]);
                  setDate('');
                  setName('');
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
          {holidays.length > 0 && (
            <CopyHolidays
              holidays={holidays}
              occupied={occupied}
              onCopy={add}
              disabled={disabled}
            />
          )}
        </>
      )}
    </section>
  );
}
