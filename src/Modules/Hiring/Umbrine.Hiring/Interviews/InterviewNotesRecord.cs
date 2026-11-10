using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews;

namespace Umbrine.Hiring.Interviews;

internal sealed class InterviewNotesRecord
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public Guid SessionId { get; private set; }
    public Guid OwnerId { get; private set; }
    public long Version { get; private set; }
    public string GeneralNotes { get; private set; } = "";
    private List<InterviewEvidenceRow> evidence = [];
    public IReadOnlyList<InterviewEvidenceRow> Evidence => evidence.AsReadOnly();

    internal static InterviewNotesRecord Create(InterviewSession session, Guid author) =>
        new()
        {
            OrganizationId = session.OrganizationId,
            Id = Guid.CreateVersion7(),
            SessionId = session.Id,
            OwnerId = author,
        };

    internal void Save(InterviewSession session, SaveInterviewNotes request)
    {
        if (Version != request.ExpectedVersion)
            throw new HiringConflictException();
        InterviewEvidenceRules.Validate(session, request);
        GeneralNotes = request.GeneralNotes;
        evidence = request
            .Evidence.Select((item, position) => InterviewEvidenceRow.Create(this, item, position))
            .ToList();
        Version++;
    }
}

internal sealed class InterviewEvidenceRow
{
    public Guid OrganizationId { get; private set; }
    public Guid NotesId { get; private set; }
    public Guid Id { get; private set; }
    public string? SectionKey { get; private set; }
    public string? CriterionSlug { get; private set; }
    public string? MaterialSlug { get; private set; }
    public string Text { get; private set; } = "";
    public int Position { get; private set; }

    internal static InterviewEvidenceRow Create(
        InterviewNotesRecord notes,
        InterviewEvidence evidence,
        int position
    ) =>
        new()
        {
            OrganizationId = notes.OrganizationId,
            NotesId = notes.Id,
            Id = evidence.Id,
            SectionKey = evidence.SectionKey,
            CriterionSlug = evidence.CriterionSlug,
            MaterialSlug = evidence.MaterialSlug,
            Text = evidence.Text,
            Position = position,
        };
}
