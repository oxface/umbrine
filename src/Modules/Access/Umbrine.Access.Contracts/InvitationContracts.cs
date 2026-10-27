namespace Umbrine.Access.Contracts;

public sealed record InvitationSummary(
    Guid Id,
    string Email,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    Guid? AcceptedBy,
    long Version
);

public sealed record CreatedInvitation(InvitationSummary Invitation, string Token);

public sealed record InvitationPreview(
    string OrganizationName,
    string OrganizationSlug,
    string Status,
    bool HasActiveMembership
);

/// <summary>Established by the host from the authenticated identity, never from request input.</summary>
public interface IInvitationRecipient
{
    string? VerifiedEmail { get; }
}

public interface IOrganizationInvitations
{
    Task<IReadOnlyList<InvitationSummary>> ListAsync(CancellationToken cancellationToken);
    Task<CreatedInvitation> CreateAsync(string email, CancellationToken cancellationToken);
    Task RevokeAsync(Guid invitationId, long expectedVersion, CancellationToken cancellationToken);
    Task<InvitationPreview> PreviewAsync(string token, CancellationToken cancellationToken);
    Task<InvitationPreview> AcceptAsync(string token, CancellationToken cancellationToken);
}
