using System.Globalization;
using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;

namespace Umbrine.Inference.Allowance;

internal sealed class AllowanceAdministration(AllowancePolicyDbContext db, TimeProvider clock)
    : IAllowanceAdministration
{
    public async Task<AllowanceOverview> GetAsync(string scope, CancellationToken token)
    {
        ValidateScope(scope);
        var row = await db.Limits.AsNoTracking().SingleOrDefaultAsync(x => x.Scope == scope, token);
        var month = clock.GetUtcNow().ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var usage = await db
            .Usage.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Scope == scope && x.Month == month, token);
        return new(
            scope,
            row is null ? new(0, 0, 0) : Policy(row),
            new(month, usage?.Calls ?? 0, usage?.Tokens ?? 0)
        );
    }

    public async Task<AllowanceOverview> ChangeAsync(
        string scope,
        ChangeAllowance change,
        AllowanceAdministrator administrator,
        CancellationToken token
    )
    {
        ValidateScope(scope);
        if (
            string.IsNullOrWhiteSpace(administrator.Issuer)
            || string.IsNullOrWhiteSpace(administrator.Subject)
            || administrator.Issuer.Length > 500
            || administrator.Subject.Length > 300
        )
            throw new AllowancePolicyValidationException();

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            // Same boundary as reservation: a policy change is ordered against newly admitted work.
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(882417905)", token);
            var row = await db.Limits.SingleOrDefaultAsync(x => x.Scope == scope, token);
            var before = row is null ? new AllowancePolicy(0, 0, 0) : Policy(row);
            if (row is null)
            {
                row = InferenceLimitRow.Create(scope);
                db.Limits.Add(row);
            }

            row.Revise(change);
            var after = Policy(row);
            var now = clock.GetUtcNow();
            var actorKey = JsonSerializer.Serialize(
                new[] { administrator.Issuer, administrator.Subject }
            );
            new EfAudit<AllowancePolicyDbContext>(db).Stage(
                new AuditEntry(
                    Guid.CreateVersion7(now),
                    now,
                    new ActorContext(Actor.Human(new ActorId(actorKey))),
                    "inference",
                    "allowance.changed",
                    "allowance-policy",
                    scope,
                    "accepted",
                    1,
                    JsonSerializer.SerializeToElement(
                        new AllowancePolicyChangedV1(
                            administrator.DisplayName,
                            administrator.Issuer,
                            administrator.Subject,
                            change.Reason.Trim(),
                            before,
                            after
                        )
                    ),
                    tenantKey: scope == "installation" ? null : scope
                )
            );

            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
        }
        finally
        {
            db.ChangeTracker.Clear();
        }

        return await GetAsync(scope, token);
    }

    public async Task<PagedResult<AllowanceHistoryEntry>> HistoryAsync(
        string scope,
        PageRequest page,
        CancellationToken token
    )
    {
        ValidateScope(scope);
        var offset = page.Offset;
        // Only the workforce login can append to this staff ledger; customer preference audit is separate.
        var query = db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x =>
                x.SubjectType == "allowance-policy"
                && x.SubjectKey == scope
                && x.TenantKey == (scope == "installation" ? null : scope)
            );
        var count = await query.CountAsync(token);
        var rows = await query
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(token);
        var entries = rows.Select(x => new AllowanceHistoryEntry(
                x.Id,
                x.OccurredAt,
                x.ActorKey!,
                x.Action,
                x.SchemaVersion,
                x.Action == "allowance.changed" && x.SchemaVersion == 1
                    ? x.Details.Deserialize<AllowancePolicyChangedV1>()
                    : null
            ))
            .ToArray();
        return new(entries, page.PageIndex, page.PageSize, count);
    }

    private static AllowancePolicy Policy(InferenceLimitRow row) =>
        new(row.MonthlyCalls, row.MonthlyTokens, row.Version);

    private static void ValidateScope(string scope)
    {
        if (
            scope != "installation"
            && (!Guid.TryParseExact(scope, "D", out var organization) || organization == Guid.Empty)
        )
            throw new AllowancePolicyValidationException();
    }
}
