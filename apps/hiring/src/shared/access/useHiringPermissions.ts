import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { accessApi } from '@/shared/access/api';
export function useHiringPermissions(organizationSlug: string) {
  const account = useAccount();
  const query = useQuery({
    queryKey: ['permissions', account.user.id, organizationSlug],
    queryFn: () => accessApi.permissions(organizationSlug),
    meta: { errorDisplay: 'inline' },
  });
  const has = (name: string) => query.data?.includes(name) ?? false;
  return {
    ...query,
    canMaintainCandidates: has('hiring.candidates.maintain'),
    canViewCandidates: has('hiring.candidates.view') || has('hiring.candidates.maintain'),
    canDecideConsiderations: has('hiring.considerations.decide'),
    canMaintainConsiderations: has('hiring.considerations.maintain'),
    canViewConsiderations:
      (has('hiring.candidates.view') || has('hiring.candidates.maintain')) &&
      (has('hiring.considerations.view') || has('hiring.considerations.maintain')),

    canMaintainContent: has('hiring.interview-content.maintain'),
    canViewContent:
      has('hiring.interview-content.view') || has('hiring.interview-content.maintain'),
    canMaintainInterviewers: has('hiring.interviewers.maintain'),
    canViewInterviewers: has('hiring.interviewers.view') || has('hiring.interviewers.maintain'),
    canMaintain: has('hiring.criteria.maintain'),
    canViewCriteria: has('hiring.criteria.view') || has('hiring.criteria.maintain'),
    canMaintainOpenings: has('hiring.openings.maintain'),
    canViewTypes: has('hiring.opening-types.view') || has('hiring.opening-types.maintain'),
    canMaintainTypes: has('hiring.opening-types.maintain'),
  };
}
