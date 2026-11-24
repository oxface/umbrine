import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import {
  reportingSettingsApi,
  reportingCoverageKey,
  reportingSettingsKey,
  type ReportingSettingsWorkspace,
  type SaveReportingSettings,
} from './api';

export function useReportingSettings(organizationSlug: string) {
  const { user } = useAccount();
  const client = useQueryClient();
  const queryKey = reportingSettingsKey(user.id, organizationSlug);
  const workspace = useQuery({
    queryKey,
    queryFn: () => reportingSettingsApi.get(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });

  const save = useMutation({
    mutationFn: (body: SaveReportingSettings) => reportingSettingsApi.save(organizationSlug, body),
    meta: { errorDisplay: 'inline' },
    onSuccess: async (settings) => {
      await client.cancelQueries({ queryKey });
      client.setQueryData<ReportingSettingsWorkspace>(
        queryKey,
        (current) => current && { ...current, settings },
      );
      await client.invalidateQueries({ queryKey: reportingCoverageKey(user.id, organizationSlug) });
    },
  });

  const reload = useMutation({
    mutationFn: () => reportingSettingsApi.get(organizationSlug),
    meta: { errorDisplay: 'inline' },
    onSuccess: async (result) => {
      await client.cancelQueries({ queryKey });
      client.setQueryData(queryKey, result);
    },
  });

  return { workspace, save, reload };
}
