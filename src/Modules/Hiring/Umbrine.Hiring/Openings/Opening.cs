using System.Security.Cryptography;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Hiring.Openings;

internal sealed class Opening
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public string Slug { get; private set; } = "";
    public long Version { get; private set; } = 1;
    public string Code { get; private set; } = "";
    public string? CodeSlug { get; private set; }
    public string UrlSlug => CodeSlug ?? Slug;
    private readonly List<OpeningAddress> addresses = [];
    public IReadOnlyList<OpeningAddress> Addresses => addresses.AsReadOnly();
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public string BackgroundNotes { get; private set; } = "";
    public OpeningTypeSelection? OpeningType { get; private set; }
    private List<OpeningAdditionalCriterion> additionalCriteria = [];
    private List<OpeningRequirement> requirements = [];
    public IReadOnlyList<OpeningAdditionalCriterion> AdditionalCriteria =>
        additionalCriteria.AsReadOnly();
    public IReadOnlyList<OpeningRequirement> Requirements => requirements.AsReadOnly();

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

    /// <summary>Adopts a validated draft whose selected sources resolve to <paramref name="source"/>.</summary>
    /// <remarks>A target retained unchanged can be stale after a revision, type or live rubric change and
    /// stays visible for review. A new or changed target must be an exact level of its effective rubric.</remarks>
    internal void Save(OpeningDraft content, OpeningSource source)
    {
        Validate(content);
        EnsureTargetsResolve(content, source);
        Code = content.Code;
        CodeSlug = OpeningCode.ToAlias(Code);
        if (CodeSlug is { } alias && !addresses.Any(x => x.Slug == alias))
            addresses.Add(OpeningAddress.Create(OrganizationId, Id, alias));
        Name = content.Name;
        Description = content.Description;
        BackgroundNotes = content.BackgroundNotes;
        OpeningType = content.OpeningType;
        additionalCriteria = content
            .AdditionalCriteria.Select(
                (reference, position) =>
                    OpeningAdditionalCriterion.Create(OrganizationId, Id, reference, position)
            )
            .ToList();
        requirements = content
            .Requirements.Select(
                (requirement, position) =>
                    OpeningRequirement.Create(OrganizationId, Id, requirement, position)
            )
            .ToList();

        Version++;
    }

    private void EnsureTargetsResolve(OpeningDraft content, OpeningSource source)
    {
        foreach (var requirement in content.Requirements)
        {
            if (
                requirement.TargetLevelKey is not { } key
                || requirements.Any(x =>
                    x.CriterionSlug == requirement.CriterionSlug && x.TargetLevelKey == key
                )
            )
                continue;

            var criterion = source.Criteria.SingleOrDefault(x =>
                x.CriterionSlug == requirement.CriterionSlug
            );
            if (criterion is null || !criterion.Content.Levels.Any(x => x.Key == key))
                throw new HiringValidationException("hiring.opening.target-invalid");
        }
    }

    internal static void Validate(OpeningDraft content)
    {
        if (
            content is not null
            && (
                content.Code is null
                || content.Code.Length > 100
                || content.Code.Any(char.IsControl)
            )
        )
            throw new HiringValidationException("hiring.opening.code-invalid");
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
