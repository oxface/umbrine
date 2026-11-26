import { reportingMonthQueryOptions } from '@umbrine/time-reporting-work';
import { createFileRoute, redirect } from '@tanstack/react-router';
import { projectAccess } from '@/features/projects/project-access';
import { projectPermissionsQueryOptions } from '@/features/projects/useProjectPermissions';
import { ProjectCatalogueView } from '@/features/projects/ProjectCatalogueView';

export const Route = createFileRoute('/_authenticated/organizations/$organizationSlug_/projects/')({
  beforeLoad: async ({ context: { queryClient, session }, params }) => {
    const { organizationSlug } = params;
    const userId = session.user.id;
    const permissions = await queryClient
      .query(projectPermissionsQueryOptions(userId, organizationSlug))
      .catch(() => undefined);
    if (!permissions || projectAccess(permissions).canViewCatalogue) return;
    if (projectAccess(permissions).canManageExpertRequests) {
      throw redirect({
        to: '/organizations/$organizationSlug/expert-requests',
        params,
        replace: true,
      });
    }

    const period = await queryClient
      .query(reportingMonthQueryOptions(userId, organizationSlug))
      .catch(() => undefined);
    if (period?.isReviewer) {
      throw redirect({ to: '/organizations/$organizationSlug/reviews', params, replace: true });
    }
  },
  component: Projects,
});

function Projects() {
  const { organizationSlug } = Route.useParams();
  return <ProjectCatalogueView key={organizationSlug} organizationSlug={organizationSlug} />;
}
