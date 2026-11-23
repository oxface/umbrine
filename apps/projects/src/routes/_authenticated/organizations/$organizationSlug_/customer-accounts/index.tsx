import { createFileRoute } from '@tanstack/react-router';
import { CustomerAccountsView } from '@/features/projects/CustomerAccountsView';

export const Route = createFileRoute(
  '/_authenticated/organizations/$organizationSlug_/customer-accounts/',
)({
  component: CustomerAccounts,
});

function CustomerAccounts() {
  const { organizationSlug } = Route.useParams();
  return <CustomerAccountsView key={organizationSlug} organizationSlug={organizationSlug} />;
}
