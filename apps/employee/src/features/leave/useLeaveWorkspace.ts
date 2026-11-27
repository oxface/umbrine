import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';
import { useAccount } from '@umbrine/auth';
import { timeReportingQueryKey } from '@umbrine/time-reporting-work';
import { employeeNotificationsKey } from '../notifications/api';
import { leaveApi, type AbsenceDetail } from './api';

export function useLeaveKey(organizationSlug: string) {
  const { user } = useAccount();
  return ['leave', user.id, organizationSlug] as const;
}

export function useLeaveWorkspace(organizationSlug: string) {
  return useQuery({
    queryKey: [...useLeaveKey(organizationSlug), 'workspace'],
    queryFn: () => leaveApi.workspace(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
}

export function useLeaveRecord(organizationSlug: string, id: string) {
  return useQuery({
    queryKey: [...useLeaveKey(organizationSlug), 'record', id],
    queryFn: () => leaveApi.record(organizationSlug, id),
    retry: false,
    meta: { errorDisplay: 'inline' },
  });
}

export function useLeaveOptions(organizationSlug: string, enabled = true) {
  return useQuery({
    queryKey: [...useLeaveKey(organizationSlug), 'request-options'],
    queryFn: () => leaveApi.requestOptions(organizationSlug),
    enabled,
    meta: { errorDisplay: 'inline' },
  });
}

export function useLeaveApproverSuggestions(
  organizationSlug: string,
  startOn: string,
  endOn: string,
  enabled: boolean,
) {
  return useQuery({
    queryKey: [...useLeaveKey(organizationSlug), 'approver-suggestions', startOn, endOn],
    queryFn: () => leaveApi.approverSuggestions(organizationSlug, startOn, endOn),
    enabled: enabled && Boolean(startOn && endOn && startOn <= endOn),
    retry: false,
    meta: { errorDisplay: 'inline' },
  });
}

export function useLeaveMutation<Variables>(
  organizationSlug: string,
  submit: (variables: Variables) => Promise<AbsenceDetail>,
) {
  const queryClient = useQueryClient();
  const { user } = useAccount();
  const queryKey = useLeaveKey(organizationSlug);

  return useMutation({
    mutationFn: submit,
    meta: { errorDisplay: 'inline' },
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey }),
        queryClient.invalidateQueries({
          queryKey: employeeNotificationsKey(user.id, organizationSlug),
        }),
        queryClient.invalidateQueries({
          queryKey: timeReportingQueryKey(user.id, organizationSlug),
        }),
      ]),
    onError: (error) => {
      if (error instanceof ApiError && [403, 404, 409, 422].includes(error.status)) {
        return queryClient.invalidateQueries({ queryKey });
      }
    },
  });
}
