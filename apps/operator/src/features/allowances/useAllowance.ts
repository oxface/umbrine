import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { operatorClient as client } from '@umbrine/api-client/operator';
import type { components } from '@umbrine/api-client/operator-schema';
import { useStaffSession } from '@umbrine/auth/staff';
export type AllowanceOverview = components['schemas']['AllowanceOverview'];
export function useAllowance(
  slug: string | undefined,
  page: { pageIndex: number; pageSize: number },
  historyEnabled = true,
) {
  const queryClient = useQueryClient();
  const session = useStaffSession();
  const organization = useQuery({
    queryKey: ['operations-organization', session.data?.id, slug],
    enabled: slug !== undefined,
    queryFn: () =>
      client.GET('/api/operations/organizations/{slug}', { params: { path: { slug: slug! } } }),
    meta: { errorDisplay: 'inline' },
  });
  const key = [
    'allowance',
    session.data?.id,
    ...(slug === undefined ? ['installation'] : ['organization', slug]),
  ];
  const query = useQuery({
    queryKey: key,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    queryFn: () =>
      slug
        ? client.GET('/api/operations/organizations/{slug}/allowance', {
            params: { path: { slug } },
          })
        : client.GET('/api/operations/installation'),
    meta: { errorDisplay: 'inline' },
  });
  const history = useQuery({
    enabled: historyEnabled,
    queryKey: [...key, 'history', page],
    queryFn: () =>
      slug
        ? client.GET('/api/operations/organizations/{slug}/allowance/history', {
            params: { path: { slug }, query: page },
          })
        : client.GET('/api/operations/installation/history', { params: { query: page } }),
    meta: { errorDisplay: 'inline' },
  });
  const change = useMutation({
    mutationFn: (body: components['schemas']['ChangeAllowance']) =>
      slug
        ? client.PUT('/api/operations/organizations/{slug}/allowance', {
            params: { path: { slug } },
            body,
          })
        : client.PUT('/api/operations/installation', {
            body,
          }),
    onSuccess: async (updated) => {
      await queryClient.cancelQueries({ queryKey: key, exact: true });
      queryClient.setQueryData(key, updated);
      await queryClient.invalidateQueries({ queryKey: key });
    },
    meta: { errorDisplay: 'inline' },
  });
  return {
    query,
    history,
    change,
    organization,
    canManage: session.data?.canManageAllowances ?? false,
  };
}
