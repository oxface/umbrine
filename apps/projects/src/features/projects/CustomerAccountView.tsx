import { Link } from '@tanstack/react-router';
import { ArrowLeftIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs, type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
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

          return (
            <div className="space-y-6">
              <h1 className="m-0 wrap-break-word">{account.name}</h1>
              <RecordTabs
                label={t(($) => $.customerAccountSections)}
                {...sections}
                items={[
                  {
                    value: 'general',
                    label: t(($) => $.general),
                    content: (
                      <dl className="m-0">
                        <dt className="text-sm text-muted-foreground">
                          {t(($) => $.customerAccountName)}
                        </dt>
                        <dd className="m-0 font-medium wrap-break-word">{account.name}</dd>
                      </dl>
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
