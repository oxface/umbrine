using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Criteria;

internal sealed class CriterionDefaultsRow
{
    public Guid OrganizationId { get; private set; }
    public long Version { get; private set; }
    public string LevelsJson { get; private set; } = "[]";

    internal static CriterionDefaultsRow Create(Guid organization) =>
        new() { OrganizationId = organization };

    internal CriterionScaleDefaults ToDetail() =>
        new(Version, JsonSerializer.Deserialize<RatingScaleLevel[]>(LevelsJson)!);

    internal void Change(SaveCriterionScaleDefaults request)
    {
        if (Version != request.ExpectedVersion)
            throw new HiringConflictException();
        CriterionContentPolicy.ValidateScale(request.Levels);
        LevelsJson = JsonSerializer.Serialize(request.Levels);
        Version++;
    }
}

internal sealed class CriterionDefaults(
    HiringDbContext db,
    CriterionAuthorization authorization,
    IActorContextAccessor actors,
    TimeProvider clock
) : ICriterionDefaults
{
    public async Task<CriterionScaleDefaults> GetAsync(CancellationToken cancellationToken)
    {
        await authorization.EnsureCanViewCriteriaAsync(cancellationToken);
        return await ReadDefaultsAsync(cancellationToken);
    }

    private async Task<CriterionScaleDefaults> ReadDefaultsAsync(
        CancellationToken cancellationToken
    ) =>
        (
            await db.CriterionDefaults.AsNoTracking().SingleOrDefaultAsync(cancellationToken)
        )?.ToDetail() ?? new(0, CriterionRatingScales.Proficiency);

    public async Task<CriterionScaleDefaults> SaveAsync(
        SaveCriterionScaleDefaults request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainCriteriaAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await db.CriterionDefaults.SingleOrDefaultAsync(cancellationToken);
        var isNew = row is null;
        row ??= CriterionDefaultsRow.Create(db.RequiredOrganization);
        row.Change(request);
        if (isNew)
            db.CriterionDefaults.Add(row);

        var result = row.ToDetail();
        var now = clock.GetUtcNow();
        new EfAudit<HiringDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "hiring",
                "criterion-defaults.updated",
                "criterion-defaults",
                db.RequiredOrganization.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(result),
                tenantKey: db.RequiredOrganization.ToString("D")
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

        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
