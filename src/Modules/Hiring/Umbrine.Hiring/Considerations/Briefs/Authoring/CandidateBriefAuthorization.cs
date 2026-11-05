using Umbrine.Hiring.Candidates;

namespace Umbrine.Hiring.Considerations.Briefs.Authoring;

internal sealed class CandidateBriefAuthorization(CandidateAuthorization candidates)
{
    internal Guid CurrentUserId => candidates.CurrentUserId;

    internal Task EnsureCanMaintainAsync(CancellationToken cancellationToken) =>
        candidates.EnsureCanMaintainConsiderationsAsync(cancellationToken);
}
