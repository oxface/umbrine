import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { operatorClient as client } from '@umbrine/api-client/operator';
import type { components } from '@umbrine/api-client/operator-schema';
import { useStaffSession } from '@umbrine/auth/staff';

export type OrganizationAvailabilityState = components['schemas']['OrganizationAvailabilityState'];

export function useOrganizationAvailability(
  slug: string,
  page: { pageIndex: number; pageSize: number },
  enabled: boolean,
) {
  const session = useStaffSession();
  const key = ['operations-organization-availability', session.data?.id, slug];
  const path = { slug };
  const queryClient = useQueryClient();
  const availability = useQuery({
    queryKey: key,
    enabled,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    queryFn: () =>
      client.GET('/api/operations/organizations/{slug}/availability', { params: { path } }),
    meta: { errorDisplay: 'inline' },
  });
  const history = useQuery({
    queryKey: [...key, 'history', page],
    enabled,
    queryFn: () =>
      client.GET('/api/operations/organizations/{slug}/availability/history', {
        params: { path, query: page },
      }),
    meta: { errorDisplay: 'inline' },
  });
  const change = useMutation({
    mutationFn: (body: components['schemas']['ChangeOrganizationAvailability']) =>
      client.PUT('/api/operations/organizations/{slug}/availability', { params: { path }, body }),
    onSuccess: async (updated) => {
      queryClient.setQueryData(key, updated);
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: [...key, 'history'] }),
        queryClient.invalidateQueries({ queryKey: ['operations-organizations', session.data?.id] }),
        queryClient.invalidateQueries({
          queryKey: ['operations-organization', session.data?.id, slug],
        }),
      ]);
    },
    meta: { errorDisplay: 'inline' },
  });

  return {
    availability,
    change,
    history,
    canManage: session.data?.canManageOrganizationAvailability ?? false,
  };
}
