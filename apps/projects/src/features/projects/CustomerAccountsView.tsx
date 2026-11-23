import { PlusIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useProjectPermissions } from './useProjectPermissions';
import { NewCustomerAccount } from './NewCustomerAccount';
import { CustomerAccountsTable } from './ProjectCatalogueTables';
import { projectAccess } from './project-access';
import { useProjectCatalogue } from './useProjectCatalogue';

export function CustomerAccountsView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('projects');
  const catalogue = useProjectCatalogue(organizationSlug);
  const permissions = useProjectPermissions(organizationSlug);
  const { canManageCatalogue } = projectAccess(permissions);
  const [creating, setCreating] = useState(false);
  const [accountCreated, setAccountCreated] = useState(false);

  const canCreate = canManageCatalogue && !catalogue.isError && catalogue.data !== undefined;
  return (
    <PageLayout>
      <h1 className="m-0">{t(($) => $.customerAccounts)}</h1>
      {accountCreated && (
        <p role="status" className="m-0 text-sm text-muted-foreground">
          {t(($) => $.customerAccountCreated)}
        </p>
      )}
      <QueryContent state={catalogue} loading={t(($) => $.loadingCustomerAccounts)}>
        {(records) => (
          <>
            <CustomerAccountsTable
              organizationSlug={organizationSlug}
              {...records}
              command={
                canCreate && (
                  <Button
                    onClick={() => {
                      setAccountCreated(false);
                      setCreating(true);
                    }}
                  >
                    <PlusIcon aria-hidden="true" />
                    {t(($) => $.newCustomerAccount)}
                  </Button>
                )
              }
            />
            {canManageCatalogue && creating && (
              <NewCustomerAccount
                organizationSlug={organizationSlug}
                onClose={() => setCreating(false)}
                onCreated={() => {
                  setCreating(false);
                  setAccountCreated(true);
                }}
              />
            )}
          </>
        )}
      </QueryContent>
    </PageLayout>
  );
}
