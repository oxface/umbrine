using System.Text.Json;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting.Drafting;

internal sealed record RecordedDraftTurn(
    string Instruction,
    DateTimeOffset At,
    TimeEntryDraftProposal Proposal
);

internal sealed record TimeEntryDraftState(
    string ContextFingerprint,
    JsonElement? Session,
    IReadOnlyList<RecordedDraftTurn> Turns
);

internal sealed class TimeEntryDraftThread
{
    private TimeEntryDraftThread() { }

    internal TimeEntryDraftThread(
        Guid organizationId,
        Guid ownerId,
        Guid personId,
        DateOnly monthStart
    )
    {
        OrganizationId = organizationId;
        OwnerId = ownerId;
        PersonId = personId;
        MonthStart = monthStart;
    }

    public Guid OrganizationId { get; private set; }
    public Guid OwnerId { get; private set; }
    public Guid PersonId { get; private set; }
    public DateOnly MonthStart { get; private set; }
    public long Version { get; private set; }
    public TimeEntryDraftState State { get; private set; } = new("", null, []);

    internal void Record(
        string contextFingerprint,
        string instruction,
        TimeEntryDraftProposal proposal,
        JsonElement session,
        DateTimeOffset at,
        bool startFresh
    )
    {
        State = new(
            contextFingerprint,
            session,
            [.. (startFresh ? [] : State.Turns), new(instruction, at, proposal)]
        );
        Version++;
    }

    internal bool IsStale(TimeEntryDraftContext context) =>
        State.ContextFingerprint != context.Fingerprint;

    internal TimeEntryDraftProposal RequireProposal(long expectedVersion)
    {
        if (Version != expectedVersion || State.Session is null)
            throw new TimeEntryDraftConflictException();

        return State.Turns[^1].Proposal;
    }

    internal void Complete()
    {
        State = State with { Session = null };
        Version++;
    }

    internal TimeEntryDraftConversation ToConversation(
        TimeEntryDraftContext context,
        DateOnly today
    )
    {
        var stale = IsStale(context);
        var turns = State
            .Turns.Select(turn => new TimeEntryDraftTurn(
                turn.Instruction,
                turn.At,
                stale ? null : context.Preview(turn.Proposal, today)
            ))
            .ToArray();
        var proposal = State.Session.HasValue && !stale ? turns[^1].Proposal : null;
        return new(Version, stale && State.Session.HasValue, turns, proposal);
    }
}
