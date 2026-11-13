import { RoadmapWorkspace } from '../roadmap/RoadmapWorkspace';
import { useQuery } from '@tanstack/react-query';
import { useEffect } from 'react';
import { LockKeyholeIcon, RefreshCwIcon } from 'lucide-react';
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
}: {
  organizationSlug: string;
  personSlug: string;
  sections: RecordSectionControl;
  objectiveSlug?: string;
}) {
  const { t } = useTranslation('mentoring');
  const access = useMentoringAccess(organizationSlug);
  const { lost, revoke, retry } = useSharedReadGuard(access.userId, organizationSlug, personSlug);
  const query = useQuery({
    queryKey: ['growth-shared', access.userId, organizationSlug, personSlug, 'workspace'],
    queryFn: () => sharedRoadmapsApi.workspace(organizationSlug, personSlug),
    enabled: access.read && !lost,
    meta: { errorDisplay: 'inline' },
  });
  useEffect(() => {
    if (access.query.isSuccess && !access.read && query.data) revoke();
  }, [access.query.isSuccess, access.read, query.data, revoke]);
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="min-w-0 flex-1">
          <h1>{t(($) => $.sharedRoadmaps)}</h1>
          <p>{t(($) => $.readOnlyHelp)}</p>
        </div>
        <div className="flex flex-wrap items-center gap-3">
          <Badge variant="secondary">
            <LockKeyholeIcon aria-hidden="true" className="mr-1 size-3" />
            {t(($) => $.readOnly)}
          </Badge>
          {access.read && !lost && (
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
      {!access.query.isPending && !access.query.error && !access.read && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {lost && access.read && (
        <div className="space-y-3">
          <p role="alert">{t(($) => $.accessLost)}</p>
          <Button variant="outline" onClick={retry}>
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $.refresh)}
          </Button>
        </div>
      )}
      {access.read && !lost && (
        <QueryContent
          state={{ ...query, data: query.isFetchedAfterMount ? query.data : undefined }}
          loading={t(($) => $.loading)}
        >
          {(workspace) => (
            <>
              <h2>{t(($) => $.sharedWith, { name: workspace.displayName })}</h2>
              {workspace.roadmap ? (
                <RoadmapWorkspace
                  organizationSlug={organizationSlug}
                  userId={access.userId}
                  sharedPersonSlug={personSlug}
                  content={workspace.roadmap.content}
                  sections={sections}
                  objectiveSlug={objectiveSlug}
                  participants={<ParticipantList participants={workspace.participants} />}
                />
              ) : (
                <>
                  <p>{t(($) => $.notStartedHelp)}</p>
                  <ParticipantList participants={workspace.participants} />
                </>
              )}
            </>
          )}
        </QueryContent>
      )}
    </div>
  );
}
