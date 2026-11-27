using System.Text.Json;
using Umbrine.Handbook.Contracts;

namespace Umbrine.Handbook.Drafting;

internal sealed record HandbookDraftConversationState(
    long PageVersion,
    string EditorMarkdown,
    string ProposedMarkdown,
    JsonElement? Session,
    IReadOnlyList<string> Instructions
);

internal sealed class HandbookDraftConversationRow
{
    public Guid OrganizationId { get; init; }
    public Guid PageId { get; init; }
    public Guid OwnerId { get; init; }
    public long Version { get; private set; }
    public HandbookDraftConversationState State { get; private set; } = new(0, "", "", null, []);

    internal void Record(
        long pageVersion,
        string editorMarkdown,
        string instruction,
        string proposedMarkdown,
        JsonElement session
    )
    {
        State = new(
            pageVersion,
            editorMarkdown,
            proposedMarkdown,
            session,
            [.. State.Instructions, instruction]
        );
        Version++;
    }

    internal HandbookDraftConversation Describe() =>
        new(
            Version,
            State.PageVersion,
            State.EditorMarkdown,
            State.ProposedMarkdown,
            State.Instructions
        );
}
