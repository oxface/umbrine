import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { api } from '../api';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
export function OrganizationsView() {
  const account = useAccount();
  const organizations = useQuery({
    queryKey: ['organizations', account.user.id],
    queryFn: api.organizations,
  });
  return (
    <>
      <h1>Personnel</h1>
      <p>Choose an organization to manage its people.</p>
      <ErrorMessage error={organizations.error} />
      {organizations.isPending && <p role="status">Loading organizations…</p>}
      {organizations.data?.map((organization) => (
        <p key={organization.id}>
          <Link
            to="/organizations/$organizationSlug/people"
            params={{ organizationSlug: organization.slug }}
          >
            {organization.name}
          </Link>
        </p>
      ))}
      {import.meta.env.VITE_ORGANIZATION_ORIGIN && (
        <a href={import.meta.env.VITE_ORGANIZATION_ORIGIN}>Organization administration ↗</a>
      )}
    </>
  );
}
