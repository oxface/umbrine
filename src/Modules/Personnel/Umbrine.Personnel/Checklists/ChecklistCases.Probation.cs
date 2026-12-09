using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Checklists;

internal sealed partial class ChecklistCases
{
    // Probation dates are fixed when the preset is applied and never follow the joining date, so
    // an active case that no longer starts on it needs HR attention. Only HR who can open the
    // case learns that it exists.
    private async Task<ChecklistProbationWarning?> ReadProbationWarningAsync(
        EmploymentPeriodRow? employment,
        CancellationToken cancellationToken
    )
    {
        if (purpose != ChecklistPurpose.Onboarding || employment is null)
            return null;

        var warning = await db
            .ProbationCases.AsNoTracking()
            .Where(item =>
                item.EmploymentPeriodId == employment.Id
                && item.State == ProbationState.Active
                && item.StartOn != employment.StartOn
            )
            .Select(item => new ChecklistProbationWarning(item.Id, item.StartOn))
            .SingleOrDefaultAsync(cancellationToken);
        if (warning is null)
            return null;

        var grants = await permissions.ListMineAsync(cancellationToken);
        return grants.Any(grant =>
            grant
                is ProbationPermissions.Prepare
                    or ProbationPermissions.Decide
                    or ProbationPermissions.Extend
                    or ProbationPermissions.Cancel
        )
            ? warning
            : null;
    }
}
