import { PageLayout } from '@umbrine/ui/components/page-layout';
import { ContextHelp } from '@umbrine/app-shell/help';
import { FileDownIcon, PlusIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { useNavigate } from '@tanstack/react-router';
import { useMutation, useQuery } from '@tanstack/react-query';
import { Button } from '@umbrine/ui/components/button';
import { PeopleImportMenu, type PeopleImportDataset } from './PeopleImportMenu';
import { PeopleImportPanel } from './PeopleImportPanel';
import { RelationshipImportPanel } from './RelationshipImportPanel';
import { PeopleList } from './PeopleList';
import { api } from '../api';
import { useAccount } from '@umbrine/auth';
import { exportFileName, saveFile } from '@umbrine/ui/lib/save-file';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { usePersonnelPermissions } from '../usePersonnelPermissions';
export function PeopleView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('personnel');
  const [dataset, setDataset] = useState<PeopleImportDataset>();
  const dismissImport = () => setDataset(undefined);

  const account = useAccount();
  const navigate = useNavigate();
  const { canManage, canManageAffiliations, canManageReportingLines } =
    usePersonnelPermissions(organizationSlug);
  const organizations = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['organizations', account.user.id],
    queryFn: api.organizations,
  });
  const organization = organizations.data?.find((item) => item.slug === organizationSlug);
  const storageScope = `${account.user.id}:${organization?.id ?? organizationSlug}`;
  const people = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: ['people', account.user.id, organizationSlug],
    queryFn: () => api.people(organizationSlug),
  });
  const create = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => api.create(organizationSlug),
    onSuccess: (person) =>
      navigate({
        to: '/organizations/$organizationSlug/people/$personSlug',
        params: { organizationSlug, personSlug: person.slug },
      }),
  });
  const exportPeople = useMutation({
    meta: { errorDisplay: 'inline', activity: 'work' },
    mutationFn: () => api.exportPeople(organizationSlug),
    onSuccess: (file) => saveFile(file, exportFileName('people')),
  });

  return (
    <PageLayout>
      <header className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <p className="mb-2 text-xs font-medium uppercase tracking-widest text-muted-foreground">
            {t(($) => $['peopleView.personnel'])}
          </p>
          <div className="flex items-start gap-2">
            <h1 className="mb-2">{t(($) => $['peopleView.people'])}</h1>
            <ContextHelp
              article="personnel/people"
              section="profiles"
              label={t(($) => $['peopleView.people'])}
            />
          </div>
          <p className="mb-0 text-sm">
            {t(($) => $['peopleView.preparePersonRecordsIndependentlyOfAccountsAndOrganization'])}
          </p>
        </div>
        {!people.error && (canManage || canManageAffiliations || canManageReportingLines) && (
          <div className="flex flex-wrap gap-2">
            <PeopleImportMenu
              onSelect={setDataset}
              canManage={canManage}
              canManageAffiliations={canManageAffiliations}
              canManageReportingLines={canManageReportingLines}
            />
            {canManage && (
              <Button
                variant="outline"
                disabled={exportPeople.isPending}
                onClick={() => exportPeople.mutate()}
              >
                <FileDownIcon aria-hidden="true" />
                {exportPeople.isPending
                  ? t(($) => $['peopleView.exporting'])
                  : t(($) => $['peopleView.exportPeople'])}
              </Button>
            )}
            {canManage && (
              <Button disabled={create.isPending} onClick={() => create.mutate()}>
                <PlusIcon aria-hidden="true" />
                {t(($) => $['peopleView.newPersonDraft'])}
              </Button>
            )}
          </div>
        )}
      </header>
      {dataset === 'people' && canManage && (
        <PeopleImportPanel organizationSlug={organizationSlug} onClose={dismissImport} />
      )}
      {((dataset === 'employment' && canManage) ||
        (dataset === 'affiliations' && canManageAffiliations) ||
        (dataset === 'managers' && canManageReportingLines)) && (
        <RelationshipImportPanel
          dataset={dataset}
          organizationSlug={organizationSlug}
          onClose={dismissImport}
        />
      )}
      <ErrorMessage error={create.error} />
      <ErrorMessage error={exportPeople.error} />
      <QueryContent state={organizations} loading={t(($) => $['peopleView.loadingPeople'])}>
        {() => (
          <QueryContent state={people} loading={t(($) => $['peopleView.loadingPeople'])}>
            {(records) => (
              <PeopleList
                key={storageScope}
                records={records}
                organizationSlug={organizationSlug}
                storageScope={storageScope}
              />
            )}
          </QueryContent>
        )}
      </QueryContent>
    </PageLayout>
  );
}
