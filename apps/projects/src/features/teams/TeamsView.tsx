import { ContextHelp } from '@umbrine/app-shell/help';
import { useNavigate } from '@tanstack/react-router';
import { PlusIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { projectAccess } from '../projects/project-access';
import { useProjectPermissions } from '../projects/useProjectPermissions';
import { TeamNameEditor } from './TeamNameEditor';
import { TeamTable } from './TeamTable';
import { useTeams } from './useTeams';

export function TeamsView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('projects');
  const navigate = useNavigate();
  const teams = useTeams(organizationSlug);
  const { canManageAssignments } = projectAccess(useProjectPermissions(organizationSlug));
  const [creating, setCreating] = useState(false);

  return (
    <PageLayout>
      <div className="flex flex-wrap items-center gap-2">
        <h1 className="m-0">{t(($) => $.teams)}</h1>
        <ContextHelp article="projects/teams" section="roster" label={t(($) => $.teams)} />
      </div>
      <QueryContent state={teams} loading={t(($) => $.loadingTeams)}>
        {(records) => (
          <TeamTable
            organizationSlug={organizationSlug}
            teams={records}
            empty={t(($) => $.noTeams)}
            command={
              canManageAssignments && (
                <Button onClick={() => setCreating(true)}>
                  <PlusIcon aria-hidden="true" />
                  {t(($) => $.newTeam)}
                </Button>
              )
            }
          />
        )}
      </QueryContent>
      {canManageAssignments && creating && (
        <TeamNameEditor
          organizationSlug={organizationSlug}
          onClose={() => setCreating(false)}
          onSaved={(team) => {
            setCreating(false);
            void navigate({
              to: '/organizations/$organizationSlug/teams/$teamId',
              params: { organizationSlug, teamId: team.id },
              ignoreBlocker: true,
            });
          }}
        />
      )}
    </PageLayout>
  );
}
