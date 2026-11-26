import { PlusIcon, UserMinusIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { ActionsMenu } from '@umbrine/ui/components/actions-menu';
import { Button } from '@umbrine/ui/components/button';
import { DropdownMenuItem } from '@umbrine/ui/components/dropdown-menu';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { candidateOptions } from '../projects/candidate-options';
import { ProjectCollection, type ProjectColumn } from '../projects/ProjectCollection';
import { useAssignmentCandidates } from '../projects/useProjectAssignments';
import { teamsApi, type ProjectTeamDetail, type ProjectTeamMember } from './api';
import { TeamSelectionEditor } from './TeamSelectionEditor';
import { useTeamMutation } from './useTeams';

export function TeamRoster({
  organizationSlug,
  team,
  canManage,
}: {
  organizationSlug: string;
  team: ProjectTeamDetail;
  canManage: boolean;
}) {
  const { t } = useTranslation('projects');
  const [adding, setAdding] = useState(false);
  const people = useAssignmentCandidates(organizationSlug, canManage);
  const add = useTeamMutation(organizationSlug, (id) =>
    teamsApi.addMember(organizationSlug, team.id, id),
  );
  const remove = useTeamMutation(organizationSlug, (id) =>
    teamsApi.removeMember(organizationSlug, team.id, id),
  );
  const unavailable = t(($) => $.unavailablePerson);
  const disambiguate = ({ displayName, slug }: { displayName: string; slug: string }) =>
    t(($) => $.personWithAddress, { person: displayName, address: slug });
  const rosterLabels = new Map(
    candidateOptions(
      team.members.map((member) => ({
        id: member.id,
        displayName: member.displayName ?? unavailable,
        slug: member.slug ?? member.id,
      })),
      disambiguate,
    ).map(({ value, label }) => [value, label]),
  );
  const options = candidateOptions(people.data ?? [], disambiguate).filter(
    (person) => !rosterLabels.has(person.value),
  );
  const name = (member: ProjectTeamMember) => rosterLabels.get(member.id) ?? unavailable;
  const columns: ProjectColumn<ProjectTeamMember>[] = [
    { id: 'name', header: t(($) => $.person), accessorFn: name },
  ];
  if (canManage) {
    columns.push({
      id: 'actions',
      header: t(($) => $.actions),
      enableSorting: false,
      cell: ({ row }) => (
        <div className="flex justify-end">
          <ActionsMenu size="sm" recordName={name(row.original)}>
            <DropdownMenuItem
              aria-label={t(($) => $.removeTeamMemberNamed, { name: name(row.original) })}
              disabled={add.isPending || remove.isPending}
              onClick={() => remove.mutate(row.original.id)}
            >
              <UserMinusIcon aria-hidden="true" />
              {t(($) => $.removeTeamMember)}
            </DropdownMenuItem>
          </ActionsMenu>
        </div>
      ),
    });
  }

  return (
    <div className="grid gap-3">
      {canManage && (
        <QueryContent state={people} loading={t(($) => $.loadingPeople)}>
          {() =>
            options.length === 0 && (
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $.noAvailableTeamMembers)}
              </p>
            )
          }
        </QueryContent>
      )}
      <ErrorMessage error={remove.error} />
      <ProjectCollection
        columns={columns}
        rows={team.members}
        label={t(($) => $.teamMembers)}
        searchLabel={t(($) => $.searchTeamMembers)}
        empty={t(($) => $.noTeamMembers)}
        recordLabel={name}
        command={
          canManage &&
          people.isSuccess &&
          options.length > 0 && (
            <Button
              disabled={remove.isPending}
              onClick={() => {
                add.reset();
                setAdding(true);
              }}
            >
              <PlusIcon aria-hidden="true" />
              {t(($) => $.addTeamMember)}
            </Button>
          )
        }
      />
      {canManage && adding && (
        <TeamSelectionEditor
          title={t(($) => $.addTeamMember)}
          label={t(($) => $.person)}
          saveLabel={t(($) => $.addMember)}
          options={options}
          busy={add.isPending}
          error={add.error}
          onSave={add.mutateAsync}
          onClose={() => setAdding(false)}
        />
      )}
    </div>
  );
}
