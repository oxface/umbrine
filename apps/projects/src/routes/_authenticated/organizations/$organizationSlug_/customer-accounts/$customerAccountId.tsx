import { createFileRoute } from '@tanstack/react-router';
import { CustomerAccountView } from '@/features/projects/CustomerAccountView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug_/customer-accounts/$customerAccountId',
)({
  validateSearch: (search: Record<string, unknown>): { tab?: 'projects' } => ({
    tab: search.tab === 'projects' ? search.tab : undefined,
  }),
  component: CustomerAccount,
});

function CustomerAccount() {
  const { organizationSlug, customerAccountId } = Route.useParams();
  const { tab } = Route.useSearch();
  const navigate = Route.useNavigate();
  return (
    <CustomerAccountView
      key={`${organizationSlug}:${customerAccountId}`}
      organizationSlug={organizationSlug}
      customerAccountId={customerAccountId}
      sections={{
        value: tab ?? 'general',
        onValueChange: (value) =>
          void navigate({ search: { tab: value === 'projects' ? value : undefined } }),
      }}
    />
  );
}
