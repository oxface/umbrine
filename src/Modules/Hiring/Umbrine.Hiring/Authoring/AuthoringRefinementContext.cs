namespace Umbrine.Hiring.Authoring;

/// <summary>Model context that a reviewed-draft refinement may carry forward from its conversation.</summary>
/// <remarks>
/// A conversation's native working history, selected checkpoint and latest proposal were built from
/// the source snapshot recorded with them. They stay provider-bound only while that snapshot is
/// still current. After any source change the refinement starts a fresh native session from the
/// currently admitted and authorized input, without the previous proposal or earlier turns, because
/// history reduction and prompt rules cannot withdraw text that left the current selection.
/// The visible transcript is retained either way and is never replayed to the model.
/// </remarks>
/// <param name="ResumesWorkingHistory">Whether the refinement resumes the selected checkpoint and working history.</param>
/// <param name="PreviousProposal">The proposal supplied as refinement input, or null when restarting.</param>
internal sealed record AuthoringRefinementContext<TProposal>(
    bool ResumesWorkingHistory,
    TProposal? PreviousProposal
)
    where TProposal : class;

internal static class AuthoringRefinementContext
{
    /// <summary>Binds a conversation's retained context to the source fingerprint it was built from.</summary>
    /// <param name="retainedSourceVersion">The fingerprint recorded with the conversation's latest turn.</param>
    /// <param name="currentSourceVersion">The fingerprint of the currently admitted, authorized input.</param>
    /// <param name="previousProposal">The conversation's latest proposal.</param>
    internal static AuthoringRefinementContext<TProposal> Select<TProposal>(
        string retainedSourceVersion,
        string currentSourceVersion,
        TProposal? previousProposal
    )
        where TProposal : class =>
        string.Equals(retainedSourceVersion, currentSourceVersion, StringComparison.Ordinal)
            ? new(true, previousProposal)
            : new(false, null);
}
