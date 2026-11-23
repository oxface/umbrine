import { PlusIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useProjectPermissions } from './useProjectPermissions';
import { NewProject } from './NewProject';
import { ProjectsTable } from './ProjectCatalogueTables';
import { projectAccess } from './project-access';
import { useProjectCatalogue } from './useProjectCatalogue';

export function ProjectCatalogueView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('projects');
  const catalogue = useProjectCatalogue(organizationSlug);
  const permissions = useProjectPermissions(organizationSlug);
  const { canManageCatalogue } = projectAccess(permissions);
  const [creating, setCreating] = useState(false);

  const canCreate = canManageCatalogue && !catalogue.isError && catalogue.data !== undefined;
  return (
    <PageLayout>
      <h1 className="m-0">{t(($) => $.heading)}</h1>
      <QueryContent state={catalogue} loading={t(($) => $.loadingProjects)}>
        {(records) => (
          <>
            <ProjectsTable
              organizationSlug={organizationSlug}
              {...records}
              command={
                canCreate && (
                  <Button onClick={() => setCreating(true)}>
                    <PlusIcon aria-hidden="true" />
                    {t(($) => $.newProject)}
                  </Button>
                )
              }
            />
            {canManageCatalogue && creating && (
              <NewProject
                organizationSlug={organizationSlug}
                accounts={records.customerAccounts}
                onClose={() => setCreating(false)}
              />
            )}
          </>
        )}
      </QueryContent>
    </PageLayout>
  );
}
