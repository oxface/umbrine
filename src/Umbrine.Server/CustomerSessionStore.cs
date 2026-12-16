using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Umbrine.Access.Contracts;

namespace Umbrine.Server;

/// <summary>
/// Keeps customer authentication tickets in Access's server-side session store. The cookie
/// carries only a random session key inside the cookie handler's protected envelope. The stored
/// ticket, including the ID token kept for RP-initiated logout, is protected with the customer
/// web ring under its own purpose and the session key, so database rows alone reveal nothing.
/// Cookie sign-out removes the session, so retained copies of the cookie stop authenticating on
/// every replica. A session ends no later than the configured lifetime after sign-in.
/// </summary>
/// <remarks>
/// Created while configuring <paramref name="options"/>; it reads that instance's clock and
/// lifetime per call instead of resolving the cookie options it belongs to.
/// </remarks>
internal sealed class CustomerSessionStore(
    ICustomerSessions sessions,
    IDataProtectionProvider protection,
    InvitationRecipientPolicy policy,
    CookieAuthenticationOptions options
) : ITicketStore
{
    private readonly IDataProtector protector = protection.CreateProtector(
        "Umbrine.Server.CustomerSession.v1"
    );

    public Task<string> StoreAsync(AuthenticationTicket ticket) =>
        StoreAsync(ticket, CancellationToken.None);

    public async Task<string> StoreAsync(
        AuthenticationTicket ticket,
        CancellationToken cancellationToken
    )
    {
        var now = Now();
        var issuedAt = ticket.Properties.IssuedUtc ?? now;
        var key = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

        await sessions.CreateAsync(
            new CustomerSession(
                key,
                ApplicationActorResolver.ReadIdentity(ticket.Principal, policy)?.Identity,
                Protect(key, ticket),
                issuedAt,
                ExpiresAt(ticket, issuedAt)
            ),
            now,
            cancellationToken
        );
        return key;
    }

    public Task RenewAsync(string key, AuthenticationTicket ticket) =>
        RenewAsync(key, ticket, CancellationToken.None);

    public Task RenewAsync(
        string key,
        AuthenticationTicket ticket,
        CancellationToken cancellationToken
    ) =>
        sessions.RenewAsync(
            key,
            Protect(key, ticket),
            ExpiresAt(ticket, ticket.Properties.IssuedUtc ?? Now()),
            cancellationToken
        );

    public Task<AuthenticationTicket?> RetrieveAsync(string key) =>
        RetrieveAsync(key, CancellationToken.None);

    public async Task<AuthenticationTicket?> RetrieveAsync(
        string key,
        CancellationToken cancellationToken
    )
    {
        var payload = await sessions.FindPayloadAsync(key, Now(), cancellationToken);
        if (payload is null)
            return null;

        try
        {
            return TicketSerializer.Default.Deserialize(
                protector.CreateProtector(key).Unprotect(payload)
            );
        }
        catch (CryptographicException)
        {
            // A payload stored under another key or a retired ring never authenticates.
            return null;
        }
    }

    public Task RemoveAsync(string key) => RemoveAsync(key, CancellationToken.None);

    public Task RemoveAsync(string key, CancellationToken cancellationToken) =>
        sessions.RemoveAsync(key, cancellationToken);

    private DateTimeOffset Now() => (options.TimeProvider ?? TimeProvider.System).GetUtcNow();

    // The absolute lifetime from sign-in caps the session even when the ticket asks for longer.
    private DateTimeOffset ExpiresAt(AuthenticationTicket ticket, DateTimeOffset issuedAt)
    {
        var cap = issuedAt + options.ExpireTimeSpan;
        return ticket.Properties.ExpiresUtc is { } requested && requested < cap ? requested : cap;
    }

    private byte[] Protect(string key, AuthenticationTicket ticket) =>
        protector.CreateProtector(key).Protect(TicketSerializer.Default.Serialize(ticket));
}
