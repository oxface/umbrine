using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Umbrine.Inference.Allowance;

public sealed class InferenceAllowanceException(string code) : Exception(code)
{
    public string Code { get; } = code;
}

// Policy ceilings and usage are persisted independently of provider configuration.
// Reservation is committed before provider execution and never refunded on uncertain failure.
public interface IInferenceAllowance
{
    Task<bool> IsConfiguredAsync(Guid organization, CancellationToken token);
    Task ReserveAsync(Guid organization, long tokens, CancellationToken token);
}

public sealed partial class InferenceAllowance(
    InferenceUsageDbContext db,
    TimeProvider clock,
    ILogger<InferenceAllowance>? logger = null
) : IInferenceAllowance, IInferenceRunJournal
{
    public async Task<bool> IsConfiguredAsync(Guid organization, CancellationToken token)
    {
        if (
            await db
                .OrganizationSettings.AsNoTracking()
                .AnyAsync(row => row.OrganizationId == organization && !row.IsEnabled, token)
        )
            return false;

        var organizationScope = organization.ToString("D");
        return await db
                .Limits.AsNoTracking()
                .CountAsync(
                    x =>
                        (x.Scope == "installation" || x.Scope == organizationScope)
                        && x.MonthlyCalls > 0
                        && x.MonthlyTokens > 0,
                    token
                ) == 2;
    }

    public Task ReserveAsync(Guid organization, long tokens, CancellationToken token) =>
        ReserveAsync(organization, tokens, null, token);

    async Task<Guid> IInferenceRunJournal.StartAsync(
        Guid organizationId,
        long tokens,
        CancellationToken cancellationToken
    )
    {
        var id = Guid.CreateVersion7(clock.GetUtcNow());
        await ReserveAsync(organizationId, tokens, id, cancellationToken);
        return id;
    }

    async Task IInferenceRunJournal.FinishAsync(
        Guid organizationId,
        Guid runId,
        InferenceRunStatus status,
        long? reportedTokens
    )
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var finishedAt = clock.GetUtcNow();
        try
        {
            await db.Set<InferenceRun>()
                .Where(row =>
                    row.OrganizationId == organizationId
                    && row.Id == runId
                    && row.Status == InferenceRunStatus.Running
                )
                .ExecuteUpdateAsync(
                    update =>
                        update
                            .SetProperty(row => row.FinishedAt, finishedAt)
                            .SetProperty(row => row.Status, status)
                            .SetProperty(row => row.ReportedTokens, reportedTokens),
                    timeout.Token
                );
        }
        catch (Exception error)
        {
            if (logger is not null)
                LogRunWriteFailed(logger, runId, error.GetType().Name);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Inference run {RunId} completion could not be saved ({ErrorType})."
    )]
    private static partial void LogRunWriteFailed(ILogger logger, Guid runId, string errorType);

    private async Task ReserveAsync(
        Guid organization,
        long tokens,
        Guid? runId,
        CancellationToken token
    )
    {
        if (tokens < 1)
            throw new InferenceAllowanceException("inference.reservation-invalid");

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            // Serialize installation and organization usage reservations. Read current policy
            // for each reservation; policy edits do not cancel already admitted work.
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(882417905)", token);
            if (
                await db
                    .OrganizationSettings.AsNoTracking()
                    .AnyAsync(row => row.OrganizationId == organization && !row.IsEnabled, token)
            )
                throw new InferenceAllowanceException("inference.organization-disabled");

            var organizationScope = organization.ToString("D");
            var ceilings = await db
                .Limits.AsNoTracking()
                .Where(x => x.Scope == "installation" || x.Scope == organizationScope)
                .ToArrayAsync(token);
            if (
                ceilings.Length != 2
                || ceilings.Any(x => x.MonthlyCalls < 1 || x.MonthlyTokens < 1)
            )
                throw new InferenceAllowanceException("inference.allowance-unconfigured");

            var month = clock
                .GetUtcNow()
                .ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
            foreach (var ceiling in ceilings)
            {
                var scope = ceiling.Scope;
                var row = await db.Usage.SingleOrDefaultAsync(
                    x => x.Scope == scope && x.Month == month,
                    token
                );
                if (row is null)
                {
                    row = new InferenceUsageRow { Scope = scope, Month = month };
                    db.Usage.Add(row);
                }

                var policy = scope == "installation" ? "installation" : "organization";
                if (row.Calls >= ceiling.MonthlyCalls)
                    throw new InferenceAllowanceException($"inference.{policy}-call-limit");
                if (tokens > ceiling.MonthlyTokens || row.Tokens > ceiling.MonthlyTokens - tokens)
                    throw new InferenceAllowanceException($"inference.{policy}-token-limit");
                row.Calls++;
                row.Tokens += tokens;
            }

            if (runId is { } admitted)
                db.Set<InferenceRun>()
                    .Add(
                        new()
                        {
                            Id = admitted,
                            OrganizationId = organization,
                            StartedAt = clock.GetUtcNow(),
                            ReservedTokens = tokens,
                        }
                    );

            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}
