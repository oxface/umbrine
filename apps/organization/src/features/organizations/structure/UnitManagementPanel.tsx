import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { structureApi, type UnitManagementEntry } from './api';

const personnelOrigin = (import.meta.env.VITE_PERSONNEL_ORIGIN as string | undefined)?.replace(
  /\/+$/,
  '',
);

function PersonName({
  organizationSlug,
  person,
}: {
  organizationSlug: string;
  person: UnitManagementEntry['person'];
}) {
  if (!personnelOrigin) return person.displayName;
  const href = `${personnelOrigin}/organizations/${encodeURIComponent(organizationSlug)}/people/${encodeURIComponent(person.slug)}?tab=managers`;
  return (
    <a href={href} className="wrap-break-word text-primary underline-offset-4 hover:underline">
      {person.displayName}
    </a>
  );
}

export function UnitManagementPanel({
  organizationSlug,
  unitId,
}: {
  organizationSlug: string;
  unitId: string;
}) {
  const { user } = useAccount();
  const { t } = useTranslation('organization');
  const locale = useLocale();
  const query = useQuery({
    queryKey: ['unit-management', user.id, organizationSlug, unitId],
    queryFn: () => structureApi.unitManagement(organizationSlug, unitId),
    meta: { errorDisplay: 'inline' },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, UnitManagementEntry>[] = [
    {
      id: 'person',
      header: t(($) => $['structure.unitPerson']),
      accessorFn: (row) => row.person.displayName,
      cell: ({ row }) => (
        <PersonName organizationSlug={organizationSlug} person={row.original.person} />
      ),
    },
    {
      id: 'manager',
      header: t(($) => $['structure.directManager']),
      accessorFn: (row) => row.manager?.displayName ?? '',
      cell: ({ row }) =>
        row.original.manager ? (
          <PersonName organizationSlug={organizationSlug} person={row.original.manager} />
        ) : (
          <span className="text-muted-foreground">{t(($) => $['structure.noDirectManager'])}</span>
        ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: query.data?.people ?? [],
    getRowId: (row) => row.person.id,
    manualPagination: true,
  });

  return (
    <QueryContent state={query} loading={t(($) => $['structure.loadingUnitPeople'])}>
      {({ people, asOf }) => (
        <div className="grid min-w-0 gap-3">
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $['structure.unitPeopleAsOf'], {
              date: new Intl.DateTimeFormat(locale, {
                dateStyle: 'medium',
                timeZone: 'UTC',
              }).format(new Date(`${asOf}T00:00:00Z`)),
            })}
          </p>
          {people.length > 0 ? (
            <CollectionResults
              table={table}
              label={t(($) => $['structure.unitPeople'])}
              identityColumn="person"
              recordLabel={(row) => row.person.displayName}
              compact
            />
          ) : (
            <p className="m-0 text-sm">{t(($) => $['structure.noUnitPeople'])}</p>
          )}
        </div>
      )}
    </QueryContent>
  );
}
