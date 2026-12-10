using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace Umbrine.IntegrationTests;

// Pauses the first failure after PostgreSQL has written it, but before the commit makes it visible.
internal sealed class FailedDraftCommitGate : DbTransactionInterceptor
{
    private readonly TaskCompletionSource<int> entered = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );
    private readonly TaskCompletionSource release = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );

    public override async ValueTask<InterceptionResult> TransactionCommittingAsync(
        DbTransaction transaction,
        TransactionEventData eventData,
        InterceptionResult result,
        CancellationToken cancellationToken = default
    )
    {
        if (
            eventData
                .Context?.ChangeTracker.Entries()
                .Any(entry =>
                    entry.Metadata.GetTableName()
                        is "planning_draft_conversations"
                            or "review_draft_conversations"
                    && entry.Property("Status").CurrentValue is "failed"
                ) == true
        )
        {
            entered.TrySetResult(((NpgsqlConnection)transaction.Connection!).ProcessID);
            await release.Task.WaitAsync(cancellationToken);
        }

        return result;
    }

    internal async Task OverlapAsync(
        string setupConnectionString,
        Func<CancellationToken, Task> firstDenial,
        Func<CancellationToken, Task> secondDenial,
        CancellationToken cancellationToken,
        Func<CancellationToken, Task>? whileSecondWaits = null
    )
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(20));
        var token = deadline.Token;
        await using var monitor = new NpgsqlConnection(setupConnectionString);
        await monitor.OpenAsync(token);
        await using var query = new NpgsqlCommand(
            """
            SELECT EXISTS (
                SELECT FROM pg_stat_activity
                WHERE datname = current_database() AND wait_event = 'advisory'
                    AND @blocker = ANY(pg_blocking_pids(pid))
            )
            """,
            monitor
        );

        var first = firstDenial(token);
        Task second = Task.CompletedTask;
        try
        {
            if (await Task.WhenAny(first, entered.Task).WaitAsync(token) == first)
            {
                await first;
                Assert.Fail("The first denial did not reach the failed draft commit.");
            }

            query.Parameters.AddWithValue("blocker", await entered.Task);
            second = secondDenial(token);
            // Hold the first commit until PostgreSQL observes the wait. If no lock is held,
            // let the second commit first so the persisted status assertions expose the race.
            while (!second.IsCompleted && await query.ExecuteScalarAsync(token) is not true)
                await Task.Delay(TimeSpan.FromMilliseconds(25), token);

            if (whileSecondWaits is not null)
            {
                Assert.False(
                    second.IsCompleted,
                    "The second denial did not wait for the advisory lock."
                );
                await whileSecondWaits(token);
            }
        }
        finally
        {
            release.TrySetResult();
            await Task.WhenAll(first, second);
        }
    }
}
