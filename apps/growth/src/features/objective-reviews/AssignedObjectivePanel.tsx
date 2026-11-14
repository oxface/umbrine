import { useEffect } from 'react';
import { useQuery } from '@tanstack/react-query';
import { RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { RecordPanel } from '@umbrine/ui/components/record-panel';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { Button } from '@umbrine/ui/components/button';
import { ObjectiveWorkspace } from '../roadmap/ObjectiveWorkspace';
import { useMentoringAccess } from '../mentoring/useMentoringAccess';
import { useSharedReadGuard } from '../mentoring/useSharedReadGuard';
import { reviewApi } from './api';

export function AssignedObjectivePanel({
  organizationSlug,
  objectiveSlug,
  onClose,
}: {
  organizationSlug: string;
  objectiveSlug: string;
  onClose: () => void;
}) {
  const { t } = useTranslation('objectiveReviews');
  const access = useMentoringAccess(organizationSlug);
  const { lost, revoke, retry } = useSharedReadGuard(
    access.userId,
    organizationSlug,
    objectiveSlug,
    'growth-review',
  );
  const query = useQuery({
    queryKey: ['growth-review', access.userId, organizationSlug, objectiveSlug, 'workspace'],
    queryFn: () => reviewApi.assigned(organizationSlug, objectiveSlug),
    enabled: access.approve && !lost,
    meta: { errorDisplay: 'inline' },
  });
  useEffect(() => {
    if (access.query.isSuccess && !access.approve && query.data) revoke();
  }, [access.query.isSuccess, access.approve, query.data, revoke]);
  return (
    <RecordPanel
      title={
        !lost && !query.error && access.approve && query.isFetchedAfterMount
          ? query.data?.objective.content.title || t(($) => $.untitledObjective)
          : t(($) => $.objective)
      }
      description={
        !lost && !query.error && access.approve && query.isFetchedAfterMount
          ? query.data?.displayName
          : undefined
      }
      onClose={onClose}
    >
      {lost || !access.approve ? (
        <div className="space-y-3">
          <p role="alert">{t(($) => $.noAccess)}</p>
          <Button variant="outline" onClick={retry}>
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $.refresh)}
          </Button>
        </div>
      ) : (
        <QueryContent
          state={{ ...query, data: query.isFetchedAfterMount ? query.data : undefined }}
          loading={t(($) => $.loading)}
        >
          {(workspace) => (
            <ObjectiveWorkspace
              organizationSlug={organizationSlug}
              userId={access.userId}
              assignedObjectiveSlug={objectiveSlug}
              objective={workspace.objective}
            />
          )}
        </QueryContent>
      )}
    </RecordPanel>
  );
}
