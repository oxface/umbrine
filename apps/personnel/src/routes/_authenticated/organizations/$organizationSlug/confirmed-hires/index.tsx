import { createFileRoute } from '@tanstack/react-router';
import { ConfirmedHiresView } from '@/features/hire-intake/ConfirmedHiresView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug/confirmed-hires/',
)({
  validateSearch: (search: Record<string, unknown>): { hire?: string } =>
    typeof search.hire === 'string' && search.hire.trim() ? { hire: search.hire } : {},
  component: RouteComponent,
});

function RouteComponent() {
  const { organizationSlug } = Route.useParams();
  const { hire } = Route.useSearch();
  const navigate = Route.useNavigate();
  return (
    <ConfirmedHiresView
      key={organizationSlug}
      organizationSlug={organizationSlug}
      selectedHire={hire}
      onCloseRecord={() => void navigate({ search: {}, replace: true, ignoreBlocker: true })}
    />
  );
}
