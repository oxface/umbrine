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
  const key = ['operations-organization-availability', slug];
  const path = { slug };
  const queryClient = useQueryClient();
  const session = useStaffSession();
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
        queryClient.invalidateQueries({ queryKey: ['operations-organizations'] }),
        queryClient.invalidateQueries({ queryKey: ['operations-organization', slug] }),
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
