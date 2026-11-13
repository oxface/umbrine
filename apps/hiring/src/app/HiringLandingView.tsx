import { Building2Icon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Navigate } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { buttonVariants } from '@umbrine/ui/components/button';
import { accessApi } from '@/shared/access/api';

export function HiringLandingView() {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const organizations = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['organizations', account.user.id],
    queryFn: accessApi.organizations,
  });

  if (organizations.data?.length === 1)
    return (
      <Navigate
        to="/organizations/$organizationSlug/criteria"
        params={{ organizationSlug: organizations.data[0].slug }}
        replace
      />
    );

  return (
    <section className="space-y-4">
      <h1>{t(($) => $['hiring'])}</h1>
      <QueryContent state={organizations} loading={t(($) => $['loadingOrganizations'])}>
        {(items) =>
          items.length ? (
            <p>{t(($) => $['chooseOrganization'])}</p>
          ) : (
            <>
              <p>{t(($) => $['noOrganizations'])}</p>
              <a
                className={buttonVariants()}
                href={`${import.meta.env.VITE_ORGANIZATION_ORIGIN ?? ''}/`}
              >
                <Building2Icon aria-hidden="true" />
                {t(($) => $['manageOrganizations'])}
              </a>
            </>
          )
        }
      </QueryContent>
    </section>
  );
}
