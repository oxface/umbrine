using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed class CustomerSessions(IDbContextFactory<AccessDbContext> contexts)
    : ICustomerSessions
{
    // Every row is added by a sign-in, and a sign-in facing a backlog removes more expired rows
    // than it adds, so the table stays near the peak number of concurrently live sessions.
    internal const int ExpiredSessionsPerSignIn = 100;

    public async Task CreateAsync(
        CustomerSession session,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(session.Key);
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await db
            .CustomerSessions.Where(row => row.ExpiresAt <= now)
            .OrderBy(row => row.ExpiresAt)
            .Take(ExpiredSessionsPerSignIn)
            .ExecuteDeleteAsync(cancellationToken);

        var userId = session.Identity is { } identity
            ? await db
                .Identities.AsNoTracking()
                .Where(row => row.Issuer == identity.Issuer && row.Subject == identity.Subject)
                .Select(row => (Guid?)row.UserId)
                .SingleOrDefaultAsync(cancellationToken)
            : null;
        db.CustomerSessions.Add(
            new CustomerSessionRow
            {
                KeyHash = Hash(session.Key),
                UserId = userId,
                Payload = session.Payload,
                IssuedAt = session.IssuedAt,
                ExpiresAt = session.ExpiresAt,
            }
        );
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<byte[]?> FindPayloadAsync(
        string key,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var hash = Hash(key);
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var session = await db
            .CustomerSessions.AsNoTracking()
            .Where(row => row.KeyHash == hash)
            .Select(row => new { row.Payload, row.ExpiresAt })
            .SingleOrDefaultAsync(cancellationToken);
        if (session is null)
            return null;

        if (session.ExpiresAt > now)
            return session.Payload;

        await db
            .CustomerSessions.Where(row => row.KeyHash == hash)
            .ExecuteDeleteAsync(cancellationToken);
        return null;
    }

    public async Task RenewAsync(
        string key,
        byte[] payload,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken
    )
    {
        var hash = Hash(key);
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await db
            .CustomerSessions.Where(row => row.KeyHash == hash)
            .ExecuteUpdateAsync(
                row =>
                    row.SetProperty(x => x.Payload, payload)
                        .SetProperty(x => x.ExpiresAt, expiresAt),
                cancellationToken
            );
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken)
    {
        var hash = Hash(key);
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await db
            .CustomerSessions.Where(row => row.KeyHash == hash)
            .ExecuteDeleteAsync(cancellationToken);
    }

    // Database rows alone cannot present a session: only the cookie carries the key itself.
    private static string Hash(string key) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
}
