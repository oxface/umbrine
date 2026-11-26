import { useEffect } from 'react';
import { useQuery } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { leaveApi } from '../leave/api';
import type { LeaveInboxItem } from './inbox-item';

export function useLeaveInboxTask(
  organizationSlug: string,
  item: LeaveInboxItem,
  refreshInbox: () => Promise<unknown>,
) {
  const { user } = useAccount();
  const query = useQuery({
    queryKey: ['leave', user.id, organizationSlug, 'assigned-action', item.id, item.action],
    queryFn: () => leaveApi.assignedAction(organizationSlug, item.id),
    refetchOnMount: 'always',
    retry: false,
    meta: { errorDisplay: 'inline' },
  });
  const workspace = query.isFetchedAfterMount && !query.error ? query.data : undefined;
  const action = item.action === 'ApproveLeave' ? 'approval' : 'coverage';
  const refused = query.error instanceof ApiError && [403, 404].includes(query.error.status);
  const unavailable =
    refused ||
    !!(
      workspace &&
      !(action === 'approval' ? workspace.assignment.canApprove : workspace.assignment.canCover)
    );

  useEffect(() => {
    if (unavailable) void refreshInbox();
  }, [unavailable, refreshInbox]);

  return { action, unavailable, workspaceQuery: { ...query, data: workspace } } as const;
}
