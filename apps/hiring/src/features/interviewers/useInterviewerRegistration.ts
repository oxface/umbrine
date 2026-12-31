import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { interviewersApi, type InterviewerExpertise, type InterviewerPool } from './api';

/** Registers one Personnel identity in the organization registry. */
export function useRegisterInterviewer(
  organizationSlug: string,
  onRegistered: (profile: InterviewerExpertise) => void,
) {
  const account = useAccount();
  const client = useQueryClient();
  return useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (personId: string) => interviewersApi.register(organizationSlug, personId),
    onSuccess: async (profile) => {
      await client.invalidateQueries({
        queryKey: ['interviewer-registry', account.user.id, organizationSlug],
      });
      onRegistered(profile);
    },
  });
}

/**
 * Registers the selected people and adds them to the Opening pool in one server command.
 * A refusal, such as a pool changed since `expectedVersion`, commits neither registrations nor
 * the pool change, so only the pool is refreshed for a retry.
 */
export function useRegisterOpeningInterviewers(
  organizationSlug: string,
  openingSlug: string,
  onRegistered: (pool: InterviewerPool) => void,
) {
  const account = useAccount();
  const client = useQueryClient();
  const poolKey = ['opening-interviewer-pool', account.user.id, organizationSlug, openingSlug];
  return useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (request: { expectedVersion: InterviewerPool['version']; personIds: string[] }) =>
      interviewersApi.registerForOpening(organizationSlug, openingSlug, request),
    onSuccess: async (pool) => {
      await client.cancelQueries({ queryKey: poolKey });
      client.setQueryData(poolKey, pool);
      await Promise.all([
        client.invalidateQueries({
          queryKey: ['interviewer-registry', account.user.id, organizationSlug],
        }),
        client.invalidateQueries({
          queryKey: ['interviewer-registration-candidates', account.user.id, organizationSlug],
        }),
        client.invalidateQueries({
          queryKey: ['interviewer-candidates', account.user.id, organizationSlug, openingSlug],
        }),
        client.invalidateQueries({
          queryKey: ['opening-history', account.user.id, organizationSlug, openingSlug],
        }),
        client.invalidateQueries({
          queryKey: ['interview-preparation', account.user.id, organizationSlug],
        }),
      ]);
      onRegistered(pool);
    },
    onError: () => client.invalidateQueries({ queryKey: poolKey }),
  });
}
