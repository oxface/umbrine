import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { api } from '../api';
import { handbookAuthoringQueryKey } from '../../handbook/useHandbookAuthoring';

export function useBusinessAdministration(organizationSlug: string) {
  const account = useAccount();
  const client = useQueryClient();
  const key = ['business-grants', account.user.id, organizationSlug];
  const query = useQuery({
    meta: { errorDisplay: 'inline' },
    queryKey: key,
    queryFn: () => api.businessGrants(organizationSlug),
  });
  const invalidate = () =>
    Promise.all([
      client.invalidateQueries({ queryKey: key }),
      client.invalidateQueries({ queryKey: ['history', account.user.id, organizationSlug] }),
      client.invalidateQueries({ queryKey: ['permissions', account.user.id, organizationSlug] }),
      client.invalidateQueries({
        queryKey: handbookAuthoringQueryKey(account.user.id, organizationSlug),
      }),
    ]);
  return { query, invalidate };
}
