import { ContextHelp } from '@umbrine/app-shell/help';
import { Navigate, useNavigate } from '@tanstack/react-router';
import { RefreshCwIcon, PlusIcon } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { roadmapApi } from './api';
import { useRoadmapAccess } from './useRoadmapAccess';
import { MyParticipants } from '../mentoring/MyParticipants';
import { RoadmapArchive } from './RoadmapArchive';
import { RoadmapNavigation } from './RoadmapNavigation';
import { PlanEditor } from './PlanEditor';

export function RoadmapView({
  sections,
  organizationSlug,
  objectiveSlug,
  roadmapId,
  showHistory = false,
}: {
  sections?: RecordSectionControl;
  organizationSlug: string;
  objectiveSlug?: string;
  roadmapId?: string;
  showHistory?: boolean;
}) {
  const { t } = useTranslation('roadmap');
  const access = useRoadmapAccess(organizationSlug);
  const client = useQueryClient();
  const navigate = useNavigate();
  const queryKey = [
    'growth-roadmap-workspace',
    access.userId,
    organizationSlug,
    roadmapId,
    ...(roadmapId ? [] : [objectiveSlug]),
  ];
  const query = useQuery({
    queryKey,
    staleTime: 0,
    refetchOnMount: 'always',
    queryFn: async () => {
      const selected =
        !roadmapId && objectiveSlug
          ? (await roadmapApi.objective(organizationSlug, objectiveSlug)).roadmapId
          : roadmapId;
      return roadmapApi.workspace(organizationSlug, selected);
    },
    enabled: access.allowed && !showHistory,
    meta: { errorDisplay: 'inline' },
  });
  const create = useMutation({
    mutationFn: () => roadmapApi.create(organizationSlug),
    onSuccess: async (record) => {
      await client.invalidateQueries({
        queryKey: ['growth-roadmaps', access.userId, organizationSlug],
      });
      await navigate({
        to: '/organizations/$organizationSlug/roadmap',
        params: { organizationSlug },
        search: { roadmap: record.id },
      });
    },
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="space-y-6">
      <div className="flex items-start gap-2">
        <h1>
          {t(($) =>
            showHistory || query.data?.roadmap?.state === 'closed' ? $.roadmaps : $.title,
          )}
        </h1>
        <ContextHelp label={t(($) => $.title)} article="growth/planning" section="target" />
      </div>
      <p>{t(($) => $.intro)}</p>
      <ErrorMessage error={access.query.error ?? create.error} />
      {!access.query.isPending && !access.query.error && !access.allowed && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {access.allowed && (
        <>
          <RoadmapNavigation organizationSlug={organizationSlug} history={showHistory} />
          {showHistory ? (
            <RoadmapArchive organizationSlug={organizationSlug} userId={access.userId} />
          ) : (
            <>
              {(query.error || create.error) && (
                <Button
                  variant="outline"
                  onClick={() => {
                    create.reset();
                    void query.refetch();
                  }}
                >
                  <RefreshCwIcon aria-hidden="true" />
                  {t(($) => $.refresh)}
                </Button>
              )}
              <QueryContent
                state={{ ...query, data: query.isFetchedAfterMount ? query.data : undefined }}
                loading={t(($) => $.loading)}
              >
                {(data) =>
                  // Resolve the shortcut before mounting editors. Every open workspace stays pinned
                  // to its record even when another tab closes it and starts a different roadmap.
                  data.roadmap && !roadmapId ? (
                    <Navigate
                      to="/organizations/$organizationSlug/roadmap"
                      params={{ organizationSlug }}
                      search={{
                        roadmap: data.roadmap.id,
                        objective: objectiveSlug,
                        tab: sections?.value,
                      }}
                      replace
                    />
                  ) : (
                    <>
                      <p>{t(($) => $.person, { name: data.displayName })}</p>
                      {data.roadmap ? (
                        <PlanEditor
                          sections={sections}
                          key={`${access.userId}:${organizationSlug}:${data.roadmap.id}`}
                          organizationSlug={organizationSlug}
                          userId={access.userId}
                          objectiveSlug={objectiveSlug}
                          initial={data.roadmap}
                        />
                      ) : (
                        <div className="space-y-6">
                          <p>{t(($) => $.noActiveRoadmap)}</p>
                          <Button disabled={create.isPending} onClick={() => create.mutate()}>
                            <PlusIcon aria-hidden="true" />
                            {t(($) => $.create)}
                          </Button>
                          <MyParticipants organizationSlug={organizationSlug} />
                        </div>
                      )}
                    </>
                  )
                }
              </QueryContent>
            </>
          )}
        </>
      )}
    </div>
  );
}
