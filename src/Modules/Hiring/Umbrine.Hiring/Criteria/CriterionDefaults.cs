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

    internal CriterionScaleDefaults Detail() =>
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
    HiringAccess access,
    IActorContextAccessor actors,
    TimeProvider clock
) : ICriterionDefaults
{
    public async Task<CriterionScaleDefaults> GetAsync(CancellationToken token)
    {
        await access.RequireAsync(false, token);
        return await ReadAsync(token);
    }

    internal async Task<CriterionScaleDefaults> ReadAsync(CancellationToken token) =>
        (await db.CriterionDefaults.AsNoTracking().SingleOrDefaultAsync(token))?.Detail()
        ?? new(0, CriterionRatingScales.Proficiency);

    public async Task<CriterionScaleDefaults> SaveAsync(
        SaveCriterionScaleDefaults request,
        CancellationToken token
    )
    {
        await access.RequireAsync(true, token);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var row = await db.CriterionDefaults.SingleOrDefaultAsync(token);
        var isNew = row is null;
        row ??= CriterionDefaultsRow.Create(db.RequiredOrganization);
        row.Change(request);
        if (isNew)
            db.CriterionDefaults.Add(row);

        var result = row.Detail();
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
            await db.SaveChangesAsync(token);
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

        await transaction.CommitAsync(token);
        return result;
    }
}
