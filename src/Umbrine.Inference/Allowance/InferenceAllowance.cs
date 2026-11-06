using Microsoft.EntityFrameworkCore;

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

public sealed class InferenceAllowance(InferenceUsageDbContext db, TimeProvider clock)
    : IInferenceAllowance
{
    public async Task<bool> IsConfiguredAsync(Guid organization, CancellationToken token)
    {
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

    public async Task ReserveAsync(Guid organization, long tokens, CancellationToken token)
    {
        if (tokens < 1)
            throw new InferenceAllowanceException("inference.reservation-invalid");

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            // Serialize installation and organization usage reservations. Read current policy
            // for each reservation; policy edits do not cancel already admitted work.
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(882417905)", token);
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

            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }
}
