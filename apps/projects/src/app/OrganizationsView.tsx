import { useTranslation } from '@umbrine/i18n';
import { Link, Navigate } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { loadOrganizations } from './organizations';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
export function OrganizationsView({ manage }: { manage?: boolean }) {
  const { t } = useTranslation('projects');
  const { t: tCommon } = useTranslation('common');

  const account = useAccount();
  const organizations = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['organizations', account.user.id],
    queryFn: loadOrganizations,
  });
  if (!manage && organizations.data?.length === 1)
    return (
      <Navigate
        to="/organizations/$organizationSlug/projects"
        params={{ organizationSlug: organizations.data[0].slug }}
        replace
      />
    );

  return (
    <>
      <h1>{t(($) => $.heading)}</h1>
      <p>{tCommon(($) => $['organizationSwitcher.chooseOrganization'])}</p>
      <ErrorMessage error={organizations.error} />
      {organizations.isPending && (
        <p role="status">{tCommon(($) => $['organizationSwitcher.loadingOrganizations'])}</p>
      )}
      {organizations.data?.map((organization) => (
        <p key={organization.id}>
          <Link
            to="/organizations/$organizationSlug/projects"
            params={{ organizationSlug: organization.slug }}
          >
            {organization.name}
          </Link>
        </p>
      ))}
    </>
  );
}
