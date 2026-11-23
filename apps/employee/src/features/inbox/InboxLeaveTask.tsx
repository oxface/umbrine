import { useQuery } from '@tanstack/react-query';
import { useEffect } from 'react';
import { ApiError } from '@umbrine/api-client';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { AssignedLeave } from '../leave/AssignedLeave';
import { loadAssignedLeave, type LeaveInboxItem } from './api';
import { UnavailableTask } from './InboxTask';

export function InboxLeaveTask({
  organizationSlug,
  userId,
  item,
  refreshInbox,
  onResolved,
}: {
  organizationSlug: string;
  userId: string;
  item: LeaveInboxItem;
  refreshInbox: () => Promise<unknown>;
  onResolved: () => Promise<void>;
}) {
  const { t } = useTranslation('employee');
  const query = useQuery({
    queryKey: ['leave', userId, organizationSlug, 'assigned-action', item.id, item.action],
    queryFn: () => loadAssignedLeave(organizationSlug, item.id),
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

  if (unavailable) return <UnavailableTask />;

  return (
    <QueryContent state={{ ...query, data: workspace }} loading={t(($) => $.loadingLeaveTask)}>
      {({ assignment, participants }) => (
        <AssignedLeave
          action={action}
          organizationSlug={organizationSlug}
          assigned={assignment}
          participants={participants}
          onSaved={onResolved}
        />
      )}
    </QueryContent>
  );
}
