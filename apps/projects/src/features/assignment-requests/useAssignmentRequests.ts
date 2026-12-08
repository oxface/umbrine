import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import type { ServerPage } from '@umbrine/ui/hooks/use-server-collection';
import { assignmentsKey } from '../projects/useProjectAssignments';
import { assignmentRequestsApi, type ApproveAssignmentRequest } from './api';

const inline = { errorDisplay: 'inline' } as const;

// Pending and history queries share this prefix so a decision refreshes both.
function requestsKey(userId: string, organizationSlug: string) {
  return ['project-assignment-requests', userId, organizationSlug];
}

export function useAssignmentRequests(organizationSlug: string, enabled: boolean) {
  const { user } = useAccount();
  return useQuery({
    queryKey: [...requestsKey(user.id, organizationSlug), 'pending'],
    queryFn: () => assignmentRequestsApi.listPending(organizationSlug),
    enabled,
    retry: false,
    meta: inline,
  });
}

export function useAssignmentRequestHistory(organizationSlug: string, page: ServerPage) {
  const { user } = useAccount();
  return useQuery({
    queryKey: [...requestsKey(user.id, organizationSlug), 'history', page],
    queryFn: () => assignmentRequestsApi.history(organizationSlug, page),
    retry: false,
    meta: inline,
  });
}

export function useDecideAssignmentRequest(organizationSlug: string, id: string) {
  const { user } = useAccount();
  const cache = useQueryClient();
  const refresh = () =>
    cache.invalidateQueries({ queryKey: requestsKey(user.id, organizationSlug) });
  return useMutation({
    mutationFn: (decision: ApproveAssignmentRequest | { reason: string }) =>
      'reason' in decision
        ? assignmentRequestsApi.decline(organizationSlug, id, decision.reason)
        : assignmentRequestsApi.approve(organizationSlug, id, decision),
    onSuccess: async (saved) => {
      await refresh();
      if (saved.projectId) {
        await cache.invalidateQueries({
          queryKey: assignmentsKey(user.id, organizationSlug, saved.projectId),
        });
      }
    },
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409) return refresh();
    },
    meta: inline,
  });
}
