using System.Globalization;
using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Umbrine.Inference.Allowance;

public sealed record OrganizationInferenceAllowanceOverview(
    bool IsEnabled,
    long Version,
    string Month,
    int MonthlyCalls,
    long MonthlyTokenCredits,
    int UsedCalls,
    long ReservedTokenCredits,
    int RemainingCalls,
    long RemainingTokenCredits,
    bool IsAvailable,
    bool CanManage = false
);

public sealed record ChangeOrganizationInferenceSetting(
    bool IsEnabled,
    long ExpectedVersion,
    string Reason
);

/// <summary>Reads organization funding and changes only the customer's independent inference opt-out.</summary>
/// <remarks>The caller must authorize current membership for reads and technical administration for changes.
/// Organization IDs must come from that admission; this interface cannot change staff-owned grants.</remarks>
public interface IOrganizationInferenceAllowance
{
    /// <summary>Returns only the authorized organization's monthly grant, reserved usage and preference.</summary>
    /// <remarks>Installation capacity affects availability but its ceilings and usage are never returned.</remarks>
    Task<OrganizationInferenceAllowanceOverview> GetAsync(
        Guid organizationId,
        CancellationToken cancellationToken
    );

    /// <summary>Changes the authorized customer's preference with optimistic concurrency and an atomic audit entry.</summary>
    /// <remarks>The change is ordered with new reservations; it does not cancel work already admitted or alter funding.</remarks>
    Task<OrganizationInferenceAllowanceOverview> ChangeAsync(
        Guid organizationId,
        ChangeOrganizationInferenceSetting change,
        ActorContext actor,
        CancellationToken cancellationToken
    );
}

public sealed class OrganizationInferenceSettingConflictException : Exception;

public sealed class OrganizationInferenceSettingValidationException : Exception;

internal sealed class OrganizationInferenceAllowance(InferenceUsageDbContext db, TimeProvider clock)
    : IOrganizationInferenceAllowance
{
    public async Task<OrganizationInferenceAllowanceOverview> GetAsync(
        Guid organizationId,
        CancellationToken cancellationToken
    )
    {
        var scope = organizationId.ToString("D");
        var month = clock.GetUtcNow().ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var setting = await db
            .OrganizationSettings.AsNoTracking()
            .SingleOrDefaultAsync(row => row.OrganizationId == organizationId, cancellationToken);
        var policy = await db
            .Limits.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Scope == scope, cancellationToken);
        var usage = await db
            .Usage.AsNoTracking()
            .SingleOrDefaultAsync(
                row => row.Scope == scope && row.Month == month,
                cancellationToken
            );
        var installation = await db
            .Limits.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Scope == "installation", cancellationToken);
        var installationUsage = await db
            .Usage.AsNoTracking()
            .SingleOrDefaultAsync(
                row => row.Scope == "installation" && row.Month == month,
                cancellationToken
            );
        var enabled = setting?.IsEnabled ?? true;
        var calls = policy?.MonthlyCalls ?? 0;
        var tokens = policy?.MonthlyTokens ?? 0;
        var usedCalls = usage?.Calls ?? 0;
        var reservedTokens = usage?.Tokens ?? 0;
        var remainingCalls = Math.Max(0, calls - usedCalls);
        var remainingTokens = Math.Max(0, tokens - reservedTokens);
        return new(
            enabled,
            setting?.Version ?? 0,
            month,
            calls,
            tokens,
            usedCalls,
            reservedTokens,
            remainingCalls,
            remainingTokens,
            enabled
                && remainingCalls > 0
                && remainingTokens > 0
                && installation is { MonthlyCalls: > 0, MonthlyTokens: > 0 }
                && (installationUsage?.Calls ?? 0) < installation.MonthlyCalls
                && (installationUsage?.Tokens ?? 0) < installation.MonthlyTokens
        );
    }

    public async Task<OrganizationInferenceAllowanceOverview> ChangeAsync(
        Guid organizationId,
        ChangeOrganizationInferenceSetting change,
        ActorContext actor,
        CancellationToken cancellationToken
    )
    {
        if (change.Reason?.Trim() is not { Length: > 0 and <= 500 } reason || reason.Contains('\0'))
            throw new OrganizationInferenceSettingValidationException();

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                cancellationToken
            );
            // Order customer opt-out with staff policy edits and physical-call admission.
            await db.Database.ExecuteSqlRawAsync(
                "SELECT pg_advisory_xact_lock(882417905)",
                cancellationToken
            );
            var current = await db.OrganizationSettings.SingleOrDefaultAsync(
                row => row.OrganizationId == organizationId,
                cancellationToken
            );
            if ((current?.Version ?? 0) != change.ExpectedVersion)
                throw new OrganizationInferenceSettingConflictException();

            if ((current?.IsEnabled ?? true) != change.IsEnabled)
            {
                var setting = current
                    ?? new OrganizationInferenceSetting { OrganizationId = organizationId };
                var before = setting.IsEnabled;
                setting.IsEnabled = change.IsEnabled;
                setting.Version++;
                if (current is null)
                    db.OrganizationSettings.Add(setting);

                var now = clock.GetUtcNow();
                var scope = organizationId.ToString("D");
                new EfAudit<InferenceUsageDbContext>(db).Stage(
                    new AuditEntry(
                        Guid.CreateVersion7(now),
                        now,
                        actor,
                        "inference",
                        "organization.inference-setting-changed",
                        "organization-inference-setting",
                        scope,
                        "accepted",
                        1,
                        JsonSerializer.SerializeToElement(
                            new
                            {
                                Before = before,
                                After = change.IsEnabled,
                                Reason = reason,
                            }
                        ),
                        tenantKey: scope
                    )
                );
                await db.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        finally
        {
            db.ChangeTracker.Clear();
        }

        return await GetAsync(organizationId, cancellationToken);
    }
}
