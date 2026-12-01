import { ContextHelp } from '@umbrine/app-shell/help';
import { Link } from '@tanstack/react-router';
import { ArrowLeftIcon, PencilIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs, type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { ProjectCollection, type ProjectColumn } from '../projects/ProjectCollection';
import { projectAccess } from '../projects/project-access';
import { useProjectPermissions } from '../projects/useProjectPermissions';
import type { ProjectTeam, TeamProject } from './api';
import { TeamNameEditor } from './TeamNameEditor';
import { TeamRoster } from './TeamRoster';
import { useTeam } from './useTeams';

export function TeamView({
  organizationSlug,
  teamId,
  sections,
}: {
  organizationSlug: string;
  teamId: string;
  sections: RecordSectionControl;
}) {
  const { t } = useTranslation('projects');
  const team = useTeam(organizationSlug, teamId);
  const { canManageAssignments } = projectAccess(useProjectPermissions(organizationSlug));
  const [renaming, setRenaming] = useState<ProjectTeam>();

  const projectColumns: ProjectColumn<TeamProject>[] = [
    { id: 'name', header: t(($) => $.projectName), accessorKey: 'name' },
  ];
  return (
    <PageLayout>
      <Link
        to="/organizations/$organizationSlug/teams"
        params={{ organizationSlug }}
        className="inline-flex min-h-9 w-fit items-center gap-2 text-sm text-muted-foreground hover:text-foreground"
      >
        <ArrowLeftIcon aria-hidden="true" className="size-4" />
        {t(($) => $.teams)}
      </Link>
      <QueryContent state={team} loading={t(($) => $.loadingTeams)}>
        {(record) => (
          <div className="grid gap-6">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <div className="flex flex-wrap items-center gap-2">
                <h1 className="m-0 min-w-0 wrap-break-word">{record.name}</h1>
                <ContextHelp
                  article="projects/teams"
                  section="roster"
                  label={t(($) => $.teamSections)}
                />
              </div>
              {canManageAssignments && (
                <Button size="sm" variant="outline" onClick={() => setRenaming(record)}>
                  <PencilIcon aria-hidden="true" />
                  {t(($) => $.renameTeam)}
                </Button>
              )}
            </div>
            <RecordTabs
              label={t(($) => $.teamSections)}
              keepMounted
              {...sections}
              items={[
                {
                  value: 'members',
                  label: t(($) => $.teamMembers),
                  content: (
                    <TeamRoster
                      organizationSlug={organizationSlug}
                      team={record}
                      canManage={canManageAssignments}
                    />
                  ),
                },
                {
                  value: 'projects',
                  label: t(($) => $.teamProjects),
                  content: (
                    <ProjectCollection
                      columns={projectColumns}
                      rows={record.projects}
                      label={t(($) => $.teamProjects)}
                      searchLabel={t(($) => $.searchProjects)}
                      empty={t(($) => $.noTeamProjects)}
                      recordLabel={(project) => project.name}
                      recordLink={(project) => (
                        <Link
                          to="/organizations/$organizationSlug/projects/$projectId"
                          params={{ organizationSlug, projectId: project.id }}
                          search={{ tab: 'teams' }}
                        />
                      )}
                    />
                  ),
                },
              ]}
            />
          </div>
        )}
      </QueryContent>
      {canManageAssignments && renaming && (
        <TeamNameEditor
          organizationSlug={organizationSlug}
          team={renaming}
          onClose={() => setRenaming(undefined)}
          onSaved={() => setRenaming(undefined)}
        />
      )}
    </PageLayout>
  );
}
