using System.Collections.Concurrent;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Hiring.Persistence;

namespace Umbrine.IntegrationTests;

/// <summary>Holds Hiring saves after their reads and before their writes, so that they certainly overlap.</summary>
internal sealed class SaveMeeting(int expectedSaves)
    : SaveChangesInterceptor,
        IDbTransactionInterceptor
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);
    private readonly TaskCompletionSource arrived = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );
    private readonly TaskCompletionSource released = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );
    private int arrivals;

    internal ConcurrentQueue<string?> RefusalStates { get; } = new();

    /// <summary>Makes the saves of one service provider take part in the meeting.</summary>
    internal void Join(IServiceCollection services) =>
        services.ConfigureDbContext<HiringDbContext>(options =>
            options
                .AddInterceptors(this)
                .LogTo(
                    (eventId, _) => eventId == CoreEventId.OptimisticConcurrencyException,
                    RecordConcurrencyFailure
                )
        );

    internal Task WaitForArrivalsAsync() =>
        arrived.Task.WaitAsync(Limit, TestContext.Current.CancellationToken);

    internal void Release() => released.TrySetResult();

    /// <summary>Lets the saves write only when all of them have read.</summary>
    internal async Task<T[]> OverlapAsync<T>(params Task<T>[] saves)
    {
        await WaitForArrivalsAsync();
        Release();
        return await Task.WhenAll(saves);
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        if (Interlocked.Increment(ref arrivals) == expectedSaves)
            arrived.TrySetResult();

        await released.Task.WaitAsync(Limit, cancellationToken);
        return result;
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default
    ) => RecordRefusal(eventData.Exception);

    // PostgreSQL can also refuse a serializable transaction when it commits.
    public Task TransactionFailedAsync(
        DbTransaction transaction,
        TransactionErrorEventData eventData,
        CancellationToken cancellationToken = default
    ) => RecordRefusal(eventData.Exception);

    // Npgsql reports a serialization failure as DbUpdateConcurrencyException, and EF logs that
    // exception without calling SaveChangesFailedAsync.
    private void RecordConcurrencyFailure(EventData eventData) =>
        RecordRefusal(((DbContextErrorEventData)eventData).Exception);

    private Task RecordRefusal(Exception exception)
    {
        RefusalStates.Enqueue((exception.GetBaseException() as PostgresException)?.SqlState);
        return Task.CompletedTask;
    }
}
