import { useState } from 'react';
import { RotateCwIcon } from 'lucide-react';
import { formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Card, CardContent } from '@umbrine/ui/components/card';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ReviewOversightTable } from './ReviewOversightTable';
import { useReviewOversight, type ProjectReviewIssue } from './review-oversight-query';

export function ReviewOversightPanel({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const [issue, setIssue] = useState<ProjectReviewIssue>('All');
  const [page, setPage] = useState({ index: 0, size: 25 });
  const oversight = useReviewOversight(organizationSlug, issue, page);

  return (
    <Card size="sm">
      <CardContent className="grid gap-4">
        <CollectionToolbar className="items-end justify-between">
          <FieldSelect
            label={t(($) => $.reviewIssue)}
            labelSize="sm"
            value={issue}
            options={[
              { value: 'All', label: t(($) => $.allReviewIssues) },
              { value: 'Pending', label: t(($) => $.awaitingApproval) },
              { value: 'MissingReviewer', label: t(($) => $.missingReviewer) },
              {
                value: 'AwaitingReviewerDesignation',
                label: t(($) => $.awaitingReviewerDesignation),
              },
            ]}
            onChange={(value) => {
              if (
                value !== 'All' &&
                value !== 'Pending' &&
                value !== 'MissingReviewer' &&
                value !== 'AwaitingReviewerDesignation'
              )
                return;
              setIssue(value);
              setPage((current) => ({ ...current, index: 0 }));
            }}
          />
          <Button
            type="button"
            variant="outline"
            onClick={() => void oversight.refetch()}
            disabled={oversight.isFetching}
          >
            <RotateCwIcon aria-hidden="true" />
            {t(($) => $.refreshOversight)}
          </Button>
        </CollectionToolbar>
        <QueryContent state={oversight} loading={t(($) => $.oversightLoading)}>
          {({
            asOf,
            pendingEntries,
            projectsWithPendingEntries,
            projectsWithoutReviewer,
            projectsAwaitingReviewerDesignation,
            projects,
          }) => {
            const totals = [
              ['pendingApprovals', pendingEntries],
              ['projectsWithPendingEntries', projectsWithPendingEntries],
              ['projectsWithoutReviewer', projectsWithoutReviewer],
              ['projectsAwaitingReviewerDesignation', projectsAwaitingReviewerDesignation],
            ] as const;

            return (
              <>
                <dl
                  aria-label={t(($) => $.oversightTotals)}
                  className="m-0 grid gap-3 rounded-lg bg-muted/50 p-3 text-sm sm:grid-cols-2 lg:grid-cols-4"
                >
                  {totals.map(([label, value]) => (
                    <div key={label}>
                      <dt className="text-muted-foreground">{t(($) => $[label])}</dt>
                      <dd className="m-0 text-base font-semibold tabular-nums">
                        {formatNumber(Number(value), locale)}
                      </dd>
                    </div>
                  ))}
                </dl>
                {projects.items.length > 0 ? (
                  <>
                    <ReviewOversightTable projects={projects.items} asOf={asOf} />
                    <CollectionPagination
                      total={Number(projects.totalCount)}
                      pageIndex={Number(projects.pageIndex)}
                      pageSize={page.size}
                      onPageChange={(index) => setPage((current) => ({ ...current, index }))}
                      onPageSizeChange={(size) => setPage({ index: 0, size })}
                    />
                  </>
                ) : (
                  <p className="m-0 text-sm text-muted-foreground">
                    {t(($) => $[issue === 'All' ? 'noProjectsNeedAttention' : 'noReviewIssues'])}
                  </p>
                )}
              </>
            );
          }}
        </QueryContent>
      </CardContent>
    </Card>
  );
}
