using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Umbrine.IntegrationTests;

/// <summary>Observes Growth commands that return or evaluate retained audit snapshot payloads.</summary>
internal sealed partial class AuditPayloadReads : DbCommandInterceptor
{
    /// <summary>Readers whose result set contains the audit <c>details</c> column.</summary>
    internal int FullSnapshots { get; private set; }

    /// <summary>Commands whose SQL references the audit <c>details</c> column anywhere, including filters.</summary>
    internal int SnapshotReferences { get; private set; }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default
    )
    {
        if (DetailsColumn().IsMatch(command.CommandText))
            SnapshotReferences++;

        if (
            Enumerable
                .Range(0, result.FieldCount)
                .Any(index =>
                    result.GetName(index).Equals("details", StringComparison.OrdinalIgnoreCase)
                )
        )
            FullSnapshots++;

        return ValueTask.FromResult(result);
    }

    [GeneratedRegex(@"\bdetails\b", RegexOptions.IgnoreCase)]
    private static partial Regex DetailsColumn();
}
