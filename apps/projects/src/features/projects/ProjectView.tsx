import { Link } from '@tanstack/react-router';
import { ArrowLeftIcon, PencilIcon } from 'lucide-react';
import { useState, type ComponentProps } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { ContextHelp } from '@umbrine/app-shell/help';
import { Button } from '@umbrine/ui/components/button';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { RecordTabs, type RecordSectionControl } from '@umbrine/ui/components/record-tabs';
import { ProjectTeamLinks } from '../teams/ProjectTeamLinks';
import { useProjectPermissions } from './useProjectPermissions';
import { projectAccess } from './project-access';
import { ProjectArticles } from './ProjectArticles';
import { ProjectAssignments } from './ProjectAssignments';
import { ProjectReviewer } from './ProjectReviewer';
import { ProjectOvertimeApprover } from './ProjectOvertimeApprover';
import { DepartmentOwnershipPanel } from './DepartmentOwnershipPanel';
import { ProjectLifecyclePanel } from './ProjectLifecyclePanel';
import { ProjectManager } from './ProjectManager';
import { ProjectNameEditor } from './ProjectNameEditor';
import { useProjectCatalogue } from './useProjectCatalogue';

export function ProjectView({
  organizationSlug,
  projectId,
  sections,
}: {
  organizationSlug: string;
  projectId: string;
  sections: RecordSectionControl;
}) {
  const { t } = useTranslation('projects');
  const catalogue = useProjectCatalogue(organizationSlug);
  const permissions = useProjectPermissions(organizationSlug);
  const { canManageAssignments, canManageCatalogue } = projectAccess(permissions);
  const [nameBeforeEdit, setNameBeforeEdit] = useState<string | null>(null);

  return (
    <PageLayout>
      <Link
        to="/organizations/$organizationSlug/projects"
        params={{ organizationSlug }}
        className="inline-flex min-h-9 w-fit items-center gap-2 text-sm text-muted-foreground hover:text-foreground"
      >
        <ArrowLeftIcon aria-hidden="true" className="size-4" />
        {t(($) => $.heading)}
      </Link>
      <QueryContent state={catalogue} loading={t(($) => $.loadingProjects)}>
        {({ projects, customerAccounts }) => {
          const project = projects.find((item) => item.id === projectId.toLowerCase());
          if (!project) return <h1 className="m-0">{t(($) => $.projectNotFound)}</h1>;

          const active = !project.status || project.status === 'Active';
          const customer = customerAccounts.find((item) => item.id === project.customerAccountId);
          const items: ComponentProps<typeof RecordTabs>['items'] = [
            {
              value: 'general',
              label: t(($) => $.general),
              content: (
                <div className="grid gap-4">
                  {canManageCatalogue && (
                    <Button
                      variant="outline"
                      size="sm"
                      className="w-fit"
                      onClick={() => setNameBeforeEdit(project.name)}
                    >
                      <PencilIcon aria-hidden="true" />
                      {t(($) => $.renameProject)}
                    </Button>
                  )}
                  <dl className="m-0 grid gap-4 sm:grid-cols-2">
                    <div>
                      <dt className="text-sm text-muted-foreground">{t(($) => $.projectName)}</dt>
                      <dd className="m-0 font-medium wrap-break-word">{project.name}</dd>
                    </div>
                    <div>
                      <dt className="text-sm text-muted-foreground">
                        {t(($) => $.customerAccount)}
                      </dt>
                      <dd className="m-0 font-medium wrap-break-word">
                        {customer ? (
                          <Link
                            to="/organizations/$organizationSlug/customer-accounts/$customerAccountId"
                            params={{ organizationSlug, customerAccountId: customer.id }}
                            className="text-primary underline-offset-4 hover:underline"
                          >
                            {customer.name}
                          </Link>
                        ) : project.customerAccountId ? (
                          t(($) => $.customerAccount)
                        ) : (
                          t(($) => $.internalProject)
                        )}
                      </dd>
                    </div>
                  </dl>
                  <ProjectLifecyclePanel
                    organizationSlug={organizationSlug}
                    project={project}
                    canEnd={canManageCatalogue && canManageAssignments}
                  />
                  <DepartmentOwnershipPanel
                    organizationSlug={organizationSlug}
                    kind="project"
                    id={project.id}
                    canManage={canManageCatalogue}
                  />
                  {canManageCatalogue && (
                    <ProjectManager organizationSlug={organizationSlug} projectId={project.id} />
                  )}
                </div>
              ),
            },
          ];
          if (canManageAssignments) {
            items.push({
              value: 'assignments',
              label: t(($) => $.assignments),
              content: (
                <ProjectAssignments
                  organizationSlug={organizationSlug}
                  projectId={project.id}
                  canAdd={active}
                />
              ),
            });
          }

          items.push({
            value: 'teams',
            label: t(($) => $.teams),
            content: (
              <ProjectTeamLinks
                organizationSlug={organizationSlug}
                projectId={project.id}
                canManage={canManageAssignments && active}
              />
            ),
          });

          items.push({
            value: 'time-reporting',
            label: t(($) => $.timeReporting),
            content: (
              <div className="space-y-6">
                {canManageCatalogue && (
                  <>
                    <ProjectReviewer organizationSlug={organizationSlug} projectId={project.id} />
                    <ProjectOvertimeApprover
                      organizationSlug={organizationSlug}
                      projectId={project.id}
                    />
                  </>
                )}
                <ProjectArticles
                  organizationSlug={organizationSlug}
                  project={project}
                  canEdit={canManageCatalogue}
                />
              </div>
            ),
          });

          return (
            <div className="space-y-6">
              <div className="flex min-w-0 items-start gap-2">
                <h1 className="m-0 wrap-break-word">{project.name}</h1>
                <ContextHelp article="projects/setup" label={t(($) => $.heading)} />
              </div>
              <div className="min-w-0 max-sm:[&_[data-slot=tabs-list]]:gap-0 max-sm:[&_[data-slot=tabs-trigger]]:px-1.5">
                <RecordTabs
                  label={t(($) => $.projectSections)}
                  items={items}
                  keepMounted
                  {...sections}
                />
              </div>
              {canManageCatalogue && nameBeforeEdit !== null && (
                <ProjectNameEditor
                  organizationSlug={organizationSlug}
                  projectId={project.id}
                  expectedName={nameBeforeEdit}
                  onClose={() => setNameBeforeEdit(null)}
                />
              )}
            </div>
          );
        }}
      </QueryContent>
    </PageLayout>
  );
}
