import type { GrantAdministration } from '../api';

export function activeMemberRoles(data: GrantAdministration, userId: string) {
  return data.roles.filter(
    (role) =>
      role.isActive &&
      data.roleMemberships.some(
        (assignment) =>
          assignment.roleId === role.id && assignment.userId === userId && assignment.isAssigned,
      ),
  );
}
