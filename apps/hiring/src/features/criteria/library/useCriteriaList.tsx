import { useNavigate } from '@tanstack/react-router';
import { useQuery, useMutation } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { useLibraryTable } from '../../../shared/library/useLibraryTable';
import { useHiringPermissions } from '../../../shared/access/useHiringPermissions';
import { api } from '../api';

export function useCriteriaList(organizationSlug: string) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const navigate = useNavigate();
  const permissions = useHiringPermissions(organizationSlug);
  const list = useServerCollection();
  const query = useQuery({
    queryKey: ['criteria', account.user.id, organizationSlug, list.query],
    queryFn: () => api.criteria(organizationSlug, list.query),
    meta: { errorDisplay: 'inline' },
  });
  const create = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => api.create(organizationSlug),
    onSuccess: (result) =>
      navigate({
        to: '/organizations/$organizationSlug/criteria/$criterionSlug',
        params: { organizationSlug, criterionSlug: result.slug },
      }),
  });
  const collection = useLibraryTable({
    list,
    items: query.data?.items ?? [],
    total: query.data?.totalCount ?? 0,
    preferenceKey: `umbrine:criteria:columns:v1:${account.user.id}:${organizationSlug}`,
    untitled: t(($) => $['untitled']),
  });
  return {
    query,
    create,
    collection,
    canCreate: permissions.canMaintain,
    permissionError: permissions.error,
  };
}
