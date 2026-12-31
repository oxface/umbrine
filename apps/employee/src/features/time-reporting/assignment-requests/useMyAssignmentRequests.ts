import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import type { ServerPage } from '@umbrine/ui/hooks/use-server-collection';
import { myAssignmentRequestsApi } from './api';

const inline = { errorDisplay: 'inline' } as const;

// Pending and history queries share this prefix so a request or withdrawal refreshes both.
function useMyRequestsKey(organizationSlug: string) {
  const { user } = useAccount();
  return ['my-project-assignment-requests', user.id, organizationSlug] as const;
}

export function useMyPendingAssignmentRequests(organizationSlug: string) {
  return useQuery({
    queryKey: [...useMyRequestsKey(organizationSlug), 'pending'],
    queryFn: () => myAssignmentRequestsApi.listPending(organizationSlug),
    retry: false,
    meta: inline,
  });
}

export function useMyAssignmentRequestHistory(organizationSlug: string, page: ServerPage) {
  return useQuery({
    queryKey: [...useMyRequestsKey(organizationSlug), 'history', page],
    queryFn: () => myAssignmentRequestsApi.history(organizationSlug, page),
    retry: false,
    meta: inline,
  });
}

export function useMyAssignmentRequestMutation<T>(
  organizationSlug: string,
  mutationFn: (input: T) => Promise<unknown>,
) {
  const queryKey = useMyRequestsKey(organizationSlug);
  const cache = useQueryClient();
  const refresh = () => cache.invalidateQueries({ queryKey });
  return useMutation({
    mutationFn,
    onSuccess: refresh,
    onError: (error) => {
      if (error instanceof ApiError && error.status === 409) return refresh();
    },
    meta: inline,
  });
}
