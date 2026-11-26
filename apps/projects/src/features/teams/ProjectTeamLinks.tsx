import { Link2Icon, UnlinkIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { ActionsMenu } from '@umbrine/ui/components/actions-menu';
import { Button } from '@umbrine/ui/components/button';
import { DropdownMenuItem } from '@umbrine/ui/components/dropdown-menu';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { teamsApi } from './api';
import { TeamSelectionEditor } from './TeamSelectionEditor';
import { TeamTable } from './TeamTable';
import { useTeamMutation, useTeams, useTeamsForProject } from './useTeams';

export function ProjectTeamLinks({
  organizationSlug,
  projectId,
  canManage,
}: {
  organizationSlug: string;
  projectId: string;
  canManage: boolean;
}) {
  const { t } = useTranslation('projects');
  const [linking, setLinking] = useState(false);
  const linked = useTeamsForProject(organizationSlug, projectId);
  const teams = useTeams(organizationSlug, canManage);
  const link = useTeamMutation(organizationSlug, (id) =>
    teamsApi.linkToProject(organizationSlug, projectId, id),
  );
  const unlink = useTeamMutation(organizationSlug, (id) =>
    teamsApi.unlinkFromProject(organizationSlug, projectId, id),
  );
  const existing = new Set(linked.data?.map((team) => team.id));
  const available = (teams.data ?? []).filter((team) => !existing.has(team.id));

  return (
    <div className="grid gap-3">
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $.teamLinkHelp)}</p>
      {canManage && <ErrorMessage error={teams.error ?? unlink.error} />}
      <QueryContent state={linked} loading={t(($) => $.loadingTeams)}>
        {(records) => (
          <TeamTable
            organizationSlug={organizationSlug}
            teams={records}
            empty={t(($) => $.noProjectTeams)}
            command={
              canManage &&
              available.length > 0 && (
                <Button
                  disabled={unlink.isPending}
                  onClick={() => {
                    link.reset();
                    setLinking(true);
                  }}
                >
                  <Link2Icon aria-hidden="true" />
                  {t(($) => $.linkTeam)}
                </Button>
              )
            }
            rowAction={
              canManage
                ? (team) => (
                    <ActionsMenu size="sm" recordName={team.name}>
                      <DropdownMenuItem
                        aria-label={t(($) => $.unlinkNamedTeam, { name: team.name })}
                        disabled={link.isPending || unlink.isPending}
                        onClick={() => unlink.mutate(team.id)}
                      >
                        <UnlinkIcon aria-hidden="true" />
                        {t(($) => $.unlinkTeam)}
                      </DropdownMenuItem>
                    </ActionsMenu>
                  )
                : undefined
            }
          />
        )}
      </QueryContent>
      {canManage && linking && (
        <TeamSelectionEditor
          title={t(($) => $.linkTeam)}
          label={t(($) => $.teamName)}
          saveLabel={t(($) => $.saveTeamLink)}
          options={available.map((team) => ({ value: team.id, label: team.name }))}
          busy={link.isPending}
          error={link.error}
          onSave={link.mutateAsync}
          onClose={() => setLinking(false)}
        />
      )}
    </div>
  );
}
