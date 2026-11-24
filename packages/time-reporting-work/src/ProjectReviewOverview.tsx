import { useState } from 'react';
import { RotateCwIcon } from 'lucide-react';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { TextField } from '@umbrine/ui/components/text-field';
import type { ReportingCoveragePeriod } from './api';
import { ProjectReviewOverviewTable } from './ProjectReviewOverviewTable';
import { ReportingDeadlineTime } from './ReportingDeadline';
import {
  useProjectReviewOverview,
  type ProjectReviewOverviewFilter,
  type ProjectReviewSelection,
} from './project-review-overview-query';
import { formatWorkDate, isWorkDate } from './reporting-dates';

const statuses = [
  ['All', 'projectReviewStatusAll'],
  ['NeedsAttention', 'projectReviewNeedsAttention'],
  ['AwaitingApproval', 'awaitingApproval'],
  ['AwaitingResubmission', 'projectReviewAwaitingResubmission'],
  ['MissingReviewer', 'missingReviewer'],
  ['NoSubmissions', 'projectReviewNoSubmissions'],
  ['Reviewed', 'projectReviewReviewed'],
] as const;

export function ProjectReviewOverview({
  organizationSlug,
  scope,
  initialDate,
  initialPeriod = 'Month',
  onOpenProject,
}: {
  organizationSlug: string;
  scope: 'reviewer' | 'organization';
  initialDate?: string;
  initialPeriod?: ReportingCoveragePeriod;
  onOpenProject?: (selection: ProjectReviewSelection) => void;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const [period, setPeriod] = useState(initialPeriod);
  const [date, setDate] = useState(initialDate);
  const [status, setStatus] = useState<ProjectReviewOverviewFilter>('All');
  const [reviewer, setReviewer] = useState<string>();
  const [page, setPage] = useState({ index: 0, size: 25 });
  const overview = useProjectReviewOverview(organizationSlug, scope, {
    period,
    date,
    status,
    reviewerPersonId: reviewer,
    pageIndex: page.index,
    pageSize: page.size,
  });

  function resetPage() {
    setPage((current) => ({ ...current, index: 0 }));
  }

  return (
    <Card size="sm">
      <CardContent className="grid min-w-0 gap-4">
        <CollectionToolbar className="grid grid-cols-2 items-end sm:flex">
          <FieldSelect
            label={t(($) => $.timeSpan)}
            labelSize="sm"
            value={period}
            options={[
              { value: 'Month', label: t(($) => $.projectReviewMonth) },
              { value: 'Week', label: t(($) => $.week) },
            ]}
            onChange={(value) => {
              if (value !== 'Month' && value !== 'Week') return;
              setPeriod(value);
              resetPage();
            }}
          />
          <TextField
            type="date"
            label={t(($) => $.coverageDate)}
            value={date ?? overview.data?.today ?? ''}
            min="0001-01-01"
            max="9999-12-31"
            onChange={(value) => {
              setDate(isWorkDate(value) ? value : undefined);
              resetPage();
            }}
          />
          {scope === 'organization' && (
            <FieldSelect
              label={t(($) => $.projectReviewReviewer)}
              labelSize="sm"
              value={reviewer ?? 'all'}
              options={[
                { value: 'all', label: t(($) => $.projectReviewAllReviewers) },
                ...(overview.data?.reviewers ?? []).map(({ personId, name }) => ({
                  value: personId,
                  label: name,
                })),
              ]}
              onChange={(value) => {
                setReviewer(value && value !== 'all' ? value : undefined);
                resetPage();
              }}
            />
          )}
          <FieldSelect
            label={t(($) => $.projectReviewStatus)}
            labelSize="sm"
            value={status}
            options={statuses.map(([value, key]) => ({ value, label: t(($) => $[key]) }))}
            onChange={(value) => {
              const match = statuses.find(([option]) => option === value);
              if (!match) return;
              setStatus(match[0]);
              resetPage();
            }}
          />
          <Button
            type="button"
            variant="outline"
            className="justify-self-start"
            onClick={() => void overview.refetch()}
            disabled={overview.isFetching}
          >
            <RotateCwIcon aria-hidden="true" />
            {t(($) => $.refreshOversight)}
          </Button>
        </CollectionToolbar>
        <QueryContent state={overview} loading={t(($) => $.projectReviewOverviewLoading)}>
          {({ accounts, projects, startsOn, endsOn, asOf, deadline }) => (
            <>
              <div className="flex flex-wrap gap-x-3 gap-y-1 text-xs text-muted-foreground">
                <p className="m-0">
                  {t(($) => $.datesInView, {
                    start: formatWorkDate(locale, startsOn),
                    end: formatWorkDate(locale, endsOn),
                  })}
                </p>
                {deadline && <ReportingDeadlineTime deadline={deadline} />}
              </div>
              {accounts.map((account) => (
                <ProjectReviewOverviewTable
                  key={account.customerAccountId ?? 'internal'}
                  account={account}
                  projects={projects.items.filter(
                    (project) =>
                      (project.customerAccountId ?? null) === (account.customerAccountId ?? null),
                  )}
                  asOf={asOf}
                  onOpen={
                    onOpenProject &&
                    ((project) =>
                      onOpenProject({
                        projectId: project.projectId,
                        projectName: project.projectName,
                        period,
                        date: date ?? startsOn,
                      }))
                  }
                />
              ))}
              {projects.items.length > 0 ? (
                <CollectionPagination
                  total={Number(projects.totalCount)}
                  pageIndex={Number(projects.pageIndex)}
                  pageSize={page.size}
                  onPageChange={(index) => setPage((current) => ({ ...current, index }))}
                  onPageSizeChange={(size) => setPage({ index: 0, size })}
                />
              ) : (
                <p className="m-0 text-sm text-muted-foreground">
                  {t(($) => $.projectReviewOverviewEmpty)}
                </p>
              )}
            </>
          )}
        </QueryContent>
      </CardContent>
    </Card>
  );
}
