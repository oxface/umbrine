// Grant prerequisites for Hiring actions. Record ownership and authoritative write admission remain on the server.
export function hiringPermissions(effective: readonly string[]) {
  const has = (name: string) => effective.includes(name);
  const canViewCandidates = has('hiring.candidates.view') || has('hiring.candidates.maintain');
  const canViewOpenings =
    has('hiring.openings.view') || has('hiring.openings.maintain') || has('hiring.openings.review');
  const canViewConsiderations =
    canViewCandidates &&
    canViewOpenings &&
    (has('hiring.considerations.view') || has('hiring.considerations.maintain'));
  return {
    canMaintainCandidates: has('hiring.candidates.maintain'),
    canViewCandidates,
    canViewOpenings,
    canViewConsiderations,
    canMaintainConsiderations:
      canViewCandidates && canViewOpenings && has('hiring.considerations.maintain'),
    canDecideConsiderations: canViewConsiderations && has('hiring.considerations.decide'),
    canMaintainContent: has('hiring.interview-content.maintain'),
    canConfigureInterviewReportFormat: has('hiring.interview-report-format.configure'),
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
