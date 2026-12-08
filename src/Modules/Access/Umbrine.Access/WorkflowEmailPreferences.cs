using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed class WorkflowEmailPreferences(
    IDbContextFactory<AccessDbContext> contexts,
    AccessAuthorization authorization,
    TimeProvider clock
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
        // Email starts enabled, so only a disabled-to-enabled change moves the coverage start.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO access.workflow_email_preferences ("OrganizationId", "UserId", "EmailEnabled")
            VALUES ({member.OrganizationId}, {member.UserId}, {preference.EmailEnabled})
            ON CONFLICT ("OrganizationId", "UserId")
            DO UPDATE SET
                "EmailEnabled" = EXCLUDED."EmailEnabled",
                "EmailEnabledSince" = CASE
                    WHEN EXCLUDED."EmailEnabled" AND NOT workflow_email_preferences."EmailEnabled"
                        THEN {clock.GetUtcNow()}
                    ELSE workflow_email_preferences."EmailEnabledSince"
                END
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
