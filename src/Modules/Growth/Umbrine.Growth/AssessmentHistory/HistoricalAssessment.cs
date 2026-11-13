using System.Security.Cryptography;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.AssessmentHistory;

internal sealed class HistoricalAssessment
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public Guid PersonId { get; private set; }
    public string Slug { get; private set; } = "";
    public long Version { get; private set; } = 1;
    public HistoricalAssessmentState State { get; private set; } = HistoricalAssessmentState.Draft;
    public DateTimeOffset? RecordedAt { get; private set; }
    public string Title { get; private set; } = "";
    public DateOnly? AsOf { get; private set; }
    public string PersonName { get; private set; } = "";
    public string CurrentPosition { get; private set; } = "";
    public string TargetPosition { get; private set; } = "";
    public string Context { get; private set; } = "";
    public string SourceName { get; private set; } = "";
    public string SourceReference { get; private set; } = "";
    public string SourceSha256 { get; private set; } = "";
    public string SourceText { get; private set; } = "";
    public string Notes { get; private set; } = "";
    private List<HistoricalParticipantRow> participants = [];
    private List<HistoricalSkillRow> skills = [];
    private List<HistoricalConclusionRow> conclusions = [];
    private List<HistoricalReportedSummaryRow> reportedSummaries = [];
    public IReadOnlyList<HistoricalParticipantRow> Participants => participants.AsReadOnly();
    public IReadOnlyList<HistoricalSkillRow> Skills => skills.AsReadOnly();
    public IReadOnlyList<HistoricalConclusionRow> Conclusions => conclusions.AsReadOnly();
    public IReadOnlyList<HistoricalReportedSummaryRow> ReportedSummaries =>
        reportedSummaries.AsReadOnly();

    internal static HistoricalAssessment Create(
        Guid organizationId,
        Guid personId,
        DateTimeOffset now
    ) =>
        new()
        {
            OrganizationId = organizationId,
            PersonId = personId,
            Id = Guid.CreateVersion7(now),
            Slug = "assessment-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8)),
        };

    internal void EnsureVersion(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new GrowthConflictException();
    }

    internal void Save(HistoricalAssessmentContent content, long expectedVersion, DateOnly today)
    {
        EnsureVersion(expectedVersion);
        RequireDraft();
        HistoricalAssessmentRules.Validate(content, today, complete: false);
        Title = content.Title;
        AsOf = content.AsOf;
        PersonName = content.PersonName;
        CurrentPosition = content.CurrentPosition;
        TargetPosition = content.TargetPosition;
        Context = content.Context;
        SourceName = content.SourceName;
        SourceReference = content.SourceReference;
        SourceSha256 = content.SourceSha256.ToLowerInvariant();
        SourceText = content.SourceText;
        Notes = content.Notes;
        participants = content
            .Participants.Select(
                (item, index) => HistoricalParticipantRow.Create(this, item, index)
            )
            .ToList();
        skills = content
            .Skills.Select((item, index) => HistoricalSkillRow.Create(this, item, index))
            .ToList();
        conclusions = content
            .Conclusions.Select((item, index) => HistoricalConclusionRow.Create(this, item, index))
            .ToList();
        reportedSummaries = content
            .ReportedSummaries.Select(
                (item, index) => HistoricalReportedSummaryRow.Create(this, item, index)
            )
            .ToList();
        Version++;
    }

    internal void Record(long expectedVersion, DateTimeOffset now)
    {
        EnsureVersion(expectedVersion);
        RequireDraft();
        HistoricalAssessmentRules.Validate(
            this.ToContent(),
            DateOnly.FromDateTime(now.UtcDateTime),
            complete: true
        );
        State = HistoricalAssessmentState.Recorded;
        RecordedAt = now;
        Version++;
    }

    internal void Correct(CorrectHistoricalAssessment request)
    {
        EnsureVersion(request.ExpectedVersion);
        if (State != HistoricalAssessmentState.Recorded)
            throw new GrowthConflictException();
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length > 16000)
            throw new GrowthValidationException("growth.assessment.correction-reason-required");
        State = HistoricalAssessmentState.Draft;
        RecordedAt = null;
        Version++;
    }

    private void RequireDraft()
    {
        if (State != HistoricalAssessmentState.Draft)
            throw new GrowthConflictException();
    }
}
