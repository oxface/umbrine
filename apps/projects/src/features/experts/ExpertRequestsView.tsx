import { ContextHelp } from '@umbrine/app-shell/help';
import { Link } from '@tanstack/react-router';
import { PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { buttonVariants } from '@umbrine/ui/components/button';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ProjectCollection, type ProjectColumn } from '../projects/ProjectCollection';
import type { ExpertRequestSummary } from './api';
import { useExpertRequests } from './useExpertRequests';

export function ExpertRequestsView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('projects');
  const requests = useExpertRequests(organizationSlug);
  const columns: ProjectColumn<ExpertRequestSummary>[] = [
    { id: 'name', header: t(($) => $.expertRequestTitle), accessorKey: 'title' },
    { id: 'startsOn', header: t(($) => $.startDate), accessorKey: 'startsOn' },
    { id: 'endsOn', header: t(($) => $.endDate), accessorKey: 'endsOn' },
    {
      id: 'status',
      header: t(($) => $.expertRequestStatus),
      accessorFn: (row) =>
        t(
          ($) =>
            $[
              row.isOpportunityClosed
                ? 'expertOpportunityClosed'
                : row.isCancelled
                  ? 'expertRequestCancelled'
                  : row.isOpportunity
                    ? 'expertOpportunityPublished'
                    : 'expertRequestOpen'
            ],
        ),
    },
  ];

  return (
    <PageLayout>
      <div className="flex flex-wrap items-center gap-2">
        <h1 className="m-0">{t(($) => $.expertRequests)}</h1>
        <ContextHelp
          article="projects/expert-requests"
          section="invite"
          label={t(($) => $.expertRequests)}
        />
      </div>
      <QueryContent state={requests} loading={t(($) => $.loadingExpertRequests)}>
        {(records) => (
          <ProjectCollection
            columns={columns}
            rows={records}
            label={t(($) => $.expertRequests)}
            searchLabel={t(($) => $.searchExpertRequests)}
            empty={t(($) => $.noExpertRequests)}
            recordLabel={(record) => record.title}
            recordLink={(record) => (
              <Link
                to="/organizations/$organizationSlug/expert-requests/$requestId"
                params={{ organizationSlug, requestId: record.id }}
              />
            )}
            command={
              <Link
                to="/organizations/$organizationSlug/expert-requests/new"
                params={{ organizationSlug }}
                className={buttonVariants()}
              >
                <PlusIcon aria-hidden="true" />
                {t(($) => $.newExpertRequest)}
              </Link>
            }
          />
        )}
      </QueryContent>
    </PageLayout>
  );
}
