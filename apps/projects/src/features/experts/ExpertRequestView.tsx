import { ContextHelp } from '@umbrine/app-shell/help';
import { ExpertOpportunityPanel } from './ExpertOpportunityPanel';
import { Link } from '@tanstack/react-router';
import { ArrowLeftIcon } from 'lucide-react';
import { useState } from 'react';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { projectAccess } from '../projects/project-access';
import { ProjectCollection, type ProjectColumn } from '../projects/ProjectCollection';
import { useProjectPermissions } from '../projects/useProjectPermissions';
import { AssignExpertEditor } from './AssignExpertEditor';
import { expertsApi, type ExpertInvitation } from './api';
import { useExpertRequest, useExpertRequestMutation } from './useExpertRequests';

const statusLabels = {
  Pending: 'expertResponsePending',
  Accepted: 'expertResponseAccepted',
  Declined: 'expertResponseDeclined',
} as const;

export function ExpertRequestView({
  organizationSlug,
  requestId,
}: {
  organizationSlug: string;
  requestId: string;
}) {
  const { t } = useTranslation('projects');
  const locale = useLocale();
  const request = useExpertRequest(organizationSlug, requestId);
  const { canManageAssignments } = projectAccess(useProjectPermissions(organizationSlug));
  const [assigning, setAssigning] = useState<ExpertInvitation>();
  const [cancelling, setCancelling] = useState(false);
  const cancel = useExpertRequestMutation(organizationSlug, () =>
    expertsApi.cancel(organizationSlug, requestId),
  );

  return (
    <PageLayout>
      <Link
        to="/organizations/$organizationSlug/expert-requests"
        params={{ organizationSlug }}
        className="inline-flex min-h-9 w-fit items-center gap-2 text-sm text-muted-foreground hover:text-foreground"
      >
        <ArrowLeftIcon aria-hidden="true" className="size-4" />
        {t(($) => $.expertRequests)}
      </Link>
      <QueryContent state={request} loading={t(($) => $.loadingExpertRequests)}>
        {(record) => {
          const columns: ProjectColumn<ExpertInvitation>[] = [
            { id: 'name', header: t(($) => $.person), accessorKey: 'displayName' },
            {
              id: 'status',
              header: t(($) => $.expertRequestStatus),
              accessorFn: (row) =>
                t(
                  ($) =>
                    $[
                      record.isCancelled && row.status === 'Pending'
                        ? 'expertResponseClosed'
                        : statusLabels[row.status]
                    ],
                ),
            },
            {
              id: 'assignment',
              header: t(($) => $.assignments),
              enableSorting: false,
              cell: ({ row: { original } }) =>
                original.projectAssignmentId ? (
                  <span>{t(($) => $.expertAssignmentCreated)}</span>
                ) : canManageAssignments &&
                  !record.isCancelled &&
                  original.status === 'Accepted' ? (
                  <Button
                    size="sm"
                    variant="outline"
                    aria-label={t(($) => $.assignNamedExpert, { name: original.displayName })}
                    onClick={() => setAssigning(original)}
                  >
                    {t(($) => $.assignExpert)}
                  </Button>
                ) : null,
            },
          ];

          return (
            <div className="grid min-w-0 gap-6">
              <div className="flex flex-wrap items-start justify-between gap-3">
                <div className="min-w-0">
                  <div className="flex flex-wrap items-center gap-2">
                    <h1 className="m-0 wrap-break-word">{record.title}</h1>
                    <ContextHelp
                      article="projects/expert-requests"
                      section="respond"
                      label={t(($) => $.expertRequests)}
                    />
                  </div>
                  <p className="m-0 mt-1 text-sm text-muted-foreground">
                    {t(
                      ($) =>
                        $[
                          record.opportunity?.isClosed
                            ? 'expertOpportunityClosed'
                            : record.isCancelled
                              ? 'expertRequestCancelled'
                              : record.opportunity
                                ? 'expertOpportunityPublished'
                                : 'expertRequestOpen'
                        ],
                    )}
                  </p>
                </div>
                {!record.isCancelled && !record.opportunity && (
                  <Button
                    size="sm"
                    variant="outline"
                    onClick={() => {
                      cancel.reset();
                      setCancelling(true);
                    }}
                  >
                    {t(($) => $.cancelExpertRequest)}
                  </Button>
                )}
              </div>
              <dl className="m-0 grid gap-4 rounded-xl border border-border bg-card p-4 sm:grid-cols-2">
                <div>
                  <dt className="text-sm text-muted-foreground">{t(($) => $.startDate)}</dt>
                  <dd className="m-0">
                    <time dateTime={record.startsOn}>{record.startsOn}</time>
                  </dd>
                </div>
                <div>
                  <dt className="text-sm text-muted-foreground">{t(($) => $.endDate)}</dt>
                  <dd className="m-0">
                    <time dateTime={record.endsOn}>{record.endsOn}</time>
                  </dd>
                </div>
                {record.expectedEffort && (
                  <div className="sm:col-span-2">
                    <dt className="text-sm text-muted-foreground">
                      {t(($) => $.expertExpectedEffort)}
                    </dt>
                    <dd className="m-0">
                      {t(
                        ($) =>
                          $[
                            record.expectedEffort?.cadence === 'Weekly'
                              ? 'expertEffortWeekly'
                              : 'expertEffortTotal'
                          ],
                        {
                          duration: new Intl.NumberFormat(locale, {
                            style: 'unit',
                            unit: 'hour',
                            unitDisplay: 'long',
                            maximumFractionDigits: 20,
                          }).format(Number(record.expectedEffort.hours)),
                        },
                      )}
                    </dd>
                  </div>
                )}
                {record.criteria.technologies.length > 0 && (
                  <div className="sm:col-span-2">
                    <dt className="text-sm text-muted-foreground">{t(($) => $.expertCriteria)}</dt>
                    <dd className="m-0 wrap-break-word">
                      {[
                        record.criteria.technologies.join(', '),
                        record.criteria.deploymentContext,
                        record.criteria.preferredProvider &&
                          t(($) => $.expertPreferredProviderValue, {
                            provider: record.criteria.preferredProvider,
                          }),
                      ]
                        .filter(Boolean)
                        .join(' · ')}
                    </dd>
                  </div>
                )}
                <div className="sm:col-span-2">
                  <dt className="text-sm text-muted-foreground">
                    {t(($) => $.expertRequestDescription)}
                  </dt>
                  <dd className="m-0 wrap-break-word whitespace-pre-wrap">{record.description}</dd>
                </div>
              </dl>
              {record.opportunity && (
                <ExpertOpportunityPanel
                  organizationSlug={organizationSlug}
                  requestId={requestId}
                  opportunity={record.opportunity}
                  startsOn={record.startsOn}
                  endsOn={record.endsOn}
                />
              )}
              <ProjectCollection
                columns={columns}
                rows={record.invitations}
                label={t(
                  ($) =>
                    $[record.opportunity ? 'expertConfirmedParticipants' : 'expertInvitations'],
                )}
                searchLabel={t(($) => $.filterExpertsByName)}
                empty={t(
                  ($) => $[record.opportunity ? 'expertNoParticipants' : 'noExpertInvitations'],
                )}
                recordLabel={(invite) => invite.displayName}
              />
              {!record.isCancelled && assigning && (
                <AssignExpertEditor
                  organizationSlug={organizationSlug}
                  requestId={requestId}
                  invitation={assigning}
                  onClose={() => setAssigning(undefined)}
                />
              )}
              {!record.isCancelled && cancelling && (
                <RecordPanel
                  title={t(($) => $.cancelExpertRequest)}
                  description={t(($) => $.cancelExpertRequestHelp)}
                  busy={cancel.isPending}
                  onClose={() => setCancelling(false)}
                >
                  <ErrorMessage error={cancel.error} />
                  <Button
                    variant="destructive"
                    disabled={cancel.isPending}
                    onClick={() =>
                      cancel.mutate(undefined, { onSuccess: () => setCancelling(false) })
                    }
                  >
                    {t(($) => $.confirmCancelExpertRequest)}
                  </Button>
                </RecordPanel>
              )}
            </div>
          );
        }}
      </QueryContent>
    </PageLayout>
  );
}
