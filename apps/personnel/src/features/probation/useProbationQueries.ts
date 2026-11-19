import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { probationApi, type CaseDetail } from './api';

const inline = { errorDisplay: 'inline' } as const;

export function useProbationQueries(organizationSlug: string) {
  const { user } = useAccount();
  const client = useQueryClient();
  const root = ['personnel-probation', user.id, organizationSlug];
  const cases = [...root, 'cases'];
  const presets = [...root, 'presets'];
  return {
    root,
    cases,
    presets,
    caseDetail: (id: string) => [...root, 'case', id],
    acceptCase: (data: CaseDetail) => {
      client.setQueryData([...root, 'case', data.case.id], data);
      void client.invalidateQueries({ queryKey: cases });
    },
    refreshCase: (id: string) => client.invalidateQueries({ queryKey: [...root, 'case', id] }),
    refreshPresets: () => client.invalidateQueries({ queryKey: presets }),
  };
}

export function useProbationMembers(organizationSlug: string, enabled = true) {
  const { root } = useProbationQueries(organizationSlug);
  return useQuery({
    queryKey: [...root, 'members'],
    queryFn: () => probationApi.members(organizationSlug),
    meta: inline,
    enabled,
  });
}
