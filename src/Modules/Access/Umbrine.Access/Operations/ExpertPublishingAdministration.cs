using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;

namespace Umbrine.Access.Operations;

internal sealed class ExpertPublishingAdministration(
    IDbContextFactory<OrganizationOperationsDbContext> contexts,
    TimeProvider clock
) : IExpertPublishingAdministration
{
    private const string Action = "operator.expert-publishing-changed";

    public async Task<ExpertPublishingAvailability> GetAsync(
        Guid organizationId,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await ReadAsync(db, organizationId, cancellationToken);
    }

    public async Task<ExpertPublishingAvailability> ChangeAsync(
        Guid organizationId,
        ChangeExpertPublishingPolicy change,
        WorkforceOperator staff,
        CancellationToken cancellationToken
    )
    {
        if (change.Reason?.Trim() is not { Length: > 0 and <= 500 } reason || reason.Contains('\0'))
            throw new AccessValidationException("operator.reason-required");

        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var key = $"access:expert-publishing:{organizationId:D}";
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
            cancellationToken
        );
        var before = await ReadAsync(db, organizationId, cancellationToken);
        var current = await db.ExpertPublishing.SingleOrDefaultAsync(
            row => row.OrganizationId == organizationId,
            cancellationToken
        );
        var decision = current ?? new ExpertPublishingDecision { OrganizationId = organizationId };
        if (!decision.Change(change))
            return before;

        if (current is null)
            db.ExpertPublishing.Add(decision);

        var after = before with { Policy = decision.Policy };
        OperationsAudit.Stage(
            db,
            clock.GetUtcNow(),
            OperationsAudit.StaffActor(staff),
            organizationId,
            organizationId,
            Action,
            new ExpertPublishingChange(staff.Name, reason, before.Policy, after.Policy)
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return after;
    }

    public async Task<PagedResult<ExpertPublishingHistory>> HistoryAsync(
        Guid organizationId,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await OperationsAudit.ListAsync(
            db,
            organizationId,
            Action,
            page,
            row => new ExpertPublishingHistory(
                row.Id,
                row.OccurredAt,
                row.ActorKey!,
                row.Action,
                row.SchemaVersion,
                row.Details.Deserialize<ExpertPublishingChange>()!
            ),
            cancellationToken
        );
    }

    internal static async Task<ExpertPublishingAvailability> ReadAsync(
        OrganizationOperationsDbContext db,
        Guid organizationId,
        CancellationToken cancellationToken
    ) =>
        await (
            from organization in db.Organizations.AsNoTracking()
            where organization.Id == organizationId
            join policy in db.ExpertPublishing.AsNoTracking()
                on organization.Id equals policy.OrganizationId
                into decisions
            from policy in decisions.DefaultIfEmpty()
            select new ExpertPublishingAvailability(
                policy == null
                    ? ExpertPublishingPolicy.Default
                    : new(policy.Entitled, policy.RolloutEligible, policy.Version),
                organization.ExpertPublishingEnabled,
                organization.Version
            )
        ).SingleAsync(cancellationToken);
}
