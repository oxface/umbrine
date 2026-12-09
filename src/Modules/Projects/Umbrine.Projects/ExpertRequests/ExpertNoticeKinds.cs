namespace Umbrine.Projects.ExpertRequests;

/// <summary>
/// Every workflow notice kind emitted by <c>ExpertNotices</c>, including kinds raised only under some
/// conditions.
/// </summary>
/// <remarks>
/// Add a constant here whenever the source can emit another kind, and give the kind an email
/// subject in the server's workflow notice delivery. Architecture tests fail when a kind has no
/// subject, because delivery skips a notice whose kind has none.
/// </remarks>
public static class ExpertNoticeKinds
{
    public const string Invited = "expert.invited";
    public const string Accepted = "expert.accepted";
    public const string Declined = "expert.declined";
}
