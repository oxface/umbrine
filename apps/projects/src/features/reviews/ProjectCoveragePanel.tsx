import { useState } from 'react';
import { ApiError } from '@umbrine/api-client';
import { useLocale, useTranslation } from '@umbrine/i18n';
import {
  formatWorkDate,
  ReportingDeadlineTime,
  type ReportingCoveragePeriod,
} from '@umbrine/time-reporting-work';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { Button } from '@umbrine/ui/components/button';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { TextField } from '@umbrine/ui/components/text-field';
import { ProjectCoverageTable } from './ProjectCoverageTable';
import { useProjectReportingCoverage } from './project-coverage-query';

export function ProjectCoveragePanel({
  organizationSlug,
  initialDate,
}: {
  organizationSlug: string;
  initialDate: string;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const [period, setPeriod] = useState<ReportingCoveragePeriod>('Month');
  const [date, setDate] = useState(initialDate);
  const [projectId, setProjectId] = useState<string>();
  const [page, setPage] = useState({ index: 0, size: 25 });
  const coverage = useProjectReportingCoverage(organizationSlug, period, date, projectId, page);
  const projects = coverage.data?.projects ?? [];
  const projectUnavailable = coverage.error instanceof ApiError && coverage.error.status === 404;

  function resetPage() {
    setPage((current) => ({ ...current, index: 0 }));
  }

  return (
    <Card size="sm">
      <CardContent className="grid gap-3">
        <CollectionToolbar className="items-end">
          <FieldSelect
            label={t(($) => $.project)}
            labelSize="sm"
            value={projectId ?? coverage.data?.projectId ?? ''}
            options={projects.map((project) => ({ value: project.id, label: project.name }))}
            disabled={!projects.length}
            onChange={(value) => {
              setProjectId(value || undefined);
              resetPage();
            }}
          />
          <FieldSelect
            label={t(($) => $.timeSpan)}
            labelSize="sm"
            value={period}
            options={[
              { value: 'Month', label: t(($) => $.month) },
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
            value={date}
            min="0001-01-01"
            max="9999-12-31"
            onChange={(value) => {
              setDate(value || initialDate);
              resetPage();
            }}
          />
          {projectUnavailable && (
            <Button
              type="button"
              variant="outline"
              onClick={() => {
                setProjectId(undefined);
                resetPage();
              }}
            >
              {t(($) => $.resetProjectCoverage)}
            </Button>
          )}
        </CollectionToolbar>
        <QueryContent state={coverage} loading={t(($) => $.coverageLoading)}>
          {({ startsOn, endsOn, people, deadline, totals, projectId: activeProject }) =>
            activeProject ? (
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
                <p className="m-0 text-sm text-muted-foreground">
                  {t(($) => $.projectCoverageScope)}
                </p>
                {people.items.length > 0 ? (
                  <>
                    <ProjectCoverageTable
                      people={people.items}
                      totals={totals}
                      hasDeadline={Boolean(deadline)}
                    />
                    <CollectionPagination
                      total={Number(people.totalCount)}
                      pageIndex={Number(people.pageIndex)}
                      pageSize={page.size}
                      onPageChange={(index) => setPage((current) => ({ ...current, index }))}
                      onPageSizeChange={(size) => setPage({ index: 0, size })}
                    />
                  </>
                ) : (
                  <p className="m-0 text-sm text-muted-foreground">
                    {t(($) => $.projectCoverageNoPeople)}
                  </p>
                )}
              </>
            ) : (
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $.reviewAccessRequired)}
              </p>
            )
          }
        </QueryContent>
      </CardContent>
    </Card>
  );
}
