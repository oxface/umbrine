import { useState } from 'react';
import { useLocale } from '@umbrine/i18n';
import type { ReportingPeriod, ReportingPeriodDates, TimeEntry } from './api';
import {
  reportingMonthsInRange,
  reportingMonthRange,
  type ReportingDateRange,
  type ReportingSpan,
  weekContaining,
  workDateInReportingMonth,
} from './reporting-dates';
import { useReportingEntries } from './useTimeReporting';

const all = '';

type FilterOption = { value: string; label: string };

export function useTimeEntryFilters({
  organizationSlug,
  period,
  own,
  initialProject,
  initialWeekDate,
}: {
  organizationSlug: string;
  initialProject?: { id: string; name: string };
  initialWeekDate?: string;
} & ({ period: ReportingPeriod; own: true } | { period: ReportingPeriodDates; own: false })) {
  const locale = useLocale();
  const [span, setSpan] = useState<ReportingSpan>(initialWeekDate ? 'week' : 'month');
  const [weekDate, setWeekDate] = useState(
    initialWeekDate ?? workDateInReportingMonth(period.month, period.today),
  );
  const [custom, setCustom] = useState<ReportingDateRange>();
  const [projectId, setProjectId] = useState(initialProject?.id ?? all);
  const [articleId, setArticleId] = useState(all);

  const monthRange = reportingMonthRange(period.month);
  const range =
    span === 'custom'
      ? (custom ?? monthRange)
      : span === 'week'
        ? weekContaining(weekDate)
        : monthRange;
  const months = reportingMonthsInRange(range);
  const result = useReportingEntries(organizationSlug, months, own ? period : undefined);
  const byDate = (result.data ?? [])
    .filter((entry) =>
      entry.adjustment
        ? span === 'month' && entry.adjustment.reportingMonth === period.month
        : entry.workDate >= range.from && entry.workDate <= range.to,
    )
    .sort(
      (left, right) =>
        left.workDate.localeCompare(right.workDate) ||
        (left.reallocation?.id ?? left.id).localeCompare(right.reallocation?.id ?? right.id) ||
        Number(left.hours) - Number(right.hours),
    );
  const projectEntries = byDate.filter((entry) => !projectId || entry.projectId === projectId);
  const projectOptions = entryOptions(
    byDate,
    (entry) => entry.projectId,
    (entry) => entry.projectName,
    locale,
  );
  if (
    initialProject &&
    projectId === initialProject.id &&
    !projectOptions.some(({ value }) => value === projectId)
  )
    projectOptions.unshift({ value: projectId, label: initialProject.name });

  return {
    result: {
      ...result,
      data: result.data
        ? {
            unfiltered: result.data,
            entries: projectEntries.filter((entry) => !articleId || entry.articleId === articleId),
          }
        : undefined,
    },
    span,
    range,
    weekDate,
    projectId,
    articleId,
    projectOptions,
    articleOptions: entryOptions(
      projectEntries,
      (entry) => entry.articleId,
      (entry) => (projectId ? entry.articleName : `${entry.articleName} · ${entry.projectName}`),
      locale,
    ),
    updateSpan: setSpan,
    updateWeekDate: setWeekDate,
    updateRange: setCustom,
    updateProject: (next: string) => {
      setProjectId(next);
      setArticleId(all);
    },
    updateArticle: setArticleId,
    clear: () => {
      setSpan('month');
      setWeekDate(workDateInReportingMonth(period.month, period.today));
      setCustom(undefined);
      setProjectId(all);
      setArticleId(all);
    },
  };
}

function entryOptions(
  entries: TimeEntry[],
  key: (entry: TimeEntry) => string,
  label: (entry: TimeEntry) => string,
  locale: string,
): FilterOption[] {
  const names = new Map(entries.map((entry) => [key(entry), label(entry)]));
  return Array.from(names, ([value, label]) => ({ value, label })).sort((left, right) =>
    left.label.localeCompare(right.label, locale),
  );
}
