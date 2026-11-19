import { useMutation, useQueryClient } from '@tanstack/react-query';
import type { CaseDetail } from './api';
import { useProbationQueries } from './useProbationQueries';

export function useCaseMutation<T>(
  organizationSlug: string,
  caseId: string,
  mutate: (input: T) => Promise<CaseDetail>,
) {
  const { acceptCase, refreshCase, caseDetail } = useProbationQueries(organizationSlug);
  const client = useQueryClient();
  return useMutation({
    mutationFn: mutate,
    onSuccess: acceptCase,
    onError: (error) => {
      const status = 'status' in error ? Number(error.status) : 0;
      if ([401, 403, 404].includes(status))
        void client.resetQueries({ queryKey: caseDetail(caseId) });
      else if (status === 409) void refreshCase(caseId);
    },
    meta: { errorDisplay: 'inline' },
  });
}
