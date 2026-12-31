using Microsoft.Extensions.AI;

namespace Umbrine.IntegrationTests;

/// <summary>Checks which retained model context a Growth draft refinement sent to the provider.</summary>
internal static class GrowthRefinementContextAssertions
{
    /// <summary>Asserts that every provider request of one refinement carried only its current turn.</summary>
    /// <remarks>
    /// A restarted native session contains exactly the new user input: no earlier instructions,
    /// no earlier assistant proposals and none of the withheld source text.
    /// </remarks>
    internal static void StartsFreshTurn(
        IReadOnlyList<ChatMessage[]> requests,
        params string[] withheld
    )
    {
        Assert.NotEmpty(requests);
        Assert.DoesNotContain(requests[0], message => message.Role == ChatRole.Assistant);
        foreach (var request in requests)
        {
            Assert.Single(request, message => message.Role == ChatRole.User);
            foreach (var text in withheld)
                Assert.DoesNotContain(request, message =>
                    message.Text.Contains(text, StringComparison.Ordinal)
                );
        }
    }

    /// <summary>Asserts that a refinement resumed its native session with earlier turns and the given instruction.</summary>
    internal static void ResumesTurn(
        IReadOnlyList<ChatMessage[]> requests,
        string earlierInstruction
    )
    {
        Assert.NotEmpty(requests);
        var request = requests[0];
        Assert.True(request.Count(message => message.Role == ChatRole.User) > 1);
        Assert.Contains(request, message => message.Role == ChatRole.Assistant);
        Assert.Contains(request.SkipLast(1), message =>
            message.Text.Contains(earlierInstruction, StringComparison.Ordinal)
        );
    }

    /// <summary>Asserts that a provider request still carries the named current source text.</summary>
    internal static void Sends(ChatMessage[] request, string text) =>
        Assert.Contains(request, message => message.Text.Contains(text, StringComparison.Ordinal));
}
