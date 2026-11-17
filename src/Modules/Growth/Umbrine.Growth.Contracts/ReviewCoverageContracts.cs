namespace Umbrine.Growth.Contracts;

public sealed record RequirementCoverage(
    string RequirementKey,
    CoverageOutcome Outcome,
    string Explanation,
    IReadOnlyList<string> EvidenceKeys,
    IReadOnlyList<string> VerificationQuestions
);

public sealed record CoverageRequirement(
    string Key,
    string Description,
    ObjectiveRequirement? Reference
);

public sealed record ReviewCoverageMaterial(
    string Key,
    string SkillSlug,
    string Label,
    string Text
);

public sealed record ReviewCoverageCitation(string EvidenceKey, string Quote);

public sealed record ReviewCoverageProposal(
    string Summary,
    IReadOnlyList<RequirementCoverage> Items,
    IReadOnlyList<ReviewCoverageCitation> Citations
);

public sealed record ReviewCoverageExperience(
    string SkillSlug,
    string SkillName,
    decimal RequiredXp,
    decimal? IncludedClaimedXp,
    decimal? ProposedXp,
    decimal? ConfirmedXp,
    decimal? ActiveMonthsPerXp,
    decimal? ConfirmedActiveMonthsPerXp,
    IReadOnlyList<Guid>? ProposedSourceIds = null
);

public sealed record ReviewCoverageContext(
    ReviewAssistanceKind Kind,
    IReadOnlyList<CoverageRequirement> Requirements,
    IReadOnlyList<ReviewCoverageMaterial> Material,
    IReadOnlyList<ReviewCoverageExperience> Experience
);

public sealed record AppliedReviewCoverage(
    Guid Id,
    Guid? ParticipantId,
    ReviewPerson AttachedBy,
    DateTimeOffset AttachedAt,
    bool IsOutdated,
    ReviewCoverageContext Source,
    ReviewCoverageProposal Report,
    string Model,
    string PromptVersion,
    long? ContributionVersion
);

public sealed record ReviewExperienceProposal(
    string SkillSlug,
    string SkillName,
    decimal? PreviousXp,
    decimal? PreviousActiveMonthsPerXp,
    decimal ActiveMonths,
    decimal Xp,
    IReadOnlyList<Guid> SourceIds
);

public sealed record ReviewRecordedWork(
    string SourceKey,
    bool NewExperienceAvailable,
    IReadOnlyList<ReviewExperienceProposal> Experience
);

public sealed record ApplyReviewExperienceProposals(
    long ExpectedReviewVersion,
    long ExpectedVersion,
    string SourceKey,
    IReadOnlyList<string> SkillSlugs
);
