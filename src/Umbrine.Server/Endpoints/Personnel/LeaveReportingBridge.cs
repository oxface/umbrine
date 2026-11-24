using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.Server.Endpoints.Personnel;

internal sealed class LeaveReportingBridge(
    PersonnelDbContext personnel,
    LeaveReportingWriter reporting
) : ILeaveReportingSink
{
    public Task RecordAsync(LeaveReportingChange change, CancellationToken cancellationToken)
    {
        var transaction =
            personnel.Database.CurrentTransaction
            ?? throw new InvalidOperationException(
                "The leave operation requires a Personnel transaction."
            );

        return reporting.RecordAsync(change, transaction.GetDbTransaction(), cancellationToken);
    }
}
