---
status: accepted
recorded: 2026-12-10
---
# Store customer sessions server-side in Access

Customer authentication tickets live in an Access-owned PostgreSQL table behind the native
cookie handler's `CookieAuthenticationOptions.SessionStore`. The `__Host-umbrine` cookie carries
only an opaque random session key. Signing out deletes the stored session, so a retained copy of
the cookie stops authenticating on every customer Server replica. The maintainer required
server-side revocation on logout; the integrator chose this mechanism over the alternatives below.

**Decision recorded during first-release hardening.** Before it, the cookie carried the whole
encrypted ticket and logout only cleared the requesting browser's copy. Any other copy stayed
valid until the absolute session lifetime ended, which the platform security audit reported.

## Mechanism

- **Native session store.** `CustomerSessionStore` implements `ITicketStore` in the customer
  Server and is the only store consumer. The native cookie handler stores the ticket at sign-in,
  replaces it on a later sign-in from the same browser, retrieves it on every authenticated
  request and removes it on cookie sign-out, including logout with a ticket past its lifetime.
- **Access owns the rows.** `access.customer_sessions` holds a SHA-256 hash of the session key,
  the account ID when the signed-in identity is registered, the protected ticket, its issue time
  and absolute expiry. The table is tenantless, like the rest of the Access registry, and only
  the customer runtime role can read or change it.
- **Rows alone reveal nothing.** The Server protects the serialized ticket, which includes the ID
  token kept for RP-initiated logout, with the customer web Data Protection ring under the
  `Umbrine.Server.CustomerSession.v1` purpose and the session key. Database read access without
  the cookie cannot recover the ID token or present a session; copying another session's payload
  under a known key does not decrypt.
- **Lifetime is unchanged.** A session expires at sign-in plus `Authentication:SessionLifetime`
  (default 12 hours), or earlier if the ticket asks for it. `OnValidatePrincipal` still rejects
  tickets older than the configured lifetime, so lowering it also ends older sessions.
- **Bounded growth without a scheduler.** A lookup that finds an expired session deletes it.
  Each sign-in first deletes at most 100 expired sessions, oldest first. Every row is added by a
  sign-in, and a sign-in that finds a backlog removes more expired rows than it adds, so the
  table stays near the peak number of concurrently live sessions (concurrent sign-ins can exceed
  it briefly). No hosted sweep runs.

## Alternatives

- **Redis or another distributed cache.** Rejected: a new dependency, a second persistence and
  backup surface, and another credential, for a lookup PostgreSQL already serves.
- **A per-account session version in the cookie.** Rejected for logout: bumping the version would
  end every session of the account, not only the one signing out, and the full ticket with its ID
  token would still travel in the cookie.
- **Keeping cookie-only tickets.** Rejected: logout cannot revoke a copied ticket.

## Consequences

- Each authenticated customer request reads one session row by primary key. There is no
  in-process cache, so revocation takes effect immediately on every replica.
- Logout ends the session of the host that receives it. Separate production hostnames keep
  separate sessions; ending all of an account's sessions needs a per-account operation over
  the stored account ID, which is not built yet.
- How identity-provider account disablement ends existing sessions (refresh-token
  revalidation, back-channel logout or an accepted limitation) is a separate open decision. The
  store keeps the account ID so a later per-account revocation or a server-side refresh token
  does not need another table.
- Losing the customer ring's keys ends all stored sessions, as it already ended cookie tickets.

The [identity and isolation guide](../03-identity-and-isolation.md#customer-portal-session-reuse-and-sso)
owns the session behavior.
