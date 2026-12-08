namespace Umbrine.Access;

/// <summary>
/// Daily write limits per UTC calendar day. The defaults are the approved v1 limits; hosts may
/// bind other positive values, for example an isolated test environment that seeds many
/// organizations with one fixture account.
/// </summary>
public sealed class AccessWriteLimits
{
    /// <summary>Organization creates, renames and address changes per acting account.</summary>
    public int OrganizationChangesPerAccount { get; set; } = 5;

    /// <summary>Invitations per organization, counting later-revoked invitations.</summary>
    public int InvitationsPerOrganization { get; set; } = 50;
}
