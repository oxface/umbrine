import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ChecklistNotificationRow } from './ChecklistNotificationRow';
import { GrowthNotificationRow } from './GrowthNotificationRow';
import { LeaveNotificationRow } from './LeaveNotificationRow';
import { ProbationNotificationRow } from './ProbationNotificationRow';
import { WorkflowNotificationRow } from './WorkflowNotificationRow';
import {
  employeeNotificationsKey,
  listNotifications,
  markNotificationRead,
  type EmployeeNotification,
} from './api';

export function NotificationList({
  organizationSlug,
  previewSize,
}: {
  organizationSlug: string;
  previewSize?: number;
}) {
  const { t } = useTranslation('employee');
  const { user } = useAccount();
  const client = useQueryClient();
  const [pageIndex, setPageIndex] = useState(0);
  const [pageSize, setPageSize] = useState(previewSize ?? 25);
  const key = employeeNotificationsKey(user.id, organizationSlug);
  const query = useQuery({
    queryKey: [...key, pageIndex, pageSize],
    queryFn: () => listNotifications(organizationSlug, pageIndex, pageSize),
    refetchInterval: 60000,
    meta: { errorDisplay: 'inline' },
  });
  const read = useMutation({
    mutationFn: (item: EmployeeNotification) => markNotificationRead(organizationSlug, item),
    onSettled: () => client.invalidateQueries({ queryKey: key }),
  });

  return (
    <QueryContent state={query} loading={t(($) => $.loadingNotifications)}>
      {(data) => (
        <section aria-label={t(($) => $.notificationList)} className="grid max-w-4xl gap-3">
          {data.items.length > 0 ? (
            <ul className="m-0 grid list-none gap-3 p-0">
              {data.items.map((item) => {
                const props = {
                  organizationSlug,
                  onRead: () => read.mutate(item),
                  saving: read.isPending,
                };
                if (item.growth) {
                  const { kind, subjectId, occurrence } = item.growth.key;
                  return (
                    <GrowthNotificationRow
                      key={`growth:${kind}:${subjectId}:${occurrence}`}
                      item={item.growth}
                      {...props}
                    />
                  );
                }

                if (item.leave) {
                  const { kind, absenceId, occurrence } = item.leave.key;
                  return (
                    <LeaveNotificationRow
                      key={`leave:${kind}:${absenceId}:${occurrence}`}
                      item={item.leave}
                      {...props}
                    />
                  );
                }

                if (item.probation) {
                  const { kind, caseId, occurrence } = item.probation.key;
                  return (
                    <ProbationNotificationRow
                      key={`probation:${kind}:${caseId}:${occurrence}`}
                      item={item.probation}
                      {...props}
                    />
                  );
                }

                if (item.checklist) {
                  const { activityId, purpose, occurrence } = item.checklist.key;
                  return (
                    <ChecklistNotificationRow
                      key={`checklist:${purpose}:${activityId}:${occurrence}`}
                      item={item.checklist}
                      {...props}
                    />
                  );
                }
                if (item.workflow) {
                  const { kind, subjectId, occurrence } = item.workflow.notice.key;
                  return (
                    <WorkflowNotificationRow
                      key={`workflow:${kind}:${subjectId}:${occurrence}`}
                      item={item.workflow}
                      {...props}
                    />
                  );
                }
              })}
            </ul>
          ) : (
            <p role="status" className="m-0 rounded-xl border border-border bg-card p-4">
              {t(($) => $[pageIndex === 0 ? 'emptyNotifications' : 'emptyNotificationsPage'])}
            </p>
          )}
          {!previewSize &&
            data.items.length > 0 &&
            (Number(data.totalCount) > pageSize || pageIndex > 0) && (
              <CollectionPagination
                total={Number(data.totalCount)}
                pageIndex={pageIndex}
                pageSize={pageSize}
                onPageChange={setPageIndex}
                onPageSizeChange={(size) => {
                  setPageSize(size);
                  setPageIndex(0);
                }}
              />
            )}
          {!previewSize && data.items.length === 0 && pageIndex > 0 && (
            <Button
              variant="outline"
              className="justify-self-start"
              onClick={() => setPageIndex(0)}
            >
              {t(($) => $.firstPage)}
            </Button>
          )}
        </section>
      )}
    </QueryContent>
  );
}
