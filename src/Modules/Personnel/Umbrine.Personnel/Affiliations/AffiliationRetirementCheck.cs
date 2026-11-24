using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Affiliations;

internal sealed class AffiliationRetirementCheck(PersonnelDbContext db)
    : IOrganizationStructureRetirementCheck
{
    public async Task EnsureCanRetireAsync(
        Guid definitionId,
        DateOnly today,
        CancellationToken cancellationToken
    )
    {
        if (
            await db.Affiliations.AnyAsync(
                period =>
                    period.DefinitionId == definitionId
                    && period.CancelledAt == null
                    && (period.EndsOn == null || period.EndsOn >= today),
                cancellationToken
            )
        )
            throw new AccessValidationException(
                "organization.structure.has-personnel-affiliations"
            );
    }
}
