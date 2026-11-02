using System.Security.Cryptography;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Openings;

internal sealed class Opening
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public string Slug { get; private set; } = "";
    public long Version { get; private set; } = 1;
    public string Name { get; private set; } = "";
    public OpeningDraft Draft { get; private set; } = new("", "", "", null, [], []);

    internal static Opening Create(Guid organization, DateTimeOffset now) =>
        new()
        {
            OrganizationId = organization,
            Id = Guid.CreateVersion7(now),
            Slug = "opening-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8)),
        };

    internal void EnsureVersionMatches(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new HiringConflictException();
    }

    internal void Save(OpeningDraft content)
    {
        Validate(content);
        Name = content.Name;
        Draft = content with
        {
            AdditionalCriteria = content.AdditionalCriteria.ToArray(),
            Requirements = content.Requirements.ToArray(),
        };
        Version++;
    }

    internal static void Validate(OpeningDraft content)
    {
        if (
            content is null
            || content.Name is null
            || content.Name.Length > 200
            || content.Description is null
            || content.Description.Length > 8000
            || content.BackgroundNotes is null
            || content.BackgroundNotes.Length > 16000
            || content.AdditionalCriteria is null
            || content.AdditionalCriteria.Count > 100
            || content.Requirements is null
            || content.Requirements.Count > 200
            || content.OpeningType is { } type
                && (
                    string.IsNullOrWhiteSpace(type.Slug)
                    || type.Slug.Length > 100
                    || type.Revision < 1
                )
            || content.AdditionalCriteria.Any(x =>
                x is null
                || string.IsNullOrWhiteSpace(x.CriterionSlug)
                || x.CriterionSlug.Length > 100
                || x.Revision < 1
            )
            || content
                .AdditionalCriteria.Select(x => x.CriterionSlug)
                .Distinct(StringComparer.Ordinal)
                .Count() != content.AdditionalCriteria.Count
            || content.Requirements.Any(x =>
                x is null
                || string.IsNullOrWhiteSpace(x.CriterionSlug)
                || x.CriterionSlug.Length > 100
                || x.AssessmentNotes is null
                || x.AssessmentNotes.Length > 8000
                || x.TargetLevelKey?.Length > 100
                || x.RevisionOverride is < 1
                || x.Priority is { } priority && !Enum.IsDefined(priority)
            )
            || content
                .Requirements.Select(x => x.CriterionSlug)
                .Distinct(StringComparer.Ordinal)
                .Count() != content.Requirements.Count
        )
            throw new HiringValidationException("hiring.opening.invalid");
    }
}
