using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

// One definition of a role contribution for authorization and admitted member discovery.
internal static class BusinessRoleQueries
{
    internal static IQueryable<ActiveBusinessRoleAssignment> ActiveAssignments(
        AccessDbContext db,
        Guid organizationId
    ) =>
        from assignment in db.BusinessRoleMemberships.AsNoTracking()
        join role in db.BusinessRoles.AsNoTracking()
            on new { assignment.OrganizationId, Id = assignment.RoleId } equals new
            {
                role.OrganizationId,
                role.Id,
            }
        join membership in db.Memberships.AsNoTracking()
            on new { assignment.OrganizationId, assignment.UserId } equals new
            {
                membership.OrganizationId,
                membership.UserId,
            }
        where
            assignment.OrganizationId == organizationId
            && assignment.IsAssigned
            && role.IsActive
            && membership.IsActive
        select new ActiveBusinessRoleAssignment { UserId = assignment.UserId, Role = role };
}

internal sealed class ActiveBusinessRoleAssignment
{
    public Guid UserId { get; init; }
    public required BusinessRoleRow Role { get; init; }
}
