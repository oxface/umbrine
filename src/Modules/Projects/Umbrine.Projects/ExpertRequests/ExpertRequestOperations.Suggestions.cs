using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.ExpertRequests;

internal sealed partial class ExpertRequestOperations
{
    public async Task<IReadOnlyList<ExpertTechnologySuggestion>> SuggestTechnologiesAsync(
        string[] technologies,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        if (!TechnologyTerms.AreValid(technologies) || technologies.Length == 0)
            throw new ProjectValidationException("projects.experts.criteria-invalid");

        var entered = technologies
            .Select(term => (Label: term.Trim(), Key: TechnologyTerms.Key(term)))
            .Where(term => term.Key.Length >= 4)
            .DistinctBy(term => term.Key)
            .ToArray();
        if (entered.Length == 0)
            return [];

        var eligible = await EligiblePeopleAsync(cancellationToken);
        var labels = await technology.ListLabelsAsync(
            eligible.Select(person => person.Id).ToArray(),
            cancellationToken
        );
        return TechnologySpelling.Suggest(entered, labels);
    }
}
