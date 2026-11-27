using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed class WorkflowEmailPreferences(
    IDbContextFactory<AccessDbContext> contexts,
    AccessAuthorization authorization
) : IWorkflowEmailPreferences
{
    public async Task<WorkflowEmailPreference> GetAsync(CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        var enabled = await db.Set<WorkflowEmailPreferenceRow>()
            .Where(row =>
                row.OrganizationId == member.OrganizationId && row.UserId == member.UserId
            )
            .Select(row => (bool?)row.EmailEnabled)
            .SingleOrDefaultAsync(cancellationToken);
        return new(enabled ?? true);
    }

    public async Task<WorkflowEmailPreference> SaveAsync(
        WorkflowEmailPreference preference,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO access.workflow_email_preferences ("OrganizationId", "UserId", "EmailEnabled")
            VALUES ({member.OrganizationId}, {member.UserId}, {preference.EmailEnabled})
            ON CONFLICT ("OrganizationId", "UserId")
            DO UPDATE SET "EmailEnabled" = EXCLUDED."EmailEnabled"
            """,
            cancellationToken
        );
        return preference;
    }

    internal static IQueryable<Guid> EmailDisabledUsers(AccessDbContext db, Guid organizationId) =>
        db.Set<WorkflowEmailPreferenceRow>()
            .Where(row => row.OrganizationId == organizationId && !row.EmailEnabled)
            .Select(row => row.UserId);
}
