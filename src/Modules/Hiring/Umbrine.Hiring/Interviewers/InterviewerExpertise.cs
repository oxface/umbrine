using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviewers;

namespace Umbrine.Hiring.Interviewers;

internal sealed class InterviewerExpertise
{
    private List<InterviewerQualificationEntry> qualifications = [];
    private string[] technologies = [];
    public Guid OrganizationId { get; private set; }
    public Guid PersonId { get; private set; }
    public string PersonSlug { get; private set; } = "";
    public long Version { get; private set; } = 1;
    public bool IsAcceptingInterviews { get; private set; } = true;
    public IReadOnlyList<InterviewerQualificationEntry> Qualifications =>
        qualifications.AsReadOnly();
    public IReadOnlyList<string> Technologies => Array.AsReadOnly(technologies);
    public string Notes { get; private set; } = "";

    internal static InterviewerExpertise Register(
        Guid organizationId,
        Guid personId,
        string personSlug
    ) =>
        new()
        {
            OrganizationId = organizationId,
            PersonId = personId,
            PersonSlug = personSlug,
        };

    // Descriptive technology notes do not change the asserted rubric qualification.
    internal bool ContainsQualification(InterviewerQualification qualification) =>
        qualifications.Any(existing =>
            existing.CriterionSlug == qualification.CriterionSlug
            && existing.Revision == qualification.Revision
            && existing.MaximumLevelKey == qualification.MaximumLevelKey
            && existing.RubricFingerprint == qualification.RubricFingerprint
        );

    internal void UpdateExpertise(SaveInterviewerExpertise request)
    {
        if (Version != request.ExpectedVersion)
            throw new HiringConflictException();
        Validate(request);
        qualifications = request
            .Qualifications.Select(qualification =>
                InterviewerQualificationEntry.Create(OrganizationId, PersonId, qualification)
            )
            .ToList();

        technologies = request
            .Technologies.Select(x => x.Trim())
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        IsAcceptingInterviews = request.IsAcceptingInterviews;
        Notes = request.Notes.Trim();
        Version++;
    }

    internal static void Validate(SaveInterviewerExpertise request)
    {
        if (
            request.Qualifications is null
            || request.Qualifications.Count > 1000
            || request.Qualifications.Any(x =>
                x is null
                || string.IsNullOrWhiteSpace(x.CriterionSlug)
                || x.CriterionSlug.Length > 100
                || x.Revision < 1
                || string.IsNullOrWhiteSpace(x.MaximumLevelKey)
                || x.MaximumLevelKey.Length > 100
                || x.RubricFingerprint is null
                || x.RubricFingerprint.Length != 64
                || x.TechnologyContext?.Length > 8000
            )
            || request.Qualifications.DistinctBy(x => x.CriterionSlug).Count()
                != request.Qualifications.Count
            || request.Technologies is null
            || request.Technologies.Count > 100
            || request.Technologies.Any(x => string.IsNullOrWhiteSpace(x) || x.Trim().Length > 100)
            || request
                .Technologies.Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count() != request.Technologies.Count
            || request.Notes is null
            || request.Notes.Length > 8000
        )
            throw new HiringValidationException("hiring.interviewer.expertise-invalid");
    }
}
