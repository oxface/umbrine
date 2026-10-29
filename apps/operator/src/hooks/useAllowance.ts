import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { operatorClient as client } from '@umbrine/api-client/operator';
import { csrf, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/operator-schema';
import { useStaffSession } from './useStaffSession';
export type AllowanceOverview = components['schemas']['AllowanceOverview'];
export function useAllowance(
  slug: string | undefined,
  page: { pageIndex: number; pageSize: number },
) {
  const queryClient = useQueryClient();
  const session = useStaffSession();
  const organization = useQuery({
    queryKey: ['operations-organization', slug],
    enabled: slug !== undefined,
    queryFn: () =>
      unwrap(
        client.GET('/api/operations/organizations/{slug}', { params: { path: { slug: slug! } } }),
      ),
    meta: { errorDisplay: 'inline' },
  });
  const key = ['allowance', slug ?? 'installation'];
  const query = useQuery({
    queryKey: key,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    queryFn: () =>
      slug
        ? unwrap(
            client.GET('/api/operations/organizations/{slug}/allowance', {
              params: { path: { slug } },
            }),
          )
        : unwrap(client.GET('/api/operations/installation')),
    meta: { errorDisplay: 'inline' },
  });
  const history = useQuery({
    queryKey: [...key, 'history', page],
    queryFn: () =>
      slug
        ? unwrap(
            client.GET('/api/operations/organizations/{slug}/allowance/history', {
              params: { path: { slug }, query: page },
            }),
          )
        : unwrap(client.GET('/api/operations/installation/history', { params: { query: page } })),
    meta: { errorDisplay: 'inline' },
  });
  const change = useMutation({
    mutationFn: (body: components['schemas']['ChangeAllowance']) =>
      slug
        ? unwrap(
            client.PUT('/api/operations/organizations/{slug}/allowance', {
              params: { path: { slug } },
              headers: csrf(session.data!.csrfToken),
              body,
            }),
          )
        : unwrap(
            client.PUT('/api/operations/installation', {
              headers: csrf(session.data!.csrfToken),
              body,
            }),
          ),
    onSuccess: async () => {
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
