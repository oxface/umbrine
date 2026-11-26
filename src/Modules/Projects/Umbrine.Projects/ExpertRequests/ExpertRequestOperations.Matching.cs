using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.ExpertRequests;

internal sealed partial class ExpertRequestOperations
{
    public async Task<IReadOnlyList<ExpertCandidate>> MatchCandidatesAsync(
        ExpertCriteria request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        var criteria = ExpertMatchCriteria.Parse(request);
        if (criteria.Technologies.Length == 0)
            throw new ProjectValidationException("projects.experts.criteria-invalid");

        var eligible = await EligiblePeopleAsync(cancellationToken);
        var personIds = eligible.Select(person => person.Id).ToArray();
        var evidence = await technology.FindAsync(
            personIds,
            criteria.Technologies.Select(TechnologyTerms.Key).ToArray(),
            cancellationToken
        );
        var reviewed = new List<ProfessionalExpertise>();
        foreach (var term in criteria.Technologies)
            reviewed.AddRange(await expertise.SearchAsync(term, personIds, cancellationToken));

        var bestEvidence = evidence
            .GroupBy(entry => entry.PersonId)
            .ToDictionary(
                group => group.Key,
                group =>
                    OrderMatches(group.Select(entry => criteria.Match(entry.Experience))).First()
            );
        var reviewedByPerson = reviewed.Distinct().ToLookup(item => item.PersonId);
        return eligible
            .Where(person =>
                bestEvidence.ContainsKey(person.Id) || reviewedByPerson.Contains(person.Id)
            )
            .Select(person => new ExpertCandidate(
                person.Id,
                person.DisplayName,
                person.Slug,
                reviewedByPerson[person.Id]
                    .OrderBy(item => item.SkillName, StringComparer.OrdinalIgnoreCase)
                    .Select(item => new ExpertSkillMatch(
                        item.SkillName,
                        item.ConfirmedLevel,
                        item.ConfirmedActiveMonths
                    ))
                    .ToArray(),
                bestEvidence.GetValueOrDefault(person.Id)
            ))
            .OrderByDescending(candidate => candidate.Experience?.MeetsRequirements ?? false)
            .ThenByDescending(candidate => candidate.Experience?.MatchedTechnologies.Length ?? 0)
            .ThenByDescending(candidate => candidate.Experience?.DeploymentContextMatches ?? false)
            .ThenByDescending(candidate => candidate.Experience?.PreferredProviderMatches ?? false)
            .ThenByDescending(candidate => candidate.Experience?.LastUsedOn)
            .ThenBy(candidate => candidate.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(candidate => candidate.PersonId)
            .ToArray();
    }

    private static IOrderedEnumerable<ExpertExperienceMatch> OrderMatches(
        IEnumerable<ExpertExperienceMatch> matches
    ) =>
        matches
            .OrderByDescending(match => match.MeetsRequirements)
            .ThenByDescending(match => match.MatchedTechnologies.Length)
            .ThenByDescending(match => match.DeploymentContextMatches)
            .ThenByDescending(match => match.PreferredProviderMatches)
            .ThenByDescending(match => match.LastUsedOn);
}
