using Umbrine.Access.Contracts;
using Umbrine.Hiring.InterviewContent;
using Umbrine.Hiring.Interviewers;

namespace Umbrine.Hiring.Considerations.Preparation;

/// <summary>Owns the audience for candidate interview preparation, on the live read and in case history.</summary>
/// <remarks>Preparation names registry interviewers and selects interview-content material, so reading it
/// requires both registry and interview-content viewing in addition to case access. Checks use the caller's
/// current grants; revoking either one also withholds earlier preparation snapshots.</remarks>
internal sealed class InterviewPreparationAccess(
    InterviewContentAuthorization content,
    InterviewerAuthorization interviewers
)
{
    /// <summary>The case-history action whose snapshot carries preparation content.</summary>
    internal const string HistoryAction = "consideration.interview-prepared";

    internal async Task<bool> CanViewAsync(CancellationToken cancellationToken) =>
        await content.CanViewContentAsync(cancellationToken)
        && await interviewers.CanViewAsync(cancellationToken);

    internal async Task EnsureCanViewAsync(CancellationToken cancellationToken)
    {
        if (!await CanViewAsync(cancellationToken))
            throw new AccessDeniedException();
    }
}
