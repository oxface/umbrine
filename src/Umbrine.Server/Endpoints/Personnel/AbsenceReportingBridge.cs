using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.Server.Endpoints.Personnel;

internal sealed class AbsenceReportingBridge(
    PersonnelDbContext personnel,
    AbsenceReportingWriter reporting
) : IAbsenceReportingSink
{
    public Task RecordAsync(ReportableAbsence change, CancellationToken cancellationToken)
    {
        var transaction =
            personnel.Database.CurrentTransaction
            ?? throw new InvalidOperationException(
                "The absence operation requires a Personnel transaction."
            );

        return reporting.RecordAsync(change, transaction.GetDbTransaction(), cancellationToken);
    }
}
