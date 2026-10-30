import { useNavigate } from '@tanstack/react-router';
import { useQuery, useMutation } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { useLibraryTable } from '../../../shared/library/useLibraryTable';
import { useHiringPermissions } from '../../../shared/access/useHiringPermissions';
import { openingTypesApi } from '../api';

export function useOpeningTypesList(organizationSlug: string) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const navigate = useNavigate();
  const permissions = useHiringPermissions(organizationSlug);
  const list = useServerCollection();
  const query = useQuery({
    queryKey: ['opening-types', account.user.id, organizationSlug, list.query],
    queryFn: () => openingTypesApi.list(organizationSlug, list.query),
    meta: { errorDisplay: 'inline' },
  });
  const create = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => openingTypesApi.create(organizationSlug),
    onSuccess: (result) =>
      navigate({
        to: '/organizations/$organizationSlug/opening-types/$openingTypeSlug',
        params: { organizationSlug, openingTypeSlug: result.slug },
      }),
  });
  const collection = useLibraryTable({
    list,
    items: query.data?.items ?? [],
    total: query.data?.totalCount ?? 0,
    preferenceKey: `umbrine:opening-types:columns:v1:${account.user.id}:${organizationSlug}`,
    untitled: t(($) => $['types.untitled']),
  });
  return {
    query,
    create,
    collection,
    canCreate: permissions.canMaintainTypes,
    permissionError: permissions.error,
  };
}
