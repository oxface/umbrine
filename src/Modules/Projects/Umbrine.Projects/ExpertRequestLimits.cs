namespace Umbrine.Projects;

/// <summary>
/// Bounds on expert-request invitations. The documented defaults apply unless a host binds
/// other positive values. There is no per-organization override.
/// </summary>
public sealed class ExpertRequestLimits
{
    /// <summary>
    /// Expert invitations one organization can create per UTC calendar day, from direct requests and
    /// from selecting interested people. Every invitation created that day counts, including ones
    /// later cancelled, answered or expired; a send that would exceed the budget is refused whole.
    /// </summary>
    public int InvitationsPerOrganizationPerDay { get; set; } = 100;
}
