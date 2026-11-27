using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel;

internal sealed partial class People
{
    public async Task<IReadOnlyList<PersonSkillLevel>> SkillLevelsAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        var person = await GetRequiredPersonAsync(slug, cancellationToken);
        return (await confirmedLevels.ListAsync(person.Id, cancellationToken))
            .Select(x => new PersonSkillLevel(
                x.SkillSlug,
                x.SkillName,
                x.Revision,
                x.LevelKey,
                x.LevelLabel,
                x.IsWithdrawn,
                x.ConfirmedAt,
                x.ReviewId,
                x.HistoricalBaseline is { } source
                    ? new(
                        source.SourceName,
                        source.AssessedOn,
                        source.OriginalRating,
                        source.ConfirmedBy
                    )
                    : null
            ))
            .ToArray();
    }
}
