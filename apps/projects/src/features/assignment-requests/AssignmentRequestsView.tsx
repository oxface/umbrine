import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs } from '@umbrine/ui/components/record-tabs';
import { projectAccess } from '../projects/project-access';
import { ProjectCollection, type ProjectColumn } from '../projects/ProjectCollection';
import { useAssignmentCandidates } from '../projects/useProjectAssignments';
import { useProjectPermissions } from '../projects/useProjectPermissions';
import type { AssignmentRequest } from './api';
import { AssignmentRequestDecision } from './AssignmentRequestDecision';
import { useAssignmentRequests } from './useAssignmentRequests';

export function AssignmentRequestsView({
  organizationSlug,
  requestedId,
  onClearRequest,
}: {
  organizationSlug: string;
  requestedId?: string;
  onClearRequest: () => void;
}) {
  const { t } = useTranslation('projects');
  const { canManageAssignments } = projectAccess(useProjectPermissions(organizationSlug));
  const requests = useAssignmentRequests(organizationSlug, canManageAssignments);
  const people = useAssignmentCandidates(organizationSlug, canManageAssignments);
  const [selectedId, setSelectedId] = useState<string>();
  const selected = requests.data?.find(
    (request) => request.id === (selectedId ?? requestedId) && request.status === 'Pending',
  );
  const names = new Map(people.data?.map((person) => [person.id, person.displayName]));
  const personName = (request: AssignmentRequest) =>
    names.get(request.personId) ?? t(($) => $.unavailablePerson);
  const columns: ProjectColumn<AssignmentRequest>[] = [
    { id: 'name', header: t(($) => $.person), accessorFn: personName },
    { id: 'date', header: t(($) => $.requestWorkDate), accessorKey: 'workDate' },
    {
      id: 'description',
      header: t(($) => $.requestWorkDescription),
      accessorKey: 'description',
      cell: ({ row }) => (
        <span className="whitespace-pre-wrap wrap-break-word">{row.original.description}</span>
      ),
    },
    {
      id: 'status',
      header: t(($) => $.requestStatus),
      accessorFn: (row) => t(($) => $.assignmentRequestStatus[row.status]),
      cell: ({ row }) => (
        <Badge variant="secondary">
          {t(($) => $.assignmentRequestStatus[row.original.status])}
        </Badge>
      ),
    },
  ];
  const pendingColumns: ProjectColumn<AssignmentRequest>[] = [
    ...columns,
    {
      id: 'actions',
      header: t(($) => $.actions),
      enableSorting: false,
      cell: ({ row }) => (
        <Button
          size="sm"
          variant="outline"
          aria-label={t(($) => $.reviewNamedAssignmentRequest, { name: personName(row.original) })}
          onClick={() => setSelectedId(row.original.id)}
        >
          {t(($) => $.reviewAssignmentRequest)}
        </Button>
      ),
    },
  ];

  return (
    <PageLayout>
      <h1 className="m-0">{t(($) => $.assignmentRequests)}</h1>
      {canManageAssignments && (
        <QueryContent state={requests} loading={t(($) => $.loadingAssignmentRequests)}>
          {(rows) => (
            <RecordTabs
              label={t(($) => $.assignmentRequests)}
              items={[
                {
                  value: 'pending',
                  label: t(($) => $.assignmentRequestStatus.Pending),
                  content: (
                    <ProjectCollection
                      columns={pendingColumns}
                      rows={rows.filter((row) => row.status === 'Pending')}
                      label={t(($) => $.assignmentRequests)}
                      searchLabel={t(($) => $.searchAssignmentRequests)}
                      empty={t(($) => $.noPendingAssignmentRequests)}
                      recordLabel={personName}
                      initialSorting={[{ id: 'date', desc: true }]}
                    />
                  ),
                },
                {
                  value: 'history',
                  label: t(($) => $.assignmentRequestHistory),
                  content: (
                    <ProjectCollection
                      columns={columns}
                      rows={rows.filter((row) => row.status !== 'Pending')}
                      label={t(($) => $.assignmentRequestHistory)}
                      searchLabel={t(($) => $.searchAssignmentRequests)}
                      empty={t(($) => $.noAssignmentRequests)}
                      recordLabel={personName}
                      initialSorting={[{ id: 'date', desc: true }]}
                    />
                  ),
                },
              ]}
            />
          )}
        </QueryContent>
      )}
      {selected && canManageAssignments && (
        <AssignmentRequestDecision
          request={selected}
          requester={personName(selected)}
          organizationSlug={organizationSlug}
          onClose={() => {
            setSelectedId(undefined);
            if (requestedId) onClearRequest();
          }}
        />
      )}
    </PageLayout>
  );
}
