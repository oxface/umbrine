import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { employeeNotificationsKey } from '../notifications/api';
import { employeeInboxKey, loadChecklistActivity } from './api';
import type { ChecklistInboxFocus } from './checklist-inbox-links';

export function useChecklistInboxFocus(organizationSlug: string, focus: ChecklistInboxFocus) {
  const { user } = useAccount();
  const client = useQueryClient();
  const [completed, setCompleted] = useState(false);
  const inboxKey = employeeInboxKey(user.id, organizationSlug);
  const query = useQuery({
    queryKey: [...inboxKey, 'checklist', focus.process, focus.activityId],
    queryFn: () => loadChecklistActivity(organizationSlug, focus),
    enabled: !completed,
    retry: false,
    meta: { errorDisplay: 'inline' },
  });

  const unavailable = query.error instanceof ApiError && [403, 404].includes(query.error.status);
  const resolve = async () => {
    setCompleted(true);
    await Promise.all([
      client.invalidateQueries({ queryKey: inboxKey }),
      client.invalidateQueries({ queryKey: employeeNotificationsKey(user.id, organizationSlug) }),
    ]);
  };

  return { query, completed, unavailable, resolve };
}
