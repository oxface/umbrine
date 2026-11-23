import { CalendarCheckIcon, PlusIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { ActionsMenu } from '@umbrine/ui/components/actions-menu';
import { Button } from '@umbrine/ui/components/button';
import { DropdownMenuItem } from '@umbrine/ui/components/dropdown-menu';
import { QueryContent } from '@umbrine/ui/components/query-content';
import type { ProjectAssignment } from './api';
import { candidateOptions } from './candidate-options';
import { EndAssignment } from './EndAssignment';
import { NewAssignment } from './NewAssignment';
import { ProjectCollection, type ProjectColumn } from './ProjectCollection';
import { useAssignmentCandidates, useProjectAssignments } from './useProjectAssignments';

export function ProjectAssignments({
  organizationSlug,
  projectId,
}: {
  organizationSlug: string;
  projectId: string;
}) {
  const { t } = useTranslation('projects');
  const assignments = useProjectAssignments(organizationSlug, projectId);
  const candidates = useAssignmentCandidates(organizationSlug);
  const [panel, setPanel] = useState<'new' | ProjectAssignment | null>(null);
  const [outcome, setOutcome] = useState<'assignmentAdded' | 'assignmentEnded' | null>(null);

  const people = candidates.isError ? [] : (candidates.data ?? []);
  const options = candidateOptions(people, ({ displayName, slug }) =>
    t(($) => $.personWithAddress, { person: displayName, address: slug }),
  );
  const names = new Map(options.map((person) => [person.value, person.label]));
  const personName = (assignment: ProjectAssignment) =>
    names.get(assignment.personId) ?? t(($) => $.unavailablePerson);

  const columns: ProjectColumn<ProjectAssignment>[] = [
    { id: 'name', header: t(($) => $.person), accessorFn: personName },
    {
      id: 'responsibility',
      header: t(($) => $.responsibility),
      accessorKey: 'responsibility',
      cell: ({ row }) => (
        <span className="whitespace-normal wrap-break-word">{row.original.responsibility}</span>
      ),
    },
    {
      id: 'start',
      header: t(($) => $.startDate),
      accessorKey: 'startsOn',
      cell: ({ row }) => <time dateTime={row.original.startsOn}>{row.original.startsOn}</time>,
    },
    {
      id: 'end',
      header: t(($) => $.endDate),
      accessorFn: (assignment) => assignment.endsOn ?? '',
      cell: ({ row }) =>
        row.original.endsOn ? (
          <time dateTime={row.original.endsOn}>{row.original.endsOn}</time>
        ) : (
          t(($) => $.noEndDate)
        ),
    },
    {
      id: 'actions',
      header: t(($) => $.actions),
      enableSorting: false,
      cell: ({ row }) =>
        row.original.endsOn === null && (
          <div className="flex justify-end">
            <ActionsMenu size="sm" recordName={personName(row.original)}>
              <DropdownMenuItem
                aria-label={t(($) => $.endAssignmentFor, { person: personName(row.original) })}
                aria-description={row.original.responsibility}
                onClick={() => {
                  setOutcome(null);
                  setPanel(row.original);
                }}
              >
                <CalendarCheckIcon aria-hidden="true" />
                {t(($) => $.endAssignment)}
              </DropdownMenuItem>
            </ActionsMenu>
          </div>
        ),
    },
  ];

  return (
    <div className="space-y-4">
      {outcome && (
        <p role="status" className="m-0 text-sm text-muted-foreground">
          {t(($) => $[outcome])}
        </p>
      )}
      <QueryContent state={candidates} loading={t(($) => $.loadingPeople)}>
        {(entries) =>
          entries.length === 0 && (
            <p className="m-0 text-sm text-muted-foreground">{t(($) => $.noPeople)}</p>
          )
        }
      </QueryContent>
      <QueryContent state={assignments} loading={t(($) => $.loadingAssignments)}>
        {(records) => (
          <>
            <ProjectCollection
              columns={columns}
              rows={records}
              label={t(($) => $.assignments)}
              searchLabel={t(($) => $.searchAssignments)}
              empty={t(($) => $.noAssignments)}
              recordLabel={personName}
              command={
                people.length > 0 &&
                !assignments.isError && (
                  <Button
                    onClick={() => {
                      setOutcome(null);
                      setPanel('new');
                    }}
                  >
                    <PlusIcon aria-hidden="true" />
                    {t(($) => $.newAssignment)}
                  </Button>
                )
              }
            />
            {panel === 'new' && (
              <NewAssignment
                organizationSlug={organizationSlug}
                projectId={projectId}
                people={options}
                onClose={() => setPanel(null)}
                onCreated={() => {
                  setOutcome('assignmentAdded');
                  setPanel(null);
                }}
              />
            )}
            {panel && panel !== 'new' && (
              <EndAssignment
                organizationSlug={organizationSlug}
                projectId={projectId}
                assignment={panel}
                person={personName(panel)}
                onClose={() => setPanel(null)}
                onEnded={() => {
                  setOutcome('assignmentEnded');
                  setPanel(null);
                }}
              />
            )}
          </>
        )}
      </QueryContent>
    </div>
  );
}
