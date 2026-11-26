export function projectAccess(permissions: string[]) {
  const canManageCatalogue = permissions.includes('projects.catalogue.manage');
  const canManageAssignments = permissions.includes('projects.assignments.manage');
  return {
    canManageCatalogue,
    canManageExpertRequests: permissions.includes('projects.expert-requests.manage'),
    canManageAssignments,
    canViewCatalogue: canManageCatalogue || canManageAssignments,
  };
}
