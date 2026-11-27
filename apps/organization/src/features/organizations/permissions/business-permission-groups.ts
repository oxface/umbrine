// Presentation taxonomy only. Permission keys and authorization remain owned by the modules.
const moduleLabels = [
  ['growth', 'roles.moduleGrowth'],
  ['handbook', 'roles.moduleHandbook'],
  ['hiring', 'roles.moduleHiring'],
  ['organization', 'roles.moduleOrganization'],
  ['personnel', 'roles.modulePersonnel'],
  ['projects', 'roles.moduleProjects'],
  ['time-reporting', 'roles.moduleTimeReporting'],
] as const;

export const permissionModuleLabelKeys: ReadonlyMap<string, (typeof moduleLabels)[number][1]> =
  new Map(moduleLabels);

const groupLabels = [
  ['growth.framework', 'permissionGroup.framework'],
  ['growth.mentoring', 'permissionGroup.mentoring'],
  ['growth.objective', 'permissionGroup.objectives'],
  ['growth.review', 'permissionGroup.performanceReviews'],
  ['growth.roadmap', 'permissionGroup.roadmaps'],
  ['handbook.pages', 'permissionGroup.handbookPages'],
  ['hiring.candidates', 'permissionGroup.candidates'],
  ['hiring.considerations', 'permissionGroup.considerations'],
  ['hiring.criteria', 'permissionGroup.criteria'],
  ['hiring.interview-content', 'permissionGroup.interviewContent'],
  ['hiring.interviewers', 'permissionGroup.interviewers'],
  ['hiring.opening-types', 'permissionGroup.openingTypes'],
  ['hiring.openings', 'permissionGroup.openings'],
  ['organization.structure', 'permissionGroup.structure'],
  ['organization.support', 'permissionGroup.supportAccess'],
  ['personnel.absence', 'permissionGroup.absence'],
  ['personnel.people', 'permissionGroup.people'],
  ['personnel.people.assign-hr', 'permissionGroup.responsibility'],
  ['personnel.people.assign-role-profile', 'permissionGroup.jobProfiles'],
  ['personnel.people.link-accounts', 'permissionGroup.accountLinks'],
  ['personnel.onboarding.manage', 'permissionGroup.onboarding'],
  ['personnel.onboarding.maintain-presets', 'permissionGroup.onboarding'],
  ['personnel.people.manage-affiliations', 'permissionGroup.personnelRelationships'],
  ['personnel.people.manage-reporting-lines', 'permissionGroup.personnelRelationships'],
  ['personnel.offboarding.manage', 'permissionGroup.offboarding'],
  ['personnel.offboarding.maintain-presets', 'permissionGroup.offboarding'],
  ['personnel.probation', 'permissionGroup.probation'],
  ['projects.assignments', 'permissionGroup.projectAssignments'],
  ['projects.catalogue', 'permissionGroup.projectCatalogue'],
  ['time-reporting.absence-adjustments', 'permissionGroup.timeReportingCoverage'],
  ['time-reporting.coverage', 'permissionGroup.timeReportingCoverage'],
  ['time-reporting.months', 'permissionGroup.timeReportingCoverage'],
  ['time-reporting.settings', 'permissionGroup.timeReportingSettings'],
] as const;

type PermissionSubgroup = (typeof groupLabels)[number][1] | 'permissionGroup.other';
const permissionGroups: ReadonlyMap<string, PermissionSubgroup> = new Map(groupLabels);

export function permissionSubgroup(key: string): PermissionSubgroup {
  const [module, area] = key.split('.');
  return (
    permissionGroups.get(key) ??
    permissionGroups.get(`${module}.${area}`) ??
    'permissionGroup.other'
  );
}
