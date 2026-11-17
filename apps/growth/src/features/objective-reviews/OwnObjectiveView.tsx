import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { roadmapApi, type Objective } from '../roadmap/api';
import { ObjectiveEditor } from '../roadmap/ObjectiveEditor';

export function OwnObjectiveView({
  organizationSlug,
  objectiveSlug,
}: {
  organizationSlug: string;
  objectiveSlug: string;
}) {
  const { user } = useAccount();
  const { t } = useTranslation('objectiveReviews');
  const query = useQuery({
    queryKey: ['growth-objective', user.id, organizationSlug, objectiveSlug],
    queryFn: () => roadmapApi.objective(organizationSlug, objectiveSlug),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="space-y-6">
      <Link
        to="/organizations/$organizationSlug/reviews"
        params={{ organizationSlug }}
        className="text-sm text-primary hover:underline"
      >
        {t(($) => $.reviews)}
      </Link>
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(objective) => (
          <OwnWorkspace
            organizationSlug={organizationSlug}
            userId={user.id}
            objective={objective}
          />
        )}
      </QueryContent>
    </div>
  );
}
function OwnWorkspace({
  organizationSlug,
  userId,
  objective,
}: {
  organizationSlug: string;
  userId: string;
  objective: Objective;
}) {
  const { t } = useTranslation('objectiveReviews');
  const plan = useQuery({
    queryKey: ['growth-objective-roadmap', userId, organizationSlug, objective.roadmapId],
    queryFn: () => roadmapApi.workspace(organizationSlug, objective.roadmapId),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <QueryContent state={plan} loading={t(($) => $.loading)}>
      {(workspace) => (
        <div className="space-y-5">
          <h1>{objective.content.title || t(($) => $.untitledObjective)}</h1>
          <ObjectiveEditor
            key={objective.slug}
            organizationSlug={organizationSlug}
            userId={userId}
            initial={objective}
            baselines={workspace.roadmap?.content.baselines ?? []}
            readOnly={workspace.roadmap?.state === 'closed'}
          />
        </div>
      )}
    </QueryContent>
  );
}
