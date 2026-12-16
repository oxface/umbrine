using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.Assistance;

/// <summary>Records a denied or failed provider turn of a Growth private draft conversation.</summary>
/// <remarks>
/// Owns only the transaction choreography. It rolls back and disposes the turn transaction, which
/// abandons provisional checkpoints, history and proposal state. It then clears tracked state and
/// records the failure in a new transaction that it saves and commits. Callers keep their own
/// admission, lock keys, failure content and retention policy, such as superseding earlier failed
/// attempts, and rethrow the original provider failure afterward. If admission or relocking throws,
/// nothing is recorded.
/// </remarks>
internal static class GrowthFailedTurn
{
    /// <summary>Re-admits the author, then relocks the conversation in the failure transaction.</summary>
    /// <remarks>Use when relocking never waits, for example a NOWAIT conversation lock.</remarks>
    internal static async Task RecordAsync<TRow>(
        GrowthDbContext db,
        IDbContextTransaction turn,
        Func<CancellationToken, Task> admit,
        Func<CancellationToken, Task<TRow>> relock,
        Func<TRow, CancellationToken, Task> record,
        CancellationToken cancellationToken
    )
    {
        await AbandonAsync(db, turn, cancellationToken);
        await admit(cancellationToken);

        await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await relock(cancellationToken);
        await CommitAsync(db, failure, row, record, cancellationToken);
    }

    /// <summary>Relocks first, then re-admits the author inside the failure transaction.</summary>
    /// <remarks>
    /// Use when relocking can wait, for example on a failure-retention lock. Access revoked during
    /// that wait then rejects the record instead of retaining or superseding anything.
    /// </remarks>
    internal static async Task RecordAdmittedAfterLockAsync<TRow>(
        GrowthDbContext db,
        IDbContextTransaction turn,
        Func<CancellationToken, Task<TRow>> relock,
        Func<CancellationToken, Task> admit,
        Func<TRow, CancellationToken, Task> record,
        CancellationToken cancellationToken
    )
    {
        await AbandonAsync(db, turn, cancellationToken);

        await using var failure = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await relock(cancellationToken);
        await admit(cancellationToken);
        await CommitAsync(db, failure, row, record, cancellationToken);
    }

    private static async Task AbandonAsync(
        GrowthDbContext db,
        IDbContextTransaction turn,
        CancellationToken cancellationToken
    )
    {
        await turn.RollbackAsync(cancellationToken);
        await turn.DisposeAsync();
        db.ChangeTracker.Clear();
    }

    private static async Task CommitAsync<TRow>(
        GrowthDbContext db,
        IDbContextTransaction failure,
        TRow row,
        Func<TRow, CancellationToken, Task> record,
        CancellationToken cancellationToken
    )
    {
        await record(row, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await failure.CommitAsync(cancellationToken);
    }
}
