import { createFileRoute } from '@tanstack/react-router';
import { ConsiderationView } from '@/features/considerations/ConsiderationView';
export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/considerations/$considerationSlug/',
)({ component: RouteComponent });
function RouteComponent() {
  const { organizationSlug, considerationSlug } = Route.useParams();
  return (
    <ConsiderationView
      key={organizationSlug + considerationSlug}
      organizationSlug={organizationSlug}
      considerationSlug={considerationSlug}
    />
  );
}
