using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Umbrine.IntegrationTests;

/// <summary>Records the SQL and result columns of every Growth reader command in one measured scope.</summary>
internal sealed class FrameworkCommandReads : DbCommandInterceptor
{
    private readonly List<(string Sql, string[] Fields)> reads = [];

    internal int Count => reads.Count;

    /// <summary>Commands whose SQL reads the given schema-qualified relation.</summary>
    internal IEnumerable<(string Sql, string[] Fields)> From(string relation) =>
        reads.Where(read => read.Sql.Contains(relation, StringComparison.Ordinal));

    internal void Clear() => reads.Clear();

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default
    )
    {
        reads.Add(
            (
                command.CommandText,
                Enumerable.Range(0, result.FieldCount).Select(result.GetName).ToArray()
            )
        );
        return ValueTask.FromResult(result);
    }
}
