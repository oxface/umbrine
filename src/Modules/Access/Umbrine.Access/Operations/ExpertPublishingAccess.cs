using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access.Operations;

internal sealed class ExpertPublishingAccess(
    IDbContextFactory<AccessDbContext> contexts,
    IDbContextFactory<OrganizationOperationsDbContext> operations,
    AccessAuthorization authorization,
    IActorContextAccessor actors,
    TimeProvider clock
) : IExpertPublishingAccess
{
    public async Task<ExpertPublishingAvailability> GetAsync(CancellationToken cancellationToken)
    {
        await using var access = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireAdministratorAsync(access, cancellationToken);
        await using var db = await operations.CreateDbContextAsync(cancellationToken);
        return await ExpertPublishingAdministration.ReadAsync(
            db,
            member.OrganizationId,
            cancellationToken
        );
    }

    public async Task<ExpertPublishingAvailability> ChangeAsync(
        ChangeExpertPublishingSetting change,
        CancellationToken cancellationToken
    )
    {
        await using var access = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireAdministratorAsync(access, cancellationToken);
        await using var db = await operations.CreateDbContextAsync(cancellationToken);
        var organization = await db.Organizations.SingleAsync(
            row => row.Id == member.OrganizationId,
            cancellationToken
        );
        if (organization.ChangeExpertPublishing(change))
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                cancellationToken
            );
            OperationsAudit.Stage(
                db,
                clock.GetUtcNow(),
                actors.Current,
                organization.Id,
                organization.Id,
                "organization.expert-publishing-changed",
                change
            );
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new AccessConflictException();
            }
        }

        return await ExpertPublishingAdministration.ReadAsync(
            db,
            organization.Id,
            cancellationToken
        );
    }

    public async Task EnsureAvailableAsync(CancellationToken cancellationToken)
    {
        await using var access = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(access, cancellationToken);
        await using var db = await operations.CreateDbContextAsync(cancellationToken);
        var available = await ExpertPublishingAdministration.ReadAsync(
            db,
            member.OrganizationId,
            cancellationToken
        );
        if (
            !available.OrganizationEnabled
            || !available.Policy.Entitled
            || !available.Policy.RolloutEligible
        )
            throw new AccessValidationException("organization.expert-publishing-unavailable");
    }
}
