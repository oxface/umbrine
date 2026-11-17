using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Framework;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.Experience;

internal sealed class ExperiencePolicies(
    GrowthDbContext db,
    FrameworkAuthorization authorization,
    GrowthAudit audit
) : IExperiencePolicies
{
    public async Task<ExperiencePolicy?> GetAsync(CancellationToken cancellationToken)
    {
        await authorization.EnsureCanViewFrameworkAsync(cancellationToken);
        return await CurrentAsync(db, cancellationToken);
    }

    internal static async Task<ExperiencePolicy?> CurrentAsync(
        GrowthDbContext db,
        CancellationToken cancellationToken
    ) =>
        (
            await db
                .ExperiencePolicies.AsNoTracking()
                .OrderByDescending(x => x.Revision)
                .FirstOrDefaultAsync(cancellationToken)
        )?.Detail();

    public async Task<ExperiencePolicy> ApplyAsync(
        ApplyExperiencePolicy request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainFrameworkAsync(cancellationToken);
        if (
            request.ActiveMonthsPerXp is <= 0 or > 1000000
            || decimal.Round(request.ActiveMonthsPerXp, 4) != request.ActiveMonthsPerXp
            || string.IsNullOrWhiteSpace(request.Description)
            || request.Description.Length > 4000
        )
            throw new GrowthValidationException("growth.experience.policy-invalid");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var current = await CurrentAsync(db, cancellationToken);
        if ((current?.Revision ?? 0) != request.ExpectedRevision)
            throw new GrowthConflictException();
        var row = new ExperiencePolicyRow
        {
            OrganizationId = db.RequiredOrganization,
            Revision = request.ExpectedRevision + 1,
            ActiveMonthsPerXp = request.ActiveMonthsPerXp,
            Description = request.Description.Trim(),
        };
        db.ExperiencePolicies.Add(row);
        audit.Stage(
            "experience-policy",
            db.RequiredOrganization,
            row.Revision,
            "experience-policy.applied",
            row.Detail()
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new GrowthConflictException();
        }

        await transaction.CommitAsync(cancellationToken);
        return row.Detail();
    }
}
