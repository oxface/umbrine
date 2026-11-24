import { isReportingMonth, isWorkDate } from '@umbrine/time-reporting-work';

export type ProjectReviewTab = 'overview' | 'entries' | 'coverage' | 'overtime';

export type ProjectReviewLocation = {
  month?: string;
  tab?: ProjectReviewTab;
  project?: string;
  week?: string;
};

export function isProjectReviewTab(value: unknown): value is ProjectReviewTab {
  return (
    value === 'overview' || value === 'entries' || value === 'coverage' || value === 'overtime'
  );
}

export function readProjectReviewLocation(search: Record<string, unknown>): ProjectReviewLocation {
  return {
    month: isReportingMonth(search.month) ? search.month : undefined,
    tab: isProjectReviewTab(search.tab) ? search.tab : undefined,
    project:
      typeof search.project === 'string' &&
      /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i.test(search.project)
        ? search.project
        : undefined,
    week: typeof search.week === 'string' && isWorkDate(search.week) ? search.week : undefined,
  };
}
