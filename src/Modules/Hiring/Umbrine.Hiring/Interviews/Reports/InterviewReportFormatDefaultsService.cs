using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Interviews.Reports;

internal sealed class InterviewReportFormatDefaultsService(
    HiringDbContext db,
    IBusinessPermissions permissions,
    IActorContextAccessor actors,
    TimeProvider clock
) : IInterviewReportFormatDefaults
{
    public async Task<InterviewReportFormatDefaults> GetAsync(CancellationToken cancellationToken)
    {
        await EnsureCanConfigureAsync(cancellationToken);
        return await ReadForAuthorizedUseAsync(cancellationToken);
    }

    /// <summary>Loads current defaults in the selected tenant without requiring settings authority.</summary>
    /// <remarks>For drafting, the caller must already have authorized access to the editable report.</remarks>
    internal async Task<InterviewReportFormatDefaults> ReadForAuthorizedUseAsync(
        CancellationToken cancellationToken
    ) =>
        await db
            .InterviewReportFormatDefaults.AsNoTracking()
            .Select(row => new InterviewReportFormatDefaults(
                row.Version,
                row.OverallSummary,
                row.CriterionFinding
            ))
            .SingleOrDefaultAsync(cancellationToken)
        ?? new(0, null, null);

    public async Task<InterviewReportFormatDefaults> SaveAsync(
        SaveInterviewReportFormatDefaults request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanConfigureAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await db.InterviewReportFormatDefaults.SingleOrDefaultAsync(cancellationToken);
        var isNew = row is null;
        row ??= InterviewReportFormatDefaultsRow.Create(db.RequiredOrganization);
        row.Change(request);
        if (isNew)
            db.InterviewReportFormatDefaults.Add(row);

        var result = new InterviewReportFormatDefaults(
            row.Version,
            row.OverallSummary,
            row.CriterionFinding
        );
        var now = clock.GetUtcNow();
        new EfAudit<HiringDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "hiring",
                "interview-report-format-defaults.updated",
                "interview-report-format-defaults",
                db.RequiredOrganizationKey,
                "accepted",
                1,
                JsonSerializer.SerializeToElement(result),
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

        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task EnsureCanConfigureAsync(CancellationToken cancellationToken)
    {
        if (
            !await permissions.IsAllowedAsync(
                InterviewReportFormatPermissions.Configure,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
    }
}
