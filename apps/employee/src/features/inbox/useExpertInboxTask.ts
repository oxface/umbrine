import { useEffect } from 'react';
import { useMutation, useQuery } from '@tanstack/react-query';
import { ApiError, client } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import type { components } from '@umbrine/api-client/schema';

type Decision = components['schemas']['ExpertInvitationDecision'];
export type ExpertResponse = 'Accepted' | 'Declined';

export function useExpertInboxTask({
  organizationSlug,
  id,
  refreshInbox,
  onResolved,
}: {
  organizationSlug: string;
  id: string;
  refreshInbox: () => Promise<unknown>;
  onResolved: (status: ExpertResponse) => Promise<void>;
}) {
  const { user } = useAccount();
  const params = { path: { organizationSlug, id } };
  const query = useQuery({
    queryKey: ['expert-invitation', user.id, organizationSlug, id],
    queryFn: () =>
      client.GET(
        '/api/organizations/{organizationSlug}/projects/expert-requests/invitations/{id}',
        { params },
      ),
    refetchOnMount: 'always',
    retry: false,
    meta: { errorDisplay: 'inline' },
  });
  const workspace = query.isFetchedAfterMount && !query.error ? query.data : undefined;
  const refused = query.error instanceof ApiError && [403, 404].includes(query.error.status);
  const unavailable =
    refused || Boolean(workspace && (workspace.isCancelled || workspace.status !== 'Pending'));

  useEffect(() => {
    if (unavailable) void refreshInbox();
  }, [unavailable, refreshInbox]);

  const answer = useMutation({
    mutationFn: (decision: Decision) =>
      client.POST(
        '/api/organizations/{organizationSlug}/projects/expert-requests/invitations/{id}/answer',
        {
          params,
          body: { decision },
        },
      ),
    onSuccess: (saved) => (saved.status !== 'Pending' ? onResolved(saved.status) : undefined),
    onError: (error) => {
      if (error instanceof ApiError && [403, 404, 409].includes(error.status))
        return query.refetch();
    },
    meta: { errorDisplay: 'inline' },
  });

  return { workspaceQuery: { ...query, data: workspace }, unavailable, answer };
}
