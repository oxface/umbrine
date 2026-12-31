namespace Umbrine.Access.Contracts;

/// <summary>A customer application session as the customer Server records it at sign-in.</summary>
/// <param name="Key">The random session key the cookie carries. Access stores only its hash.</param>
/// <param name="Identity">
/// The signed-in external identity. It attributes the session to the registered account, if any.
/// </param>
/// <param name="Payload">The host-protected authentication ticket. Access never reads it.</param>
/// <param name="IssuedAt">When the session was signed in.</param>
/// <param name="ExpiresAt">The absolute end of the session.</param>
public sealed record CustomerSession(
    string Key,
    ExternalIdentity? Identity,
    byte[] Payload,
    DateTimeOffset IssuedAt,
    DateTimeOffset ExpiresAt
);

/// <summary>
/// Server-side store of customer application sessions, keyed by the cookie's random session key.
/// Removing a session ends it for every copy of its cookie on every Server replica. Sessions are
/// tenantless; organization admission still checks live memberships. Each operation commits on
/// its own connection and needs no ambient transaction.
/// </summary>
public interface ICustomerSessions
{
    /// <summary>
    /// Records a new session. First deletes a bounded batch of sessions that expired at
    /// <paramref name="now"/>, oldest first, so expired rows cannot accumulate.
    /// </summary>
    Task CreateAsync(
        CustomerSession session,
        DateTimeOffset now,
        CancellationToken cancellationToken
    );

    /// <summary>
    /// Returns the protected payload of the session, or <see langword="null"/> when it is missing
    /// or expired at <paramref name="now"/>. An expired session is deleted.
    /// </summary>
    Task<byte[]?> FindPayloadAsync(
        string key,
        DateTimeOffset now,
        CancellationToken cancellationToken
    );

    /// <summary>
    /// Replaces the payload and expiry of an existing session. A missing session stays missing.
    /// </summary>
    Task RenewAsync(
        string key,
        byte[] payload,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken
    );

    /// <summary>Ends the session. A missing session is ignored.</summary>
    Task RemoveAsync(string key, CancellationToken cancellationToken);
}
