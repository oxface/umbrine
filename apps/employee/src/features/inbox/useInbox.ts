import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useCallback, useEffect, useState } from 'react';
import { useAccount } from '@umbrine/auth';
import type { Review } from '@umbrine/growth-objective-work';
import { useUnsavedChangesController } from '@umbrine/ui/components/unsaved-changes';
import { employeeNotificationsKey } from '../notifications/api';
import { employeeInboxKey, loadInbox, type InboxPage } from './api';
import { inboxTaskKey, type InboxItem } from './inbox-item';
import type { ExpertResponse } from './useExpertInboxTask';

export type InboxOutcome =
  | { kind: 'growth'; status: Review['status'] }
  | { kind: 'leave' | 'onboarding' | 'offboarding' }
  | { kind: 'expert'; status: ExpertResponse };

export function useInbox(organizationSlug: string) {
  const { user } = useAccount();
  const { confirm } = useUnsavedChangesController();
  const client = useQueryClient();
  const [pageIndex, setPageIndex] = useState(0);
  const [pageSize, setPageSize] = useState(25);
  const [selectedKey, setSelectedKey] = useState<string>();
  const [outcome, setOutcome] = useState<InboxOutcome>();
  const inboxKey = employeeInboxKey(user.id, organizationSlug);
  const pageKey = [...inboxKey, pageIndex, pageSize];
  const query = useQuery({
    queryKey: pageKey,
    queryFn: () => loadInbox(organizationSlug, pageIndex, pageSize),
    meta: { errorDisplay: 'inline' },
  });
  const { refetch } = query;
  const refreshInbox = useCallback(() => refetch(), [refetch]);

  useEffect(() => {
    const refreshRestoredPage = (event: PageTransitionEvent) => {
      if (event.persisted) void refreshInbox();
    };
    window.addEventListener('pageshow', refreshRestoredPage);
    return () => window.removeEventListener('pageshow', refreshRestoredPage);
  }, [refreshInbox]);

  const selectTask = async (item?: InboxItem) => {
    const key = item && inboxTaskKey(item);
    if (key === selectedKey || !(await confirm())) return;
    setOutcome(undefined);
    setSelectedKey(key);
  };

  const changePage = async (index: number, size = pageSize) => {
    if (!(await confirm())) return;
    setSelectedKey(undefined);
    setPageIndex(index);
    setPageSize(size);
  };

  const resolveTask = async (item: InboxItem, result: InboxOutcome) => {
    const key = inboxTaskKey(item);
    client.setQueryData<InboxPage>(pageKey, (current) => {
      if (!current) return current;
      const items = current.items.filter((row) => inboxTaskKey(row) !== key);
      return {
        ...current,
        items,
        totalCount: Number(current.totalCount) - (current.items.length - items.length),
      };
    });
    setSelectedKey((current) => (current === key ? undefined : current));
    setOutcome(result);
    await client.invalidateQueries({ queryKey: inboxKey });
    if (item.kind === 'checklist') {
      await client.invalidateQueries({
        queryKey: employeeNotificationsKey(user.id, organizationSlug),
      });
    }
  };

  return {
    query,
    pageIndex,
    pageSize,
    selectedKey,
    outcome,
    selectTask,
    changePage,
    resolveTask,
    refreshInbox,
  };
}
