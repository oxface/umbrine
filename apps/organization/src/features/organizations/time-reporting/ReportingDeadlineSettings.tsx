import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent, CardHeader, CardTitle } from '@umbrine/ui/components/card';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { TextField } from '@umbrine/ui/components/text-field';
import { DeadlinePreview } from './DeadlinePreview';
import type {
  DeadlineOverrideFields,
  DeadlineRollover,
  ReportingDeadlineFields,
} from './reporting-deadlines';

export function ReportingDeadlineSettings({
  organizationSlug,
  timeZoneId,
  value,
  onChange,
  disabled,
}: {
  organizationSlug: string;
  timeZoneId: string;
  value: ReportingDeadlineFields;
  onChange: (value: ReportingDeadlineFields) => void;
  disabled: boolean;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const weekday = new Intl.DateTimeFormat(locale, { weekday: 'long', timeZone: 'UTC' });
  const weekdays = [1, 2, 3, 4, 5, 6, 0].map((day) => ({
    value: String(day),
    label: weekday.format(new Date(Date.UTC(2026, 0, 4 + day))),
  }));
  const rolloverOptions: { value: DeadlineRollover; label: string }[] = [
    { value: 'KeepDate', label: t(($) => $.deadlineKeepDate) },
    { value: 'PreviousWorkingDay', label: t(($) => $.deadlinePreviousWorkingDay) },
    { value: 'NextWorkingDay', label: t(($) => $.deadlineNextWorkingDay) },
  ];

  function update(patch: Partial<ReportingDeadlineFields>) {
    onChange({ ...value, ...patch });
  }

  function updateOverride(index: number, patch: Partial<DeadlineOverrideFields>) {
    update({
      overrides: value.overrides.map((item, i) => (i === index ? { ...item, ...patch } : item)),
    });
  }

  return (
    <Card size="sm">
      <CardHeader>
        <CardTitle>{t(($) => $.deadlines)}</CardTitle>
      </CardHeader>
      <CardContent className="space-y-5">
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $.deadlinesTimeZone, { zone: timeZoneId })}
        </p>
        <div className="max-w-xs">
          <TextField
            label={t(($) => $.reminderLeadHours)}
            value={value.reminderLeadHours}
            onChange={(reminderLeadHours) => update({ reminderLeadHours })}
            disabled={disabled}
            type="number"
            min="0"
            max="168"
            step="1"
          />
        </div>
        <fieldset disabled={disabled} className="grid gap-3 border-b pb-4">
          <legend className="mb-2 text-sm font-semibold">{t(($) => $.weeklyFollowUp)}</legend>
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $.weeklyFollowUpDescription)}
          </p>
          <div className="grid items-end gap-3 sm:grid-cols-2 xl:grid-cols-4">
            <FieldSelect
              label={t(($) => $.weeklyDeadlineDay)}
              value={value.weeklyDay}
              options={[{ value: '', label: t(($) => $.deadlineDisabled) }, ...weekdays]}
              onChange={(day) => update({ weeklyDay: day })}
              disabled={disabled}
            />
            {value.weeklyDay && (
              <>
                <TextField
                  type="time"
                  step="60"
                  label={t(($) => $.weeklyDeadlineTime)}
                  value={value.weeklyTime}
                  onChange={(time) => update({ weeklyTime: time })}
                />
                <FieldSelect
                  label={t(($) => $.deadlineWeek)}
                  value={value.weeklyFollowing ? 'following' : 'current'}
                  options={[
                    { value: 'current', label: t(($) => $.deadlineThisWeek) },
                    { value: 'following', label: t(($) => $.deadlineFollowingWeek) },
                  ]}
                  onChange={(week) => update({ weeklyFollowing: week === 'following' })}
                  disabled={disabled}
                />
                <FieldSelect
                  label={t(($) => $.weeklyDeadlineRollover)}
                  value={value.weeklyRollover}
                  options={rolloverOptions}
                  onChange={(rollover) => {
                    const option = rolloverOptions.find((item) => item.value === rollover);
                    if (option) update({ weeklyRollover: option.value });
                  }}
                  disabled={disabled}
                />
              </>
            )}
          </div>
        </fieldset>
        <fieldset disabled={disabled} className="grid gap-3 border-b pb-4">
          <legend className="mb-2 text-sm font-semibold">{t(($) => $.monthEndDeadline)}</legend>
          <label className="flex w-fit items-center gap-2 text-sm">
            <Checkbox
              checked={value.monthEndEnabled}
              onCheckedChange={(enabled) => update({ monthEndEnabled: enabled })}
              disabled={disabled}
            />
            {t(($) => $.enableMonthEndDeadline)}
          </label>
          {value.monthEndEnabled && (
            <div className="grid items-end gap-3 sm:grid-cols-2 xl:grid-cols-5">
              <FieldSelect
                label={t(($) => $.monthEndTiming)}
                value={value.monthEndTiming}
                options={[
                  { value: 'before', label: t(($) => $.deadlineBeforeMonthEnd) },
                  { value: 'end', label: t(($) => $.deadlineOnMonthEnd) },
                  { value: 'after', label: t(($) => $.deadlineAfterMonthEnd) },
                ]}
                onChange={(timing) => {
                  if (timing === 'before' || timing === 'end' || timing === 'after')
                    update({ monthEndTiming: timing });
                }}
                disabled={disabled}
              />
              {value.monthEndTiming !== 'end' && (
                <>
                  <TextField
                    type="number"
                    min="0"
                    max="27"
                    step="1"
                    label={t(
                      ($) =>
                        $[
                          value.monthEndTiming === 'after'
                            ? 'monthEndOffsetAfter'
                            : 'monthEndOffset'
                        ],
                    )}
                    value={value.monthEndOffset}
                    onChange={(offset) => update({ monthEndOffset: offset })}
                  />
                  <FieldSelect
                    label={t(($) => $.monthEndDayBasis)}
                    value={value.monthEndWorkingDays ? 'working' : 'calendar'}
                    options={[
                      { value: 'calendar', label: t(($) => $.deadlineCalendarDays) },
                      { value: 'working', label: t(($) => $.deadlineWorkingDays) },
                    ]}
                    onChange={(basis) => update({ monthEndWorkingDays: basis === 'working' })}
                    disabled={disabled}
                  />
                </>
              )}
              <TextField
                type="time"
                step="60"
                label={t(($) => $.monthEndTime)}
                value={value.monthEndTime}
                onChange={(time) => update({ monthEndTime: time })}
              />
              <FieldSelect
                label={t(($) => $.monthEndDeadlineRollover)}
                value={value.monthEndRollover}
                options={rolloverOptions}
                onChange={(rollover) => {
                  const option = rolloverOptions.find((item) => item.value === rollover);
                  if (option) update({ monthEndRollover: option.value });
                }}
                disabled={disabled}
              />
            </div>
          )}
        </fieldset>
        <fieldset disabled={disabled} className="grid gap-3 border-b pb-4">
          <legend className="mb-2 text-sm font-semibold">{t(($) => $.deadlineOverrides)}</legend>
          {value.overrides.map((item, index) => (
            <div
              key={index}
              className="grid items-end gap-3 rounded-md border p-3 sm:grid-cols-2 xl:grid-cols-[1fr_1fr_1fr_1fr_auto]"
            >
              <FieldSelect
                label={t(($) => $.deadlineOverridePeriod)}
                value={item.period}
                disabled={disabled}
                options={[
                  { value: 'Week', label: t(($) => $.week) },
                  { value: 'Month', label: t(($) => $.month) },
                ]}
                onChange={(period) => {
                  if (period === 'Week' || period === 'Month') updateOverride(index, { period });
                }}
              />
              <TextField
                label={t(($) => $.coverageDate)}
                type="date"
                min="0001-01-01"
                max="9999-12-31"
                value={item.periodDate}
                onChange={(periodDate) => updateOverride(index, { periodDate })}
              />
              <TextField
                label={t(($) => $.deadlineOverrideDueDate)}
                type="date"
                min="0001-01-01"
                max="9999-12-31"
                value={item.dueOn}
                onChange={(dueOn) => updateOverride(index, { dueOn })}
              />
              <TextField
                label={t(($) => $.deadlineOverrideTime)}
                type="time"
                step="60"
                value={item.time}
                onChange={(time) => updateOverride(index, { time })}
              />
              <Button
                type="button"
                size="sm"
                variant="outline"
                onClick={() => update({ overrides: value.overrides.filter((_, i) => i !== index) })}
              >
                {t(($) => $.removeDeadlineOverride)}
              </Button>
            </div>
          ))}
          <Button
            className="justify-self-start"
            type="button"
            size="sm"
            variant="outline"
            onClick={() =>
              update({
                overrides: [
                  ...value.overrides,
                  { period: 'Month', periodDate: '', dueOn: '', time: '12:00' },
                ],
              })
            }
          >
            {t(($) => $.addDeadlineOverride)}
          </Button>
        </fieldset>
        <DeadlinePreview organizationSlug={organizationSlug} value={value} disabled={disabled} />
      </CardContent>
    </Card>
  );
}
