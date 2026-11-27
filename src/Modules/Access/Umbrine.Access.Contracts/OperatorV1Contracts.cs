using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Access.Contracts;

public sealed record WorkforceOperator(string Issuer, string Subject, string Name);

public sealed record ExpertPublishingPolicy(bool Entitled, bool RolloutEligible, long Version)
{
    public static ExpertPublishingPolicy Default { get; } = new(true, true, 0);
}

public sealed record ExpertPublishingAvailability(
    ExpertPublishingPolicy Policy,
    bool OrganizationEnabled,
    long OrganizationVersion
);

public sealed record ChangeExpertPublishingPolicy(
    bool Entitled,
    bool RolloutEligible,
    long ExpectedVersion,
    string Reason
);

public sealed record ChangeExpertPublishingSetting(bool Enabled, long ExpectedVersion);

public sealed record ExpertPublishingHistory(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    ExpertPublishingChange Details
);

public sealed record ExpertPublishingChange(
    string ActorName,
    string Reason,
    ExpertPublishingPolicy Before,
    ExpertPublishingPolicy After
);

/// <summary>Manages the workforce-owned entitlement and rollout gates for publishing new expert opportunities.</summary>
public interface IExpertPublishingAdministration
{
    /// <summary>Shows both workforce controls and the separate customer setting.</summary>
    Task<ExpertPublishingAvailability> GetAsync(
        Guid organizationId,
        CancellationToken cancellationToken
    );

    /// <summary>Saves the two independent workforce decisions with attributable history.</summary>
    Task<ExpertPublishingAvailability> ChangeAsync(
        Guid organizationId,
        ChangeExpertPublishingPolicy change,
        WorkforceOperator staff,
        CancellationToken cancellationToken
    );

    /// <summary>Lists the workforce decisions for this organization.</summary>
    Task<PagedResult<ExpertPublishingHistory>> HistoryAsync(
        Guid organizationId,
        PageRequest page,
        CancellationToken cancellationToken
    );
}

/// <summary>Maintains the customer setting and evaluates the gates in the admitted organization.</summary>
public interface IExpertPublishingAccess
{
    /// <summary>Reads the current independent controls for a customer administrator.</summary>
    Task<ExpertPublishingAvailability> GetAsync(CancellationToken cancellationToken);

    /// <summary>Changes only the customer configuration, with its normal organization version.</summary>
    Task<ExpertPublishingAvailability> ChangeAsync(
        ChangeExpertPublishingSetting change,
        CancellationToken cancellationToken
    );

    /// <summary>Refuses new opportunity publication when any gate is closed.</summary>
    Task EnsureAvailableAsync(CancellationToken cancellationToken);
}

public sealed class OperatorWriteConflictException() : Exception("The operator record changed.");

public static class SupportPermissions
{
    public const string Approve = "organization.support.approve";
}

[JsonConverter(typeof(JsonStringEnumConverter<SupportSessionStatus>))]
public enum SupportSessionStatus
{
    Requested = 1,
    Approved = 2,
    Revoked = 3,
    Expired = 4,
}

public sealed record RequestSupportSession(string Reason);

public sealed record ApproveSupportSession(
    Guid EffectiveUserId,
    string PageSlug,
    int DurationMinutes,
    long ExpectedVersion
);

public sealed record RevokeSupportSession(long ExpectedVersion);

public sealed record SupportMember(Guid UserId, string Name);

public sealed record SupportSession(
    Guid Id,
    string OperatorName,
    string Reason,
    DateTimeOffset RequestedAt,
    SupportSessionStatus Status,
    Guid? EffectiveUserId,
    string? PageSlug,
    Guid? ApprovedBy,
    DateTimeOffset? ExpiresAt,
    long Version
);

public sealed record SupportPageRead(
    DateTimeOffset OccurredAt,
    string OperatorName,
    Guid EffectiveUserId,
    Guid ApprovedBy,
    string PageSlug,
    long PublishedVersion
);

public sealed record SupportPage(string Title, string Section, string Markdown, long Version);

/// <summary>Requests and opens customer-approved published Handbook support sessions using validated workforce identity.</summary>
public interface ISupportOperations
{
    /// <summary>Lists only requests made by the calling operator.</summary>
    Task<PagedResult<SupportSession>> ListAsync(
        Guid organizationId,
        WorkforceOperator staff,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Creates a request that must be approved by a designated customer member.</summary>
    Task<SupportSession> RequestAsync(
        Guid organizationId,
        WorkforceOperator staff,
        RequestSupportSession request,
        CancellationToken cancellationToken
    );

    /// <summary>Reads exactly the approved published page and records actual actor, effective member and customer approver.</summary>
    Task<SupportPage> ReadAsync(
        Guid organizationId,
        Guid sessionId,
        WorkforceOperator staff,
        CancellationToken cancellationToken
    );
}

/// <summary>Allows explicitly authorized customers to approve and revoke scoped support access.</summary>
public interface ISupportAuthorization
{
    /// <summary>Lists the admitted organization's sessions.</summary>
    Task<PagedResult<SupportSession>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Lists active customer memberships eligible for published Handbook readership.</summary>
    Task<IReadOnlyList<SupportMember>> MembersAsync(CancellationToken cancellationToken);

    /// <summary>Approves one published Handbook page for an active effective member and explicit expiry.</summary>
    Task<SupportSession> ApproveAsync(
        Guid sessionId,
        ApproveSupportSession request,
        long publishedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Revokes a matching live session.</summary>
    Task<SupportSession> RevokeAsync(
        Guid sessionId,
        RevokeSupportSession request,
        CancellationToken cancellationToken
    );

    /// <summary>Lists the actual operator reads in the admitted organization.</summary>
    Task<PagedResult<SupportPageRead>> HistoryAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );
}

public sealed class SupportSessionNotFoundException() : Exception("Support session not found.");
