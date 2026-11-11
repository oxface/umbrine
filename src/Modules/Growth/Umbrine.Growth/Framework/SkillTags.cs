using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.Framework;

internal sealed class SkillTags(
    GrowthDbContext db,
    FrameworkAuthorization authorization,
    FrameworkAudit audit,
    TimeProvider clock
) : ISkillTags
{
    public async Task<IReadOnlyList<SkillTag>> ListAsync(CancellationToken cancellationToken)
    {
        await authorization.EnsureCanViewFrameworkAsync(cancellationToken);
        return await db
            .Tags.AsNoTracking()
            .OrderBy(x => x.Group)
            .ThenBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Select(x => new SkillTag(x.Id, x.Name, x.Group, x.Version))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<SkillTag> CreateAsync(
        CreateSkillTag request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainFrameworkAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var tag = SkillTagRow.Create(
            db.RequiredOrganization,
            clock.GetUtcNow(),
            request.Name,
            request.Group
        );
        db.Tags.Add(tag);
        audit.Stage("skill-tag", tag.Id, tag.Version, "skill-tag.created", tag.ToDetail());
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return tag.ToDetail();
    }

    public async Task<SkillTag> SaveAsync(
        Guid id,
        SaveSkillTag request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainFrameworkAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var tag =
            await db.Tags.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new GrowthNotFoundException();
        tag.EnsureVersionMatches(request.ExpectedVersion);
        tag.Edit(request.Name, request.Group);
        audit.Stage("skill-tag", tag.Id, tag.Version, "skill-tag.changed", tag.ToDetail());
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return tag.ToDetail();
    }

    private async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new GrowthConflictException();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new GrowthValidationException("growth.tag.duplicate");
        }
    }
}
