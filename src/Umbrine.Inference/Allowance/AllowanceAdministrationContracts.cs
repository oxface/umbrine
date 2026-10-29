using Umbrine.Contracts;

namespace Umbrine.Inference.Allowance;

public sealed record AllowancePolicy(int MonthlyCalls, long MonthlyTokens, long Version);

public sealed record AllowanceUsage(string Month, int Calls, long ReservedTokens);

public sealed record AllowanceOverview(string Scope, AllowancePolicy Policy, AllowanceUsage Usage);

public sealed record ChangeAllowance(
    int MonthlyCalls,
    long MonthlyTokens,
    long ExpectedVersion,
    string Reason
);

public sealed record AllowanceAdministrator(string Issuer, string Subject, string DisplayName);

public sealed record AllowanceHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    AllowancePolicyChangedV1? Details
);

public sealed record AllowancePolicyChangedV1(
    string ActorName,
    string Issuer,
    string Subject,
    string Reason,
    AllowancePolicy Before,
    AllowancePolicy After
);

// Registered only by the workforce host, with its separately granted administrative login.
public interface IAllowanceAdministration
{
    Task<AllowanceOverview> GetAsync(string scope, CancellationToken token);
    Task<AllowanceOverview> ChangeAsync(
        string scope,
        ChangeAllowance change,
        AllowanceAdministrator administrator,
        CancellationToken token
    );
    Task<PagedResult<AllowanceHistoryEntry>> HistoryAsync(
        string scope,
        PageRequest page,
        CancellationToken token
    );
}

public sealed class AllowancePolicyValidationException : Exception;

public sealed class AllowancePolicyConflictException : Exception;
