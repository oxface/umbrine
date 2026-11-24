using System.Data.Common;
using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;

namespace Umbrine.TimeReporting.Persistence;

/// <summary>Writes durable leave entries using a transaction owned by the composing host.</summary>
public sealed class LeaveReportingWriter(ITenantContextAccessor tenants)
{
    /// <summary>Records the Personnel transition on its existing customer database transaction.</summary>
    public async Task RecordAsync(
        LeaveReportingChange change,
        DbTransaction transaction,
        CancellationToken cancellationToken
    )
    {
        var connection =
            transaction.Connection
            ?? throw new InvalidOperationException(
                "Leave reporting requires an active transaction."
            );
        var options = new DbContextOptionsBuilder<TimeReportingDbContext>()
            .UseNpgsql(connection)
            .Options;
        await using var db = new TimeReportingDbContext(options, tenants);
        await db.Database.UseTransactionAsync(transaction, cancellationToken);

        var entry = await db.LeaveEntries.SingleOrDefaultAsync(
            item => item.Id == change.Id,
            cancellationToken
        );
        if (entry is null)
            db.LeaveEntries.Add(new(db.OrganizationId, change));
        else
            entry.Apply(change);

        await db.SaveChangesAsync(cancellationToken);
    }
}
