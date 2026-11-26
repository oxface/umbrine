using System.Text.Json;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Checklists.Drafting;

internal sealed record ChecklistDraftConversationState(
    long CaseVersion,
    JsonElement? Session,
    IReadOnlyList<ChecklistDraftTurn> Turns
);

internal sealed class ChecklistDraftConversationRow
{
    public Guid OrganizationId { get; init; }
    public Guid CaseId { get; init; }
    public Guid OwnerId { get; init; }
    public long Version { get; private set; }
    public ChecklistDraftConversationState State { get; private set; } = new(0, null, []);

    internal void Record(long caseVersion, ChecklistDraftTurn turn, JsonElement session, bool fresh)
    {
        State = new(caseVersion, session, [.. (fresh ? [] : State.Turns), turn]);
        Version++;
    }

    internal ChecklistDraftConversation Describe() => new(Version, State.CaseVersion, State.Turns);
}
