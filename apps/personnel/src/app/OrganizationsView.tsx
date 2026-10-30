import { useTranslation } from '@umbrine/i18n';
import { Link, Navigate } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { api } from '../features/people/api';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
export function OrganizationsView({ manage }: { manage?: boolean }) {
  const { t } = useTranslation('personnel');

  const account = useAccount();
  const organizations = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['organizations', account.user.id],
    queryFn: api.organizations,
  });
  if (!manage && organizations.data?.length === 1)
    return (
      <Navigate
        to="/organizations/$organizationSlug/people"
        params={{ organizationSlug: organizations.data[0].slug }}
        replace
      />
    );

  return (
    <>
      <h1>{t(($) => $['organizationsView.personnel'])}</h1>
      <p>{t(($) => $['organizationsView.chooseAnOrganizationToManageItsPeople'])}</p>
      <ErrorMessage error={organizations.error} />
      {organizations.isPending && (
        <p role="status">{t(($) => $['organizationsView.loadingOrganizations'])}</p>
      )}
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
    </>
  );
}
