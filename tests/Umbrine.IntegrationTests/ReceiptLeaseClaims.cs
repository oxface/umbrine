using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Umbrine.IntegrationTests;

/// <summary>Counts the advisory-lock statements that precede every notification receipt claim.</summary>
internal sealed class ReceiptLeaseClaims : DbCommandInterceptor
{
    private int locks;

    internal int Locks => Volatile.Read(ref locks);

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        Count(command);
        return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default
    )
    {
        Count(command);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    private void Count(DbCommand command)
    {
        if (command.CommandText.Contains("pg_advisory_xact_lock", StringComparison.Ordinal))
            Interlocked.Increment(ref locks);
    }
}
