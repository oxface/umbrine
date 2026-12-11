import { ContextHelp } from '@umbrine/app-shell/help';
import { Navigate, Link } from '@tanstack/react-router';
import { RoadmapHeading } from '../roadmap/RoadmapHeading';
import { RoadmapArchive } from '../roadmap/RoadmapArchive';
import { RoadmapNavigation } from '../roadmap/RoadmapNavigation';
import { RoadmapWorkspace } from '../roadmap/RoadmapWorkspace';
import { useQuery } from '@tanstack/react-query';
import { useEffect } from 'react';
import { LockKeyholeIcon, RefreshCwIcon, BookOpenIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { sharedRoadmapsApi } from './api';
import { useMentoringAccess } from './useMentoringAccess';
import { useSharedReadGuard } from './useSharedReadGuard';
import { ParticipantList } from './ParticipantList';

export function SharedRoadmapView({
  organizationSlug,
  personSlug,
  sections,
  objectiveSlug,
  roadmapId,
  showHistory = false,
}: {
  organizationSlug: string;
  personSlug: string;
  sections: RecordSectionControl;
  objectiveSlug?: string;
  roadmapId?: string;
  showHistory?: boolean;
}) {
  const { t } = useTranslation('mentoring');
  const { t: xpText } = useTranslation('experience');
  const access = useMentoringAccess(organizationSlug);
  const { lost, revoke, retry } = useSharedReadGuard(access.userId, organizationSlug, personSlug);
  const query = useQuery({
    queryKey: [
      'growth-shared',
      access.userId,
      organizationSlug,
      personSlug,
      'workspace',
      roadmapId,
      ...(roadmapId ? [] : [objectiveSlug]),
    ],
    staleTime: 0,
    refetchOnMount: 'always',
    queryFn: async () => {
      const selected =
        !roadmapId && objectiveSlug
          ? (await sharedRoadmapsApi.objective(organizationSlug, personSlug, objectiveSlug))
              .roadmapId
          : roadmapId;
      return sharedRoadmapsApi.workspace(organizationSlug, personSlug, selected);
    },
    enabled: access.shared && !lost,
    meta: { errorDisplay: 'inline' },
  });
  useEffect(() => {
    if (access.query.isSuccess && !access.shared && query.data) revoke();
  }, [access.query.isSuccess, access.shared, query.data, revoke]);
  return (
    <div className="space-y-6">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
        <div className="min-w-0 flex-1">
          <div className="flex items-start gap-2">
            <h1>{t(($) => $.sharedRoadmaps)}</h1>
            <ContextHelp
              label={t(($) => $.sharedRoadmaps)}
              article="growth/mentoring"
              section="shared-work"
            />
          </div>
          <p>{t(($) => $.readOnlyHelp)}</p>
        </div>
        <div className="flex flex-wrap items-center gap-3">
          {access.read &&
            !lost &&
            query.data?.participants.some(
              (participant) => participant.userId === access.userId && participant.isAvailable,
            ) && (
              <Button
                variant="outline"
                render={
                  <Link
                    to="/organizations/$organizationSlug/experience"
                    params={{ organizationSlug }}
                    search={{ person: personSlug }}
                  />
                }
              >
                <BookOpenIcon aria-hidden="true" />
                {xpText(($) => $.title)}
              </Button>
            )}
          <Badge variant="secondary">
            <LockKeyholeIcon aria-hidden="true" className="mr-1 size-3" />
            {t(($) => $.readOnly)}
          </Badge>
          {access.shared && !lost && !showHistory && (
            <Button
              variant="outline"
              disabled={query.isFetching}
              onClick={() => void query.refetch()}
            >
              <RefreshCwIcon aria-hidden="true" />
              {t(($) => $.refresh)}
            </Button>
          )}
        </div>
      </div>
      <ErrorMessage error={access.query.error} />
      {!access.query.isPending && !access.query.error && !access.shared && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {lost && access.shared && (
        <div className="space-y-3">
          <p role="alert">{t(($) => $.accessLost)}</p>
          <Button variant="outline" onClick={retry}>
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $.refresh)}
          </Button>
        </div>
      )}
      {access.shared && !lost && (
        <RoadmapNavigation
          organizationSlug={organizationSlug}
          sharedPersonSlug={personSlug}
          history={showHistory}
        />
      )}
      {access.shared && !lost && showHistory && (
        <QueryContent
          state={{ ...query, data: query.isFetchedAfterMount ? query.data : undefined }}
          loading={t(($) => $.loading)}
        >
          {(workspace) => (
            <>
              <h2>{t(($) => $.sharedWith, { name: workspace.displayName })}</h2>
              <RoadmapArchive
                organizationSlug={organizationSlug}
                sharedPersonSlug={personSlug}
                userId={access.userId}
              />
            </>
          )}
        </QueryContent>
      )}
      {access.shared && !lost && !showHistory && (
        <QueryContent
          state={{ ...query, data: query.isFetchedAfterMount ? query.data : undefined }}
          loading={t(($) => $.loading)}
        >
          {(workspace) =>
            workspace.roadmap && !roadmapId ? (
              <Navigate
                to="/organizations/$organizationSlug/shared-roadmaps/$personSlug"
                params={{ organizationSlug, personSlug }}
                search={{
                  roadmap: workspace.roadmap.id,
                  objective: objectiveSlug,
                  tab: sections.value,
                }}
                replace
              />
            ) : (
              <>
                <h2>{t(($) => $.sharedWith, { name: workspace.displayName })}</h2>
                {workspace.roadmap ? (
                  <>
                    <RoadmapHeading
                      title={workspace.roadmap.title}
                      state={workspace.roadmap.state}
                    />
                    <RoadmapWorkspace
                      organizationSlug={organizationSlug}
                      userId={access.userId}
                      sharedPersonSlug={personSlug}
                      content={workspace.roadmap.content}
                      roadmapId={workspace.roadmap.id}
                      readOnly
                      sections={sections}
                      objectiveSlug={objectiveSlug}
                      participants={
                        // The server returns the person-wide roster only to mentors/readers, who
                        // always appear in it; a plan-only assessor gets none and sees the
                        // roadmap's assessors below instead of a misleading empty roster.
                        workspace.participants.length > 0 && (
                          <ParticipantList participants={workspace.participants} />
                        )
                      }
                    />
                  </>
                ) : (
                  <>
                    <p>{t(($) => $.notStartedHelp)}</p>
                    <ParticipantList participants={workspace.participants} />
                  </>
                )}
              </>
            )
          }
        </QueryContent>
      )}
    </div>
  );
}
