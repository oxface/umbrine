import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { AssignedLeave } from '../leave/AssignedLeave';
import type { LeaveInboxItem } from './inbox-item';
import { UnavailableTask } from './UnavailableTask';
import { useLeaveInboxTask } from './useLeaveInboxTask';

export function InboxLeaveTask({
  organizationSlug,
  item,
  refreshInbox,
  onResolved,
}: {
  organizationSlug: string;
  item: LeaveInboxItem;
  refreshInbox: () => Promise<unknown>;
  onResolved: () => Promise<void>;
}) {
  const { t } = useTranslation('employee');
  const { action, unavailable, workspaceQuery } = useLeaveInboxTask(
    organizationSlug,
    item,
    refreshInbox,
  );
  if (unavailable) return <UnavailableTask />;

  return (
    <QueryContent state={workspaceQuery} loading={t(($) => $.loadingLeaveTask)}>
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
