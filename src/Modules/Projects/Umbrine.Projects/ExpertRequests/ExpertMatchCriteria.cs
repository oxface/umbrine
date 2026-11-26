using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.ExpertRequests;

internal sealed record ExpertMatchCriteria(
    string[] Technologies,
    string? DeploymentContext,
    string? PreferredProvider
)
{
    internal static ExpertMatchCriteria Parse(ExpertCriteria? criteria)
    {
        if (criteria is null)
            return new([], null, null);

        var context = criteria.DeploymentContext?.Trim();
        var provider = criteria.PreferredProvider?.Trim();
        if (
            !TechnologyTerms.AreValid(criteria.Technologies)
            || context is { Length: > TechnologyTerms.MaxTermLength }
            || provider is { Length: > TechnologyTerms.MaxTermLength }
            || (
                criteria.Technologies.Length == 0
                && (!string.IsNullOrEmpty(context) || !string.IsNullOrEmpty(provider))
            )
        )
            throw new ProjectValidationException("projects.experts.criteria-invalid");

        return new(
            TechnologyTerms.DistinctLabels(criteria.Technologies),
            string.IsNullOrEmpty(context) ? null : context,
            string.IsNullOrEmpty(provider) ? null : provider
        );
    }

    internal ExpertExperienceMatch Match(TechnologyExperience experience)
    {
        var keys = experience.Technologies.Select(TechnologyTerms.Key).ToHashSet();
        var matched = Technologies
            .Where(technology => keys.Contains(TechnologyTerms.Key(technology)))
            .ToArray();
        var contextMatched = Matches(DeploymentContext, experience.DeploymentContext);
        return new(
            experience.Technologies,
            experience.DeploymentContext,
            experience.Provider,
            experience.Activity,
            experience.LastUsedOn,
            matched,
            contextMatched,
            Matches(PreferredProvider, experience.Provider),
            matched.Length == Technologies.Length && (DeploymentContext is null || contextMatched)
        );
    }

    private static bool Matches(string? requested, string? recorded) =>
        requested is not null
        && recorded is not null
        && TechnologyTerms.Key(requested) == TechnologyTerms.Key(recorded);
}
