namespace Umbrine.Access.Contracts;

/// <summary>Internal host operations for verified account email and admitted notification audiences.</summary>
public interface INotificationAudience
{
    Task RecordVerifiedEmailAsync(
        Guid userId,
        string? verifiedEmail,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<NotificationOrganization>> ListOrganizationsAsync(
        Guid afterId,
        int limit,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<NotificationRecipient>> ListRecipientsAsync(
        Guid organizationId,
        Guid afterUserId,
        int limit,
        CancellationToken cancellationToken
    );

    /// <summary>
    /// Finds the verified address of an admitted recipient whose workflow email is enabled in an
    /// active organization, or null. The target covers only activity at or after the latest of
    /// admission, readmission, first verified address and workflow-email re-enablement.
    /// </summary>
    Task<NotificationEmailTarget?> FindEmailTargetAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken
    );
}

public sealed record NotificationOrganization(Guid Id, string Slug, string Name);

public sealed record NotificationRecipient(Guid UserId);

/// <summary>A verified address and the earliest workflow activity it may receive by email.</summary>
public sealed record NotificationEmailTarget(string Address, DateTimeOffset EmailSince)
{
    /// <summary>
    /// Earlier activity stays in-app only; unknown activity time fails closed so no backlog is mailed.
    /// </summary>
    public bool Covers(DateTimeOffset? occurredAt) => occurredAt is { } at && at >= EmailSince;
}
