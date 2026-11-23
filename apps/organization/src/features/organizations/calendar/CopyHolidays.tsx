import { useId, useState } from 'react';
import { CopyIcon } from 'lucide-react';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { Input } from '@umbrine/ui/components/input';
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@umbrine/ui/components/select';
import type { WorkingCalendar } from '../api';
import { dateInYear, holidayLabel, isCalendarDate } from './calendar-dates';

type Holiday = WorkingCalendar['holidays'][number];
type CopyRow = { source: Holiday; date: string; selected: boolean };

export function CopyHolidays({
  holidays,
  occupied,
  onCopy,
  disabled,
}: {
  holidays: Holiday[];
  occupied: Set<string>;
  onCopy: (holidays: Holiday[]) => void;
  disabled?: boolean;
}) {
  const { t } = useTranslation('organization');
  const locale = useLocale();
  const id = useId();
  const years = [...new Set(holidays.map(({ date }) => date.slice(0, 4)))].sort();
  const [sourceYear, setSourceYear] = useState<string>();
  const [targetYear, setTargetYear] = useState<string>();
  const [rows, setRows] = useState<CopyRow[]>([]);
  const source = sourceYear ?? years.at(-1) ?? '';
  const target = targetYear ?? String(Math.min(Number(source) + 1, 9999)).padStart(4, '0');
  const selected = rows.filter((row) => row.selected);
  const selectedDates = new Set(selected.map((row) => row.date));
  const selectedValid =
    selected.length > 0 &&
    selectedDates.size === selected.length &&
    selected.every(
      (row) =>
        isCalendarDate(row.date) && row.date.startsWith(`${target}-`) && !occupied.has(row.date),
    );

  function preview() {
    setSourceYear(source);
    setTargetYear(target);
    setRows(
      holidays
        .filter(({ date }) => date.startsWith(`${source}-`))
        .map((holiday) => {
          const date = dateInYear(holiday.date, target);
          return { source: holiday, date, selected: !occupied.has(date) };
        }),
    );
  }

  function update(sourceDate: string, change: Partial<Pick<CopyRow, 'date' | 'selected'>>) {
    setRows((previous) =>
      previous.map((row) => (row.source.date === sourceDate ? { ...row, ...change } : row)),
    );
  }

  return (
    <details className="rounded-lg border border-border p-3">
      <summary className="cursor-pointer text-sm font-medium">
        {t(($) => $['workingCalendar.copy.title'])}
      </summary>
      <fieldset className="mt-3 space-y-3" disabled={disabled}>
        <div className="flex flex-wrap items-end gap-2">
          <div className="space-y-1">
            <label htmlFor={`${id}-from`}>{t(($) => $['workingCalendar.copy.fromYear'])}</label>
            <Select
              value={source}
              disabled={disabled}
              onValueChange={(year) => {
                if (!year) return;
                setSourceYear(year);
                setTargetYear(undefined);
                setRows([]);
              }}
            >
              <SelectTrigger id={`${id}-from`}>
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {years.map((year) => (
                  <SelectItem key={year} value={year}>
                    {year}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>
          <div className="space-y-1">
            <label htmlFor={`${id}-to`}>{t(($) => $['workingCalendar.copy.toYear'])}</label>
            <Input
              id={`${id}-to`}
              inputMode="numeric"
              maxLength={4}
              className="w-24"
              value={target}
              onChange={(event) => {
                setTargetYear(event.currentTarget.value);
                setRows([]);
              }}
            />
          </div>
          <Button
            type="button"
            variant="outline"
            disabled={
              !years.includes(source) || target === source || !isCalendarDate(`${target}-01-01`)
            }
            onClick={preview}
          >
            {t(($) => $['workingCalendar.copy.preview'])}
          </Button>
        </div>

        {rows.length > 0 && (
          <>
            <p className="m-0 text-sm text-muted-foreground">
              {t(($) => $['workingCalendar.copy.instructions'])}
            </p>
            <ul className="m-0 list-none divide-y divide-border p-0">
              {rows.map((row) => {
                const label = holidayLabel(locale, row.source.date);
                const duplicate =
                  occupied.has(row.date) ||
                  selected.some(
                    (other) => other.source.date !== row.source.date && other.date === row.date,
                  );
                const validDate = isCalendarDate(row.date) && row.date.startsWith(`${target}-`);
                return (
                  <li
                    key={row.source.date}
                    className="flex flex-wrap items-center gap-x-3 gap-y-1 py-2"
                  >
                    <label className="flex flex-1 items-center gap-2">
                      <Checkbox
                        checked={row.selected}
                        onCheckedChange={(checked) =>
                          update(row.source.date, { selected: Boolean(checked) })
                        }
                        disabled={disabled}
                      />
                      <span className="min-w-0 wrap-break-word">
                        {label}
                        {row.source.name && (
                          <span className="block text-muted-foreground">{row.source.name}</span>
                        )}
                      </span>
                    </label>
                    <Input
                      type="date"
                      value={row.date}
                      aria-label={t(($) => $['workingCalendar.copy.destinationDate'], {
                        date: label,
                      })}
                      aria-invalid={row.selected && (!validDate || duplicate)}
                      className="w-auto max-w-full"
                      onChange={(event) =>
                        update(row.source.date, { date: event.currentTarget.value })
                      }
                    />
                    {(duplicate || (row.selected && !validDate)) && (
                      <span className="basis-full text-xs text-muted-foreground">
                        {t(
                          ($) =>
                            $[
                              duplicate
                                ? 'workingCalendar.duplicateHoliday'
                                : 'workingCalendar.copy.dateRequired'
                            ],
                        )}
                      </span>
                    )}
                  </li>
                );
              })}
            </ul>
            <Button
              type="button"
              variant="outline"
              disabled={!selectedValid}
              onClick={() => {
                onCopy(
                  selected.map(({ date, source: original }) => ({
                    date,
                    name: original.name,
                    observedOn: null,
                  })),
                );
                setRows([]);
              }}
            >
              <CopyIcon aria-hidden="true" />
              {t(($) => $['workingCalendar.copy.apply'])}
            </Button>
          </>
        )}
      </fieldset>
    </details>
  );
}
