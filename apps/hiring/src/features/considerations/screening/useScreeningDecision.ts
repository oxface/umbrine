import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { screeningApi, type ScreeningReview, type ScreeningOutcome } from './api';
export function useScreeningDecision(organizationSlug: string, considerationSlug: string) {
  const account = useAccount();
  const client = useQueryClient();
  const prefix = [account.user.id, organizationSlug, considerationSlug];
  const queryKey = ['screening-decision', ...prefix];
  const query = useQuery({
    queryKey,
    queryFn: () => screeningApi.get(organizationSlug, considerationSlug),
    refetchInterval: 15000,
    meta: { errorDisplay: 'inline' },
  });
  const record = useMutation({
    meta: { errorDisplay: 'inline', activity: 'work' },
    mutationFn: ({
      outcome,
      reason,
      basis,
    }: {
      outcome: ScreeningOutcome;
      reason: string;
      basis: ScreeningReview;
    }) =>
      screeningApi.record(organizationSlug, considerationSlug, {
        outcome,
        reason,
        expectedVersion: basis.version,
        expectedBasisVersion: basis.basisVersion,
      }),
    onSuccess: async (result) => {
      await client.cancelQueries({ queryKey });
      client.setQueryData(queryKey, result);
      await Promise.all(
        ['consideration', 'candidate-brief', 'consideration-history', 'hiring-pipeline'].map(
          (key) => client.invalidateQueries({ queryKey: [key, ...prefix] }),
        ),
      );
      await client.invalidateQueries({
        queryKey: ['considerations', account.user.id, organizationSlug],
      });
    },
    onError: () => client.invalidateQueries({ queryKey }),
  });
  return { query, record };
}
