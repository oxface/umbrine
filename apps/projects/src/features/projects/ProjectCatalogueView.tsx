import { ChevronDownIcon, FileUpIcon, PlusIcon } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from '@umbrine/ui/components/dropdown-menu';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useProjectPermissions } from './useProjectPermissions';
import { NewProject } from './NewProject';
import { ProjectImportPanel, type ProjectImportDataset } from './ProjectImportPanel';
import { ProjectsTable } from './ProjectCatalogueTables';
import { projectAccess } from './project-access';
import { useProjectCatalogue } from './useProjectCatalogue';

export function ProjectCatalogueView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('projects');
  const catalogue = useProjectCatalogue(organizationSlug);
  const permissions = useProjectPermissions(organizationSlug);
  const { canManageCatalogue, canManageAssignments } = projectAccess(permissions);
  const [creating, setCreating] = useState(false);
  const [dataset, setDataset] = useState<ProjectImportDataset>();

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
                <div className="flex flex-wrap items-center gap-2">
                  {(canManageCatalogue || canManageAssignments) && (
                    <DropdownMenu>
                      <DropdownMenuTrigger render={<Button variant="outline" />}>
                        <FileUpIcon aria-hidden="true" />
                        {t(($) => $.importCsv)}
                        <ChevronDownIcon aria-hidden="true" />
                      </DropdownMenuTrigger>
                      <DropdownMenuContent align="end">
                        {canManageCatalogue && (
                          <DropdownMenuItem onClick={() => setDataset('Projects')}>
                            {t(($) => $.importProjects)}
                          </DropdownMenuItem>
                        )}
                        {canManageAssignments && (
                          <DropdownMenuItem onClick={() => setDataset('Assignments')}>
                            {t(($) => $.importAssignments)}
                          </DropdownMenuItem>
                        )}
                      </DropdownMenuContent>
                    </DropdownMenu>
                  )}
                  {canCreate && (
                    <Button onClick={() => setCreating(true)}>
                      <PlusIcon aria-hidden="true" />
                      {t(($) => $.newProject)}
                    </Button>
                  )}
                </div>
              }
            />
            {dataset && (
              <ProjectImportPanel
                key={dataset}
                organizationSlug={organizationSlug}
                dataset={dataset}
                onClose={() => setDataset(undefined)}
              />
            )}
            {canManageCatalogue && creating && (
              <NewProject
                organizationSlug={organizationSlug}
                accounts={records.customerAccounts.filter((account) => !account.closedAt)}
                onClose={() => setCreating(false)}
              />
            )}
          </>
        )}
      </QueryContent>
    </PageLayout>
  );
}
