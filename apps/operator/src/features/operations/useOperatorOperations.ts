import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { operatorClient as client } from '@umbrine/api-client/operator';
import type { components } from '@umbrine/api-client/operator-schema';
import { useStaffSession } from '@umbrine/auth/staff';

type Schema = components['schemas'];
export type ExpertPublishingAvailability = Schema['ExpertPublishingAvailability'];
export type OperatorSupportSession = Schema['SupportSession'];
export type InferenceRun = Schema['InferenceRunSummary'];
type Page = { pageIndex: number; pageSize: number };
const inline = { errorDisplay: 'inline' } as const;

export function useExpertPublishing(slug: string, visible: boolean, page: Page) {
  const session = useStaffSession();
  const cache = useQueryClient();
  const key = ['operator-expert-publishing', session.data?.id, slug];
  const params = { path: { slug } };
  const policy = useQuery({
    queryKey: key,
    enabled: visible,
    queryFn: () => client.GET('/api/operations/organizations/{slug}/expert-publishing', { params }),
    meta: inline,
  });
  const history = useQuery({
    queryKey: [...key, 'history', page],
    enabled: visible,
    queryFn: () =>
      client.GET('/api/operations/organizations/{slug}/expert-publishing/history', {
        params: { ...params, query: page },
      }),
    meta: inline,
  });
  const change = useMutation({
    mutationFn: (body: Schema['ChangeExpertPublishingPolicy']) =>
      client.PUT('/api/operations/organizations/{slug}/expert-publishing', { params, body }),
    onSuccess: async (result) => {
      cache.setQueryData(key, result);
      await cache.invalidateQueries({ queryKey: [...key, 'history'] });
    },
    meta: inline,
  });
  return { policy, history, change, canManage: session.data?.canManageCapabilities ?? false };
}

export function useInferenceRuns(slug: string, page: Page) {
  const session = useStaffSession();
  return useQuery({
    queryKey: ['operator-inference-runs', session.data?.id, slug, page],
    queryFn: () =>
      client.GET('/api/operations/organizations/{slug}/inference-runs', {
        params: { path: { slug }, query: page },
      }),
    meta: inline,
  });
}

export function useOperatorSupport(slug: string, visible: boolean, page: Page) {
  const session = useStaffSession();
  const cache = useQueryClient();
  const key = ['operator-support', session.data?.id, slug];
  const params = { path: { slug } };
  const sessions = useQuery({
    queryKey: [...key, page],
    enabled: visible,
    queryFn: () =>
      client.GET('/api/operations/organizations/{slug}/support', {
        params: { ...params, query: page },
      }),
    meta: inline,
  });
  const request = useMutation({
    mutationFn: (reason: string) =>
      client.POST('/api/operations/organizations/{slug}/support', { params, body: { reason } }),
    onSuccess: () => cache.invalidateQueries({ queryKey: key }),
    meta: inline,
  });
  const read = useMutation({
    gcTime: 0,
    mutationFn: (sessionId: string) =>
      client.GET('/api/operations/organizations/{slug}/support/{sessionId}/page', {
        params: { path: { slug, sessionId } },
        cache: 'no-store',
      }),
    meta: inline,
  });
  return { sessions, request, read };
}
