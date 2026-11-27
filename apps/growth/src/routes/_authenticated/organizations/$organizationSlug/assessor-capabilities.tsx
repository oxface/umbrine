import { createFileRoute } from '@tanstack/react-router';
import { AssessorCapabilitiesView } from '@/features/assessor-capabilities/AssessorCapabilitiesView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/assessor-capabilities',
)({ component: Page });

function Page() {
  const { organizationSlug } = Route.useParams();
  return <AssessorCapabilitiesView key={organizationSlug} organizationSlug={organizationSlug} />;
}
