import { useForm, useSelector } from '@tanstack/react-form';
import { CheckIcon, RefreshCwIcon, SaveIcon } from 'lucide-react';
import { useId, useLayoutEffect, useState } from 'react';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { Input } from '@umbrine/ui/components/input';
import { useUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { ApiError, type WorkingCalendar } from '../api';
import type { StructureWorkspace } from '../structure/api';
import { CalendarHolidays } from './CalendarHolidays';
import { weekdayLabel, weekdays } from './calendar-dates';
import type { useWorkingCalendar } from './working-calendar-query';

const timeZones = ['UTC', ...Intl.supportedValuesOf('timeZone')];

export function WorkingCalendarEditor({
  calendar,
  locations,
  save,
  reload,
}: {
  calendar: WorkingCalendar;
  locations: StructureWorkspace['definitions'];
  save: ReturnType<typeof useWorkingCalendar>['save'];
  reload: ReturnType<typeof useWorkingCalendar>['reload'];
}) {
  const { t } = useTranslation('organization');
  const locale = useLocale();
  const timeZoneId = useId();
  const [holidayScope, setHolidayScope] = useState('organization');
  const pending = save.isPending || reload.isPending;
  const conflict = save.error instanceof ApiError && save.error.status === 409;
  const form = useForm({
    defaultValues: calendar,
    onSubmit: async ({ value }) => {
      try {
        const saved = await save.mutateAsync({
          timeZoneId: value.timeZoneId.trim(),
          workingDays: value.workingDays,
          holidays: value.holidays,
          locationHolidays: value.locationHolidays ?? [],
          expectedVersion: value.version,
        });
        form.reset(saved);
      } catch {
        // The mutation renders the refusal beside the retained values.
      }
    },
  });
  const workingDays = useSelector(form.store, (state) => state.values.workingDays);
  const dirty = useSelector(form.store, (state) => !state.isDefaultValue);
  useUnsavedChanges(dirty || pending);
  useLayoutEffect(() => {
    if (!dirty && !pending && !save.error) form.reset(calendar);
  }, [calendar, dirty, form, pending, save.error]);

  return (
    <form
      className="space-y-6"
      onSubmit={(event) => {
        event.preventDefault();
        if (!pending && dirty && !conflict) void form.handleSubmit();
      }}
    >
      <div className="grid gap-6 lg:grid-cols-[minmax(0,1.2fr)_minmax(0,1fr)]">
        <div className="min-w-0 space-y-6">
          <form.Field
            name="timeZoneId"
            validators={{
              onSubmit: ({ value }) =>
                value.trim() ? undefined : t(($) => $['workingCalendar.requireTimeZone']),
            }}
          >
            {(field) => (
              <div className="space-y-2">
                <label htmlFor={timeZoneId}>{t(($) => $['workingCalendar.timeZone'])}</label>
                <Input
                  id={timeZoneId}
                  list={`${timeZoneId}-options`}
                  value={field.state.value}
                  onBlur={field.handleBlur}
                  onChange={(event) => field.handleChange(event.currentTarget.value)}
                  disabled={pending}
                  autoComplete="off"
                  spellCheck={false}
                  maxLength={100}
                  aria-invalid={Boolean(field.state.meta.errors.length)}
                  aria-describedby={
                    field.state.meta.errors.length ? `${timeZoneId}-error` : undefined
                  }
                />
                <datalist id={`${timeZoneId}-options`}>
                  {timeZones.map((zone) => (
                    <option key={zone} value={zone} />
                  ))}
                </datalist>
                {field.state.meta.errors[0] && (
                  <p
                    id={`${timeZoneId}-error`}
                    className="m-0 text-xs text-destructive"
                    role="alert"
                  >
                    {field.state.meta.errors[0]}
                  </p>
                )}
              </div>
            )}
          </form.Field>
          <form.Field
            name="workingDays"
            validators={{
              onSubmit: ({ value }) =>
                value.length > 0 ? undefined : t(($) => $['workingCalendar.requireWorkingDay']),
            }}
          >
            {(field) => (
              <fieldset className="min-w-0 space-y-3" disabled={pending}>
                <legend className="mb-3 text-sm font-semibold">
                  {t(($) => $['workingCalendar.workingDays'])}
                </legend>
                <div className="grid grid-cols-[repeat(auto-fit,minmax(3.5rem,1fr))] gap-2">
                  {weekdays.map((day) => (
                    <label
                      key={day}
                      className="flex min-h-12 cursor-pointer flex-col items-center justify-center gap-1.5 rounded-lg border border-border px-1 py-2 text-xs has-[[data-checked]]:border-primary/35 has-[[data-checked]]:bg-primary/5"
                    >
                      <Checkbox
                        checked={field.state.value.includes(day)}
                        onCheckedChange={(checked) =>
                          field.handleChange(
                            checked
                              ? [...field.state.value, day].sort((first, second) => first - second)
                              : field.state.value.filter((value) => value !== day),
                          )
                        }
                        disabled={pending}
                        aria-label={weekdayLabel(locale, day)}
                      />
                      <span aria-hidden="true">{weekdayLabel(locale, day, 'short')}</span>
                    </label>
                  ))}
                </div>
                {field.state.meta.errors[0] && (
                  <p className="m-0 text-xs text-destructive" role="alert">
                    {field.state.meta.errors[0]}
                  </p>
                )}
              </fieldset>
            )}
          </form.Field>
        </div>
        <div className="min-w-0 border-t border-border pt-6 lg:border-t-0 lg:border-l lg:pt-0 lg:pl-6">
          <div className="space-y-4">
            {locations.length > 0 && (
              <FieldSelect
                label={t(($) => $['workingCalendar.holidayScope'])}
                value={holidayScope}
                onChange={setHolidayScope}
                disabled={pending}
                options={[
                  { value: 'organization', label: t(($) => $['workingCalendar.sharedHolidays']) },
                  ...locations.map((location) => ({
                    value: location.id,
                    label: location.archivedAt
                      ? t(($) => $['workingCalendar.archivedLocation'], { name: location.name })
                      : location.name,
                  })),
                ]}
              />
            )}
            {holidayScope === 'organization' ? (
              <form.Field name="holidays">
                {(field) => (
                  <CalendarHolidays
                    key="organization"
                    holidays={field.state.value}
                    workingDays={workingDays}
                    onChange={field.handleChange}
                    disabled={pending}
                  />
                )}
              </form.Field>
            ) : (
              <form.Field name="locationHolidays">
                {(field) => (
                  <CalendarHolidays
                    key={holidayScope}
                    holidays={(field.state.value ?? []).filter(
                      (holiday) => holiday.locationId === holidayScope,
                    )}
                    workingDays={workingDays}
                    onChange={(holidays) =>
                      field.handleChange([
                        ...(field.state.value ?? []).filter(
                          (holiday) => holiday.locationId !== holidayScope,
                        ),
                        ...holidays.map((holiday) => ({ ...holiday, locationId: holidayScope })),
                      ])
                    }
                    disabled={pending}
                  />
                )}
              </form.Field>
            )}
          </div>
        </div>
      </div>

      {conflict ? (
        <p role="alert" className="m-0 text-sm text-destructive">
          {t(($) => $['workingCalendar.conflict'])}
        </p>
      ) : (
        <ErrorMessage error={save.error} />
      )}
      <ErrorMessage error={reload.error} />
      <div className="flex flex-wrap items-center gap-3 border-t border-border pt-4">
        <Button type="submit" disabled={pending || !dirty || conflict}>
          <SaveIcon aria-hidden="true" />
          {t(($) => $[save.isPending ? 'workingCalendar.saving' : 'workingCalendar.save'])}
        </Button>
        {conflict && (
          <Button
            type="button"
            variant="outline"
            disabled={pending}
            onClick={() =>
              reload.mutate(undefined, {
                onSuccess: (result) => {
                  form.reset(result);
                  save.reset();
                },
              })
            }
          >
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $['workingCalendar.reload'])}
          </Button>
        )}
        {save.isSuccess && !dirty && (
          <span
            role="status"
            className="inline-flex items-center gap-1 text-sm text-muted-foreground"
          >
            <CheckIcon className="size-4" aria-hidden="true" />
            {t(($) => $['workingCalendar.saved'])}
          </span>
        )}
      </div>
    </form>
  );
}
