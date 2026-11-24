import { useState, type ReactNode } from 'react';
import { RotateCcwIcon } from 'lucide-react';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { TextField } from '@umbrine/ui/components/text-field';
import {
  formatWorkDate,
  isWorkDate,
  maxReportingMonths,
  reportingMonthsInRange,
  type ReportingDateRange,
  type ReportingSpan,
} from './reporting-dates';
import type { useTimeEntryFilters } from './useTimeEntryFilters';

const pickerClass =
  'gap-1 [&_[data-slot=input-group]]:h-9 [&_[data-slot=input-group-control]]:h-full';
const compactPickerClass = `flex-[1_1_8rem] lg:flex-[0_1_9rem] ${pickerClass}`;
const dateClass =
  'flex-[1_1_8rem] lg:flex-[0_1_9rem] gap-1 [&_label]:text-xs [&_label]:text-muted-foreground [&_[data-slot=input]]:h-9 [&_[data-slot=input]]:px-2 [&_[data-slot=input]]:text-sm';

export function TimeEntryFilters({
  filters,
  disabled = false,
  onChange,
  additionalFilter,
}: {
  filters: ReturnType<typeof useTimeEntryFilters>;
  disabled?: boolean;
  onChange?: () => void;
  additionalFilter?: { active: boolean; content: ReactNode; clear: () => void };
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const { span, range } = filters;
  const filtered =
    span !== 'month' || Boolean(filters.projectId || filters.articleId || additionalFilter?.active);
  const dateOptions: { value: ReportingSpan; label: string }[] = [
    { value: 'month', label: t(($) => $.month) },
    { value: 'week', label: t(($) => $.week) },
    { value: 'custom', label: t(($) => $.customDates) },
  ];

  return (
    <section
      aria-label={t(($) => $.timeFilters)}
      className="min-w-0 space-y-2 border-b border-border pb-2"
    >
      <CollectionToolbar className="items-end gap-2">
        <FieldSelect
          className={`flex-[1_1_10.5rem] lg:flex-[0_1_10.5rem] ${pickerClass}`}
          label={t(($) => $.timeSpan)}
          options={dateOptions}
          value={span}
          onChange={(next) => {
            if (next !== 'month' && next !== 'week' && next !== 'custom') return;

            filters.updateSpan(next);
            onChange?.();
          }}
          disabled={disabled}
        />
        <FieldSelect
          className={compactPickerClass}
          label={t(($) => $.project)}
          options={[{ label: t(($) => $.allProjects), value: '' }, ...filters.projectOptions]}
          value={filters.projectId}
          onChange={(next) => {
            filters.updateProject(next);
            onChange?.();
          }}
          disabled={disabled}
        />
        <FieldSelect
          className={compactPickerClass}
          label={t(($) => $.article)}
          options={[{ label: t(($) => $.allArticles), value: '' }, ...filters.articleOptions]}
          value={filters.articleId}
          onChange={(next) => {
            filters.updateArticle(next);
            onChange?.();
          }}
          disabled={disabled}
        />
        {additionalFilter?.content}
        {span === 'week' && (
          <TextField
            label={t(($) => $.weekContaining)}
            type="date"
            value={filters.weekDate}
            onChange={(date) => {
              if (!isWorkDate(date)) return;

              filters.updateWeekDate(date);
              onChange?.();
            }}
            min="0001-01-01"
            max="9999-12-31"
            disabled={disabled}
            className={dateClass}
          />
        )}
        {span === 'custom' && (
          <DateRangeEditor
            initial={range}
            disabled={disabled}
            onApply={(dates) => {
              filters.updateRange(dates);
              onChange?.();
            }}
          />
        )}
        {filtered && (
          <Button
            type="button"
            variant="ghost"
            size="sm"
            className="h-9"
            disabled={disabled}
            onClick={() => {
              filters.clear();
              additionalFilter?.clear();
              onChange?.();
            }}
          >
            <RotateCcwIcon aria-hidden="true" />
            {t(($) => $.clearFilters)}
          </Button>
        )}
      </CollectionToolbar>
      {span !== 'month' && (
        <div className="flex flex-wrap gap-x-3 gap-y-0.5 text-xs text-muted-foreground">
          <p className="m-0">
            {t(($) => $.datesInView, {
              start: formatWorkDate(locale, range.from),
              end: formatWorkDate(locale, range.to),
            })}
          </p>
          {span === 'custom' && (
            <p className="m-0">{t(($) => $.dateLimit, { months: maxReportingMonths })}</p>
          )}
        </div>
      )}
    </section>
  );
}

function DateRangeEditor({
  initial,
  disabled,
  onApply,
}: {
  initial: ReportingDateRange;
  disabled: boolean;
  onApply: (range: ReportingDateRange) => void;
}) {
  const { t } = useTranslation('timeReporting');
  const [from, setFrom] = useState(initial.from);
  const [to, setTo] = useState(initial.to);
  const range = { from, to };
  const invalid = reportingMonthsInRange(range).length === 0;

  return (
    <>
      <TextField
        label={t(($) => $.fromDate)}
        type="date"
        value={from}
        onChange={setFrom}
        min="0001-01-01"
        max="9999-12-31"
        disabled={disabled}
        className={dateClass}
      />
      <TextField
        label={t(($) => $.toDate)}
        type="date"
        value={to}
        onChange={setTo}
        min="0001-01-01"
        max="9999-12-31"
        disabled={disabled}
        className={dateClass}
      />
      <Button
        type="button"
        variant="outline"
        size="sm"
        className="h-9"
        onClick={() => onApply(range)}
        disabled={disabled || invalid}
      >
        {t(($) => $.applyDates)}
      </Button>
      {invalid && from && to && (
        <p role="alert" className="m-0 basis-full text-xs text-destructive">
          {t(($) => $.dateRangeInvalid, { months: maxReportingMonths })}
        </p>
      )}
    </>
  );
}
