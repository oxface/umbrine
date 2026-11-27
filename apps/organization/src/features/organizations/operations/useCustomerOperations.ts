import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
import { useAccount } from '@umbrine/auth';

type Schema = components['schemas'];
export type CustomerSupportSession = Schema['SupportSession'];
type Page = { pageIndex: number; pageSize: number };
const inline = { errorDisplay: 'inline' } as const;

export function useCustomerExpertPublishing(organizationSlug: string, visible: boolean) {
  const { user } = useAccount();
  const cache = useQueryClient();
  const key = ['customer-expert-publishing', user.id, organizationSlug];
  const params = parameters(organizationSlug);
  const query = useQuery({
    queryKey: key,
    enabled: visible,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    queryFn: () =>
      client.GET('/api/organizations/{organizationSlug}/expert-publishing', { params }),
    meta: inline,
  });
  const save = useMutation({
    mutationFn: (body: Schema['ChangeExpertPublishingSetting']) =>
      client.PUT('/api/organizations/{organizationSlug}/expert-publishing', { params, body }),
    onSuccess: async (updated) => {
      cache.setQueryData(key, updated);
      await cache.invalidateQueries({ queryKey: ['organization', user.id, organizationSlug] });
    },
    meta: inline,
  });
  return { query, save };
}

export function useCustomerSupport(
  organizationSlug: string,
  visible: boolean,
  page: Page,
  historyPage: Page,
) {
  const { user } = useAccount();
  const cache = useQueryClient();
  const key = ['customer-support', user.id, organizationSlug];
  const params = parameters(organizationSlug);
  const sessions = useQuery({
    queryKey: [...key, 'requests', page],
    enabled: visible,
    queryFn: () =>
      client.GET('/api/organizations/{organizationSlug}/support', {
        params: { ...params, query: page },
      }),
    meta: inline,
  });
  const history = useQuery({
    queryKey: [...key, 'reads', historyPage],
    enabled: visible,
    queryFn: () =>
      client.GET('/api/organizations/{organizationSlug}/support/history', {
        params: { ...params, query: historyPage },
      }),
    meta: inline,
  });
  const members = useQuery({
    queryKey: [...key, 'members'],
    enabled: visible,
    queryFn: () => client.GET('/api/organizations/{organizationSlug}/support/members', { params }),
    meta: inline,
  });
  const update = () => cache.invalidateQueries({ queryKey: key });
  const approve = useMutation({
    mutationFn: ({
      sessionId,
      body,
    }: {
      sessionId: string;
      body: Schema['ApproveSupportSession'];
    }) =>
      client.POST('/api/organizations/{organizationSlug}/support/{sessionId}/approve', {
        params: { path: { organizationSlug, sessionId } },
        body,
      }),
    onSuccess: update,
    meta: inline,
  });
  const revoke = useMutation({
    mutationFn: ({
      sessionId,
      expectedVersion,
    }: {
      sessionId: string;
      expectedVersion: CustomerSupportSession['version'];
    }) =>
      client.POST('/api/organizations/{organizationSlug}/support/{sessionId}/revoke', {
        params: { path: { organizationSlug, sessionId } },
        body: { expectedVersion },
      }),
    onSuccess: update,
    meta: inline,
  });
  return { sessions, history, members, approve, revoke };
}

export function usePublishedSupportPages(organizationSlug: string) {
  const { user } = useAccount();
  return useQuery({
    queryKey: ['support-published-pages', user.id, organizationSlug],
    queryFn: () =>
      client.GET('/api/organizations/{organizationSlug}/handbook/pages', {
        params: parameters(organizationSlug),
      }),
    meta: inline,
  });
}
