import { Link } from '@tanstack/react-router';
import type { ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import type { Project, ProjectCatalogue } from './api';
import { ProjectCollection, type ProjectColumn } from './ProjectCollection';

export function ProjectsTable({
  organizationSlug,
  projects,
  customerAccounts,
  customerAccountId,
  command,
}: ProjectCatalogue & {
  organizationSlug: string;
  customerAccountId?: string;
  command?: ReactNode;
}) {
  const { t } = useTranslation('projects');
  const accountNames = new Map(customerAccounts.map((account) => [account.id, account.name]));
  const rows = customerAccountId
    ? projects.filter((project) => project.customerAccountId === customerAccountId)
    : projects;
  const accountName = (project: Project) =>
    project.customerAccountId
      ? (accountNames.get(project.customerAccountId) ?? t(($) => $.customerAccount))
      : t(($) => $.internalProject);
  const columns: ProjectColumn<Project>[] = [
    {
      id: 'name',
      header: t(($) => $.projectName),
      accessorKey: 'name',
    },
    {
      id: 'status',
      header: t(($) => $.projectStatus),
      accessorFn: (project) => t(($) => $.lifecycleStatus[project.status ?? 'Active']),
    },
  ];
  if (!customerAccountId) {
    columns.push({
      id: 'customer',
      header: t(($) => $.customerAccount),
      accessorFn: accountName,
      cell: ({ row }) => (
        <span className="whitespace-normal wrap-break-word">{accountName(row.original)}</span>
      ),
    });
  }

  return (
    <ProjectCollection
      columns={columns}
      rows={rows}
      label={t(($) => $.heading)}
      searchLabel={t(($) => $.searchProjects)}
      empty={customerAccountId ? t(($) => $.noAccountProjects) : t(($) => $.noProjects)}
      command={command}
      recordLabel={(project) => project.name}
      recordLink={(project) => (
        <Link
          to="/organizations/$organizationSlug/projects/$projectId"
          params={{ organizationSlug, projectId: project.id }}
          aria-description={customerAccountId ? undefined : accountName(project)}
        />
      )}
    />
  );
}

type CustomerAccount = ProjectCatalogue['customerAccounts'][number];

export function CustomerAccountsTable({
  organizationSlug,
  projects,
  customerAccounts,
  command,
}: ProjectCatalogue & { organizationSlug: string; command?: ReactNode }) {
  const { t } = useTranslation('projects');
  const projectCounts = new Map<string, number>();
  for (const { customerAccountId } of projects) {
    if (customerAccountId)
      projectCounts.set(customerAccountId, (projectCounts.get(customerAccountId) ?? 0) + 1);
  }
  const columns: ProjectColumn<CustomerAccount>[] = [
    {
      id: 'name',
      header: t(($) => $.customerAccountName),
      accessorKey: 'name',
    },
    {
      id: 'status',
      header: t(($) => $.customerAccountStatus),
      accessorFn: (account) => t(($) => $.lifecycleStatus[account.closedAt ? 'Closed' : 'Active']),
    },
    {
      id: 'projects',
      header: t(($) => $.heading),
      accessorFn: (account) => projectCounts.get(account.id) ?? 0,
    },
  ];

  return (
    <ProjectCollection
      columns={columns}
      rows={customerAccounts}
      label={t(($) => $.customerAccounts)}
      searchLabel={t(($) => $.searchCustomerAccounts)}
      empty={t(($) => $.noCustomerAccounts)}
      command={command}
      recordLabel={(account) => account.name}
      recordLink={(account) => (
        <Link
          to="/organizations/$organizationSlug/customer-accounts/$customerAccountId"
          params={{ organizationSlug, customerAccountId: account.id }}
        />
      )}
    />
  );
}
