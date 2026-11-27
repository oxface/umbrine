using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Affiliations;

internal sealed partial class PersonAffiliationTimeline
{
    internal PersonAffiliationChangedV1 Import(
        string sourceKey,
        PersonAffiliationDefinition definition,
        DateOnly startsOn,
        DateOnly? endsOn
    )
    {
        var dates = AffiliationPeriod.Record(startsOn, endsOn);
        var existing = periods.SingleOrDefault(item => item.ImportSourceKey == sourceKey);
        if (existing is null)
        {
            var created = new PersonAffiliation(
                OrganizationId,
                PersonId,
                definition,
                dates,
                null,
                sourceKey
            );
            periods.Add(created);
            Version++;
            return new(definition.Name, null, created.ToPeriod(), null, null);
        }

        if (
            existing.CancelledAt is not null
            || existing.Kind != definition.Kind
            || existing.StartsOn != startsOn
        )
            throw new PersonnelValidationException("import.relationship-identity-changed");

        var before = existing.ToPeriod();
        if (existing.DefinitionId != definition.Id || existing.EndsOn != endsOn)
        {
            if (InKind(existing.Kind).Any(item => item.PreviousPeriodId == existing.Id))
                throw new PersonnelValidationException("import.relationship-handover");

            existing.CorrectImportedPeriod(definition.Id, endsOn);
            Version++;
        }

        return new(definition.Name, before, existing.ToPeriod(), null, null);
    }

    internal bool ImportedPeriodOverlaps(PersonAffiliationPeriod period) =>
        InKind(period.Kind)
            .Any(item =>
                item.Id != period.Id
                && item.Period.Reaches(period.StartsOn)
                && (period.EndsOn is null || item.StartsOn <= period.EndsOn)
            );
}
