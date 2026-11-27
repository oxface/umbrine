import { Link } from '@tanstack/react-router';
import { ArrowLeftIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { ContextHelp } from '@umbrine/app-shell/help';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs, type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { CustomerAccountClosure } from './CustomerAccountClosure';
import { DepartmentOwnershipPanel } from './DepartmentOwnershipPanel';
import { projectAccess } from './project-access';
import { useProjectPermissions } from './useProjectPermissions';
import { ProjectsTable } from './ProjectCatalogueTables';
import { useProjectCatalogue } from './useProjectCatalogue';

export function CustomerAccountView({
  organizationSlug,
  customerAccountId,
  sections,
}: {
  organizationSlug: string;
  customerAccountId: string;
  sections: RecordSectionControl;
}) {
  const { t } = useTranslation('projects');
  const catalogue = useProjectCatalogue(organizationSlug);
  const { canManageCatalogue } = projectAccess(useProjectPermissions(organizationSlug));

  return (
    <PageLayout>
      <Link
        to="/organizations/$organizationSlug/customer-accounts"
        params={{ organizationSlug }}
        className="inline-flex min-h-9 w-fit items-center gap-2 text-sm text-muted-foreground hover:text-foreground"
      >
        <ArrowLeftIcon aria-hidden="true" className="size-4" />
        {t(($) => $.customerAccounts)}
      </Link>
      <QueryContent state={catalogue} loading={t(($) => $.loadingCustomerAccounts)}>
        {(records) => {
          const account = records.customerAccounts.find(
            (item) => item.id === customerAccountId.toLowerCase(),
          );
          if (!account) return <h1 className="m-0">{t(($) => $.customerAccountNotFound)}</h1>;

          const activeProjects = records.projects.filter(
            (project) =>
              project.customerAccountId === account.id &&
              (!project.status || project.status === 'Active'),
          ).length;

          return (
            <div className="space-y-6">
              <div className="flex min-w-0 items-start gap-2">
                <h1 className="m-0 wrap-break-word">{account.name}</h1>
                <ContextHelp
                  article="projects/setup"
                  section="ownership"
                  label={t(($) => $.customerAccounts)}
                />
              </div>
              <RecordTabs
                label={t(($) => $.customerAccountSections)}
                {...sections}
                items={[
                  {
                    value: 'general',
                    label: t(($) => $.general),
                    content: (
                      <div className="grid gap-4">
                        <dl className="m-0">
                          <dt className="text-sm text-muted-foreground">
                            {t(($) => $.customerAccountName)}
                          </dt>
                          <dd className="m-0 font-medium wrap-break-word">{account.name}</dd>
                        </dl>
                        <CustomerAccountClosure
                          organizationSlug={organizationSlug}
                          accountId={account.id}
                          closedAt={account.closedAt}
                          canManage={canManageCatalogue}
                          activeProjects={activeProjects}
                        />
                        <DepartmentOwnershipPanel
                          organizationSlug={organizationSlug}
                          kind="customer-account"
                          id={account.id}
                          canManage={canManageCatalogue}
                        />
                      </div>
                    ),
                  },
                  {
                    value: 'projects',
                    label: t(($) => $.heading),
                    content: (
                      <ProjectsTable
                        {...records}
                        organizationSlug={organizationSlug}
                        customerAccountId={account.id}
                      />
                    ),
                  },
                ]}
              />
            </div>
          );
        }}
      </QueryContent>
    </PageLayout>
  );
}
