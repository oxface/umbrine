namespace Umbrine.Growth.Assistance;

/// <summary>Model context that a Growth reviewed-draft refinement may carry forward from its conversation.</summary>
/// <remarks>
/// A conversation's native working history and selected checkpoint, including the latest proposal
/// held as its assistant turn, were built from the source snapshot recorded with them. They stay
/// provider-bound only while that snapshot is still current. After any source change the refinement
/// starts a fresh native session from the currently admitted and authorized input, without the
/// previous proposal or earlier turns, because history reduction and prompt rules cannot withdraw
/// text that left the current selection. The visible transcript is retained either way and is never
/// replayed to the model.
/// </remarks>
internal static class GrowthRefinementContext
{
    /// <summary>Binds a conversation's retained context to the source fingerprint it was built from.</summary>
    /// <param name="retainedSourceKey">The fingerprint recorded with the conversation's latest turn.</param>
    /// <param name="currentSourceKey">The fingerprint of the currently admitted, authorized input.</param>
    /// <returns>
    /// Whether the refinement resumes the selected checkpoint and working history; otherwise it
    /// starts a fresh native session.
    /// </returns>
    internal static bool ResumesWorkingHistory(string retainedSourceKey, string currentSourceKey) =>
        string.Equals(retainedSourceKey, currentSourceKey, StringComparison.Ordinal);
}
