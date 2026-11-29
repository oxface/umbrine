import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
import { useAccount } from '@umbrine/auth';

export type InferenceAllowance = components['schemas']['OrganizationInferenceAllowanceOverview'];

export function useInferenceAllowance(organizationSlug: string, visible: boolean) {
  const { user } = useAccount();
  const cache = useQueryClient();
  const key = ['organization-inference-allowance', user.id, organizationSlug];
  const params = parameters(organizationSlug);
  const load = () =>
    client.GET('/api/organizations/{organizationSlug}/inference-allowance', { params });
  const accept = async (updated: InferenceAllowance) => {
    await cache.cancelQueries({ queryKey: key });
    cache.setQueryData(key, updated);
  };
  const query = useQuery({
    queryKey: key,
    enabled: visible,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    queryFn: load,
    meta: { errorDisplay: 'inline' },
  });
  const save = useMutation({
    mutationFn: (body: components['schemas']['ChangeOrganizationInferenceSetting']) =>
      client.PUT('/api/organizations/{organizationSlug}/inference-allowance', { params, body }),
    onSuccess: accept,
    meta: { errorDisplay: 'inline' },
  });
  const reload = useMutation({
    mutationFn: load,
    onSuccess: accept,
    meta: { errorDisplay: 'inline', activity: 'work' },
  });
  return { query, save, reload };
}
