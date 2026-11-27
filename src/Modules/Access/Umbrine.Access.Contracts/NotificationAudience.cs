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

    Task<string?> FindVerifiedEmailAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken
    );
}

public sealed record NotificationOrganization(Guid Id, string Slug, string Name);

public sealed record NotificationRecipient(Guid UserId);
