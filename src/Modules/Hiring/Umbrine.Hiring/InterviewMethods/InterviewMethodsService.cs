using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.InterviewMethods;
using Umbrine.Hiring.InterviewContent;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.InterviewMethods;

internal sealed class InterviewMethodsService(
    HiringDbContext db,
    InterviewContentAuthorization authorization,
    IBusinessPermissions permissions,
    IActorContextAccessor actors,
    TimeProvider clock
) : IInterviewMethods
{
    public async Task<InterviewMethodProfile> GetOrganizationAsync(
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewContentAsync(cancellationToken);
        var row = await db
            .OrganizationInterviewMethods.AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        return new(
            row?.Version ?? 0,
            row?.Instructions ?? "",
            await permissions.IsAllowedAsync(
                InterviewContentPermissions.Maintain,
                cancellationToken
            )
        );
    }

    public async Task<InterviewMethodProfile> GetPersonalAsync(CancellationToken cancellationToken)
    {
        await authorization.EnsureCanViewContentAsync(cancellationToken);
        var ownerId = authorization.CurrentUserId;
        var row = await db
            .PersonalInterviewMethods.AsNoTracking()
            .SingleOrDefaultAsync(x => x.OwnerId == ownerId, cancellationToken);
        return new(row?.Version ?? 0, row?.Instructions ?? "", true);
    }

    public async Task<InterviewMethodContext> GetContextAsync(CancellationToken cancellationToken)
    {
        await authorization.EnsureCanViewContentAsync(cancellationToken);
        return await InterviewMethodQueries.GetContextAsync(
            db,
            authorization.CurrentUserId,
            cancellationToken
        );
    }

    public async Task<InterviewMethodProfile> SaveOrganizationAsync(
        SaveInterviewMethod request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainContentAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await db.OrganizationInterviewMethods.SingleOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            row = OrganizationInterviewMethod.Create(db.RequiredOrganization);
            db.OrganizationInterviewMethods.Add(row);
        }

        row.Change(request);
        var result = new InterviewMethodProfile(row.Version, row.Instructions, true);
        await CommitChangeAsync(
            "organization-interview-method",
            db.RequiredOrganization.ToString("D"),
            result,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<InterviewMethodProfile> SavePersonalAsync(
        SaveInterviewMethod request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewContentAsync(cancellationToken);
        var ownerId = authorization.CurrentUserId;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await db.PersonalInterviewMethods.SingleOrDefaultAsync(
            x => x.OwnerId == ownerId,
            cancellationToken
        );
        if (row is null)
        {
            row = PersonalInterviewMethod.Create(db.RequiredOrganization, ownerId);
            db.PersonalInterviewMethods.Add(row);
        }

        row.Change(request);
        var result = new InterviewMethodProfile(row.Version, row.Instructions, true);
        // Personal text is excluded from generic audit payloads. The row and private native input
        // retain it; organization-wide audit readers must not gain access through this event.
        await CommitChangeAsync(
            "personal-interview-method",
            ownerId.ToString("D"),
            new { row.Version },
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task CommitChangeAsync(
        string subjectType,
        string subjectId,
        object details,
        CancellationToken cancellationToken
    )
    {
        var now = clock.GetUtcNow();
        new EfAudit<HiringDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "hiring",
                subjectType + ".updated",
                subjectType,
                subjectId,
                "accepted",
                1,
                JsonSerializer.SerializeToElement(details),
                tenantKey: db.RequiredOrganizationKey
            )
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new HiringConflictException();
        }
    }
}
