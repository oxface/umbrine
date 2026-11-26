import { Link } from '@tanstack/react-router';
import type { ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { ProjectCollection, type ProjectColumn } from '../projects/ProjectCollection';
import type { ProjectTeam } from './api';

export function TeamTable({
  organizationSlug,
  teams,
  empty,
  command,
  rowAction,
}: {
  organizationSlug: string;
  teams: ProjectTeam[];
  empty: string;
  command?: ReactNode;
  rowAction?: (team: ProjectTeam) => ReactNode;
}) {
  const { t } = useTranslation('projects');
  const columns: ProjectColumn<ProjectTeam>[] = [
    { id: 'name', accessorKey: 'name', header: t(($) => $.teamName) },
  ];
  if (rowAction) {
    columns.push({
      id: 'actions',
      header: t(($) => $.actions),
      enableSorting: false,
      cell: ({ row }) => <div className="flex justify-end">{rowAction(row.original)}</div>,
    });
  }

  return (
    <ProjectCollection
      columns={columns}
      rows={teams}
      label={t(($) => $.teams)}
      searchLabel={t(($) => $.searchTeams)}
      empty={empty}
      recordLabel={(team) => team.name}
      recordLink={(team) => (
        <Link
          to="/organizations/$organizationSlug/teams/$teamId"
          params={{ organizationSlug, teamId: team.id }}
        />
      )}
      command={command}
    />
  );
}
